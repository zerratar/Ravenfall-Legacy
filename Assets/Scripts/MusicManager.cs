using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The background music: a playlist per situation (<see cref="MusicContext"/>), chosen from what the camera shows a
/// couple of times a second. Tracks are shuffled without playing the same song twice in a row, with a short pause
/// between them, and a change of situation crossfades. Sudden things (a war, a raid boss, a dungeon) switch within
/// a second; gentle ones (night falling, another island) only once they have lasted a few seconds, so the music does
/// not flick about while the camera moves between players.
/// </summary>
/// <remarks>
/// The tracks come from <see cref="MusicLibrary"/> (Resources, built from Assets/Sounds/Music in the editor). A
/// situation with no tracks falls through to the next one down; with no library at all the three clips set on this
/// component play as before (background, raid boss, war).
/// </remarks>
public class MusicManager : MonoBehaviour
{
    public AudioClip RaidBossMusic;
    public AudioClip StreamRaidMusic;
    public AudioClip BackgroundMusic;

    private AudioSource[] _player;
    // each source's track turned to the common loudness (MusicLibrary.Gain)
    private readonly float[] gain = { 1f, 1f };
    private IEnumerator[] fader = new IEnumerator[2];
    private int ActivePlayer = 0;

    public float fadeDuration = 1.0f;

    // a change of situation crossfades over this; a new track in the same situation fades in over the shorter one
    private const float SwitchFade = 2f;
    private const float TrackFade = 1f;
    private const float PauseBetweenTracks = 2f;
    // how long a new situation must last before the music follows it
    private const float SuddenDelay = 1f;
    private const float GentleDelay = 2.5f;
    // the camera moves to another player every 10 s by itself: a gentle change (another island, night) follows
    // quickly, but not more often than this, so the music does not change with every player the camera shows
    private const float GentleGap = 30f;
    private const float CheckEvery = 0.5f;
    // night and rain need to be clearly there, not just starting
    private const float NightFrom = 0.6f;
    private const float RainFrom = 0.35f;
    // the camera is down in a dungeon below this height (as DungeonMood)
    private const float DungeonDepth = -30f;

    private GameManager game;
    private MusicLibrary library;
    private bool libraryLoaded;
    private MusicContext? playing;
    private MusicContext? pending;
    private float pendingSince;
    private float lastSwitch = -1000f;
    private float nextCheck;
    private float nextTrackAt = -1f;
    private bool forceSwitch;
    private AudioClip lastClip;
    private string lastSong;
    private readonly List<AudioClip> pool = new List<AudioClip>();

    [Range(0.0f, 1.0f)]
    [SerializeField]
    private float _volume = 1.0f;
    public float volume
    {
        get
        {
            return _volume;
        }
        set
        {
            _volume = value;

            // Only the track that is playing follows the setting. Setting both brought back the
            // track that had faded out, which kept looping silently, every time the slider moved.
            // A fade in progress picks the new value up by itself.
            if (_player != null && _player.Length > 0 && fader[1] == null)
            {
                _player[ActivePlayer].volume = value * gain[ActivePlayer];
            }
        }
    }

    /// <summary>
    /// Mutes all AudioSources, but does not stop them!
    /// </summary>
    public bool mute
    {
        set
        {
            foreach (AudioSource s in _player)
            {
                s.mute = value;
            }
        }
        get
        {
            return _player[ActivePlayer].mute;
        }
    }

    // The events call these as they start and end; the playlist sees them by itself, this only makes it switch now.
    public void PlayStreamRaidMusic() => forceSwitch = true;
    public void PlayBackgroundMusic() => forceSwitch = true;
    public void PlayRaidBossMusic() => forceSwitch = true;

    /// <summary>
    /// Setup the AudioSources
    /// </summary>
    private void Awake()
    {
        //Generate the two AudioSources
        _player = new AudioSource[2]{
            gameObject.AddComponent<AudioSource>(),
            gameObject.AddComponent<AudioSource>()
        };

        //Set default values
        foreach (AudioSource s in _player)
        {
            // the playlist moves on at the end of a track; a lone track is simply picked again
            s.loop = false;
            s.playOnAwake = false;
            s.volume = 0.0f;
        }
    }

    private void Update()
    {
        var now = Time.unscaledTime;
        if (now >= nextCheck || forceSwitch)
        {
            nextCheck = now + CheckEvery;
            var wanted = Resolve();
            if (playing != wanted)
            {
                if (pending != wanted)
                {
                    pending = wanted;
                    pendingSince = now;
                }
                var sudden = forceSwitch || IsSudden(wanted) || (playing.HasValue && IsSudden(playing.Value));
                var delay = forceSwitch ? 0f : sudden ? SuddenDelay : GentleDelay;
                var ready = now - pendingSince >= delay && (sudden || now - lastSwitch >= GentleGap);
                if (!playing.HasValue || ready)
                {
                    playing = wanted;
                    pending = null;
                    lastSwitch = now;
                    PlayNext(SwitchFade);
                }
            }
            else
            {
                pending = null;
            }
            forceSwitch = false;
        }

        // the end of a track: a short pause, then the next one
        var active = _player[ActivePlayer];
        if (playing.HasValue && fader[1] == null && !active.isPlaying)
        {
            if (nextTrackAt < 0f) nextTrackAt = now + PauseBetweenTracks;
            if (now >= nextTrackAt) PlayNext(TrackFade);
        }
    }

    private static bool IsSudden(MusicContext context)
    {
        switch (context)
        {
            case MusicContext.War:
            case MusicContext.RaidBoss:
            case MusicContext.DungeonBoss:
            case MusicContext.Dungeon:
            case MusicContext.Arena:
            case MusicContext.Menu:
            case MusicContext.TowerGuardian:
            case MusicContext.TowerFloorBoss:
                return true;
            default:
                return false;
        }
    }

    /// <summary>The most specific situation the game is in that has music, down to the day's.</summary>
    private MusicContext Resolve()
    {
        if (!game) game = GameManager.Instance;
        if (!libraryLoaded)
        {
            library = Resources.Load<MusicLibrary>(MusicLibrary.ResourceName);
            libraryLoaded = true;
        }

        foreach (var context in Candidates())
        {
            if (Pool(context).Count > 0) return context;
        }
        return MusicContext.Day;
    }

    private IEnumerable<MusicContext> Candidates()
    {
        if (!game)
        {
            yield return MusicContext.Menu;
            yield return MusicContext.Day;
            yield break;
        }

        var nest = game.RavenNest;
        if (nest == null || !nest.SessionStarted) yield return MusicContext.Menu;

        if (game.StreamRaid && game.StreamRaid.Started) yield return MusicContext.War;
        // a raid is on while its boss lives (RaidManager.Started is about the timer for the next raid)
        var boss = game.Raid ? game.Raid.BossEnemy : null;
        if (boss && !boss.Stats.IsDead) yield return MusicContext.RaidBoss;

        var camera = Camera.main;
        var dungeons = game.Dungeons;
        // a gate (v0.9.8): the dungeon's music where the camera is at its place, the guardian's fight the dungeon boss's
        var gate = dungeons && dungeons.Started ? dungeons.Gate : null;
        if (gate != null && camera && gate.Floor && NearGate(gate.Floor, camera.transform.position))
        {
            if (gate.Phase == GateRun.GatePhase.Boss) yield return MusicContext.DungeonBoss;
            yield return MusicContext.Dungeon;
            if (TowerPlaceContext(gate.Gate.Layout, out var gatePlace)) yield return gatePlace;
        }
        else if (dungeons && dungeons.Started && camera && camera.transform.position.y < DungeonDepth)
        {
            var room = dungeons.Dungeon ? dungeons.Dungeon.Room : null;
            if (room && room.RoomType == DungeonRoomType.Boss) yield return MusicContext.DungeonBoss;
            yield return MusicContext.Dungeon;
        }

        if (game.Arena && game.Arena.Started && game.Camera && game.Camera.State == GameCameraType.Arena) yield return MusicContext.Arena;

        // the tower, where the camera is: a boss fought there, the part's place, or the town
        var tower = TowerManager.Instance;
        if (tower && tower.CameraInTower)
        {
            var area = tower.CameraArea;
            if (area != null)
            {
                if (tower.FightBoss && tower.FightArea == area)
                    yield return area.Definition != null && area.Definition.IsFloorBoss ? MusicContext.TowerFloorBoss : MusicContext.TowerGuardian;
                if (TowerPlaceContext(TowerManager.LayoutFor(area.Definition), out var place)) yield return place;
            }
            else
            {
                var town = tower.CameraTown;
                if (town && TowerTownContext(town.Key, out var place)) yield return place;
            }
        }
        if (game.Tavern && game.Tavern.IsActivated) yield return MusicContext.Tavern;
        if (VillageBuildMode.Instance && VillageBuildMode.Instance.IsActive) yield return MusicContext.Village;

        var observed = game.Camera && game.Camera.Observer ? game.Camera.Observer.ObservedPlayer : null;
        if (observed && observed.onsenHandler && observed.onsenHandler.InOnsen) yield return MusicContext.Onsen;
        var atSea = observed ? observed.ferryHandler && observed.ferryHandler.OnFerry : Ambience.HasFocus && string.IsNullOrEmpty(Ambience.Island);
        if (atSea) yield return MusicContext.Sailing;

        // the islet at the world tower's foot (an island of the game's, so Ambience finds it)
        var worldTower = WorldTower.Instance;
        if (worldTower && worldTower.Islet && Ambience.Island == worldTower.Islet.Identifier) yield return MusicContext.TowerIslet;

        if (Weather.Rain >= RainFrom) yield return MusicContext.Rain;
        if (Ambience.Darkness >= NightFrom) yield return MusicContext.Night;
        if (IslandContext(Ambience.Island, out var island)) yield return island;
        yield return MusicContext.Day;
    }

    // the camera at a gate's place (its reach and a margin, as the tower's look)
    private static bool NearGate(TowerFloor floor, Vector3 eye)
    {
        var d = eye - floor.Centre;
        d.y = 0f;
        return d.magnitude <= floor.Radius + 200f;
    }

    /// <summary>A tower part's music by its layout (RavenNest.Combat.Tower): one song per band's parts, the crypt and marsh their own.</summary>
    private static bool TowerPlaceContext(string layout, out MusicContext context)
    {
        switch (layout)
        {
            case RavenNest.Combat.Tower.Overgrown:
                context = MusicContext.TowerCourtyard; return true;
            case RavenNest.Combat.Tower.Marsh:
            case RavenNest.Combat.Tower.Crypt:
            // floor 4, the Dread Citadel: the crypt's song until it has its own (the owner's Suno tracks)
            case RavenNest.Combat.Tower.GreatHall:
            case RavenNest.Combat.Tower.Bailey:
            case RavenNest.Combat.Tower.Dungeons:
            case RavenNest.Combat.Tower.Ramparts:
            case RavenNest.Combat.Tower.Ossuary:
            case RavenNest.Combat.Tower.ThroneRoom:
                context = MusicContext.TowerCrypt; return true;
            case RavenNest.Combat.Tower.Glacier:
            case RavenNest.Combat.Tower.FrostVault:
                context = MusicContext.TowerIce; return true;
            // floor 5, the Emberforge Deeps: Ironhill's music (the island's own lava and dwarves) until it has its own
            case RavenNest.Combat.Tower.AshRoad:
            case RavenNest.Combat.Tower.Mines:
            case RavenNest.Combat.Tower.Foundry:
            case RavenNest.Combat.Tower.SlagPits:
            case RavenNest.Combat.Tower.RuneVault:
            case RavenNest.Combat.Tower.Crucible:
                context = MusicContext.Ironhill; return true;
            // floor 6, the Moonblossom Keep: Kyo's music (the island's own samurai) until it has its own
            case RavenNest.Combat.Tower.CastleTown:
            case RavenNest.Combat.Tower.Gardens:
            case RavenNest.Combat.Tower.Dojo:
            case RavenNest.Combat.Tower.CastleWalls:
            case RavenNest.Combat.Tower.Pagoda:
            case RavenNest.Combat.Tower.Tenshu:
                context = MusicContext.Kyo; return true;
            // floor 7, the Starfall Court: Eldara's music (the island's own elves) until it has its own
            case RavenNest.Combat.Tower.SilverStair:
            case RavenNest.Combat.Tower.Glade:
            case RavenNest.Combat.Tower.StarLibrary:
            case RavenNest.Combat.Tower.BoughBridges:
            case RavenNest.Combat.Tower.Observatory:
            case RavenNest.Combat.Tower.StarThrone:
                context = MusicContext.Eldara; return true;
            case RavenNest.Combat.Tower.SkyDocks:
            case RavenNest.Combat.Tower.StormSpire:
                context = MusicContext.TowerSky; return true;
            default: context = MusicContext.Day; return false;
        }
    }

    private static bool TowerTownContext(string key, out MusicContext context)
    {
        switch (key)
        {
            case "mossgate": context = MusicContext.Mossgate; return true;
            case "rimeholt": context = MusicContext.Rimeholt; return true;
            case "galewharf": context = MusicContext.Galewharf; return true;
            // Lingerwick: the night's song until it has its own
            case "lingerwick": context = MusicContext.Night; return true;
            // Bellowsend (floor 5): the tavern's songs; Mistwillow (floor 6): the night's, until they have their own
            case "bellowsend": context = MusicContext.Tavern; return true;
            case "mistwillow": context = MusicContext.Night; return true;
            // Glimmerroot (floor 7): the night's song until it has its own lullaby
            case "glimmerroot": context = MusicContext.Night; return true;
            // Saltlantern (floor 8): the night's too, a lighthouse song would suit it one day
            case "saltlantern": context = MusicContext.Night; return true;
            // Longnoon (floor 9): the tavern's, the one place in town that is dark
            case "longnoon": context = MusicContext.Tavern; return true;
            default: context = MusicContext.Day; return false;
        }
    }

    private static bool IslandContext(string identifier, out MusicContext context)
    {
        switch (identifier)
        {
            case "Home": context = MusicContext.Home; return true;
            case "Away": context = MusicContext.Away; return true;
            case "Ironhill": context = MusicContext.Ironhill; return true;
            case "Kyo": context = MusicContext.Kyo; return true;
            case "Heim": context = MusicContext.Heim; return true;
            case "Atria": context = MusicContext.Atria; return true;
            case "Eldara": context = MusicContext.Eldara; return true;
            default: context = MusicContext.Day; return false;
        }
    }

    /// <summary>
    /// The tracks a situation plays. An island plays its own tracks and the day's, its own twice as often, so a
    /// couple of island tracks do not repeat for hours. The raid boss, the war and the day fall back to the clips set
    /// on this component.
    /// </summary>
    private List<AudioClip> Pool(MusicContext context)
    {
        pool.Clear();
        if (library)
        {
            var own = library.Get(context);
            switch (context)
            {
                case MusicContext.Home:
                case MusicContext.Away:
                case MusicContext.Ironhill:
                case MusicContext.Kyo:
                case MusicContext.Heim:
                case MusicContext.Atria:
                case MusicContext.Eldara:
                    if (own.Count == 0) break;
                    AddAll(own);
                    AddAll(own);
                    AddAll(library.Get(MusicContext.Day));
                    break;
                case MusicContext.Mossgate:
                case MusicContext.Rimeholt:
                case MusicContext.Galewharf:
                case MusicContext.TowerCourtyard:
                case MusicContext.TowerCrypt:
                case MusicContext.TowerIce:
                case MusicContext.TowerSky:
                case MusicContext.TowerGuardian:
                case MusicContext.TowerFloorBoss:
                case MusicContext.TowerIslet:
                    // a tower place has one song of its own: twice as often as the songs of other places that fit it
                    if (own.Count == 0) break;
                    AddAll(own);
                    AddAll(own);
                    foreach (var like in Alike(context)) AddAll(library.Get(like));
                    break;
                default:
                    AddAll(own);
                    break;
            }
        }

        if (pool.Count == 0)
        {
            if (context == MusicContext.RaidBoss && RaidBossMusic) pool.Add(RaidBossMusic);
            else if (context == MusicContext.War && StreamRaidMusic) pool.Add(StreamRaidMusic);
            else if (context == MusicContext.Day && BackgroundMusic) pool.Add(BackgroundMusic);
        }
        return pool;
    }

    // the songs of other places that fit a tower place, so its own one song does not play over and over
    private static readonly MusicContext[] None = new MusicContext[0];
    private static readonly Dictionary<MusicContext, MusicContext[]> AlikeContexts = new Dictionary<MusicContext, MusicContext[]>
    {
        // the cozy forest hamlet: the day's village songs and the build mode's town
        { MusicContext.Mossgate, new[] { MusicContext.Day, MusicContext.Village } },
        // the snowy Nordic town: Iceheim's peaks and the tavern's dance
        { MusicContext.Rimeholt, new[] { MusicContext.Heim, MusicContext.Tavern } },
        // the sailors' town above the clouds: the sea shanty and the build mode's town
        { MusicContext.Galewharf, new[] { MusicContext.Sailing, MusicContext.Village } },
        // exploring the overgrown halls: the curious walks of the day and the call to adventure
        { MusicContext.TowerCourtyard, new[] { MusicContext.Day, MusicContext.Menu } },
        // sneaking through the crypt and the marsh: the dungeon's caverns and Ironhill's deep earth
        { MusicContext.TowerCrypt, new[] { MusicContext.Dungeon, MusicContext.Ironhill } },
        // icy caverns and the glacier: Iceheim's peaks and the dungeon's caverns
        { MusicContext.TowerIce, new[] { MusicContext.Heim, MusicContext.Dungeon } },
        // the storm and the sky docks: the march of the brave and the arena's drive
        { MusicContext.TowerSky, new[] { MusicContext.War, MusicContext.Arena } },
        // a guardian: the dungeon boss and the arena
        { MusicContext.TowerGuardian, new[] { MusicContext.DungeonBoss, MusicContext.Arena } },
        // a floor boss: the raid boss's final stand
        { MusicContext.TowerFloorBoss, new[] { MusicContext.RaidBoss } },
        // looking up at the tower over the sea: the call to adventure and the sea
        { MusicContext.TowerIslet, new[] { MusicContext.Menu, MusicContext.Sailing } },
    };

    private static MusicContext[] Alike(MusicContext context) => AlikeContexts.TryGetValue(context, out var alike) ? alike : None;

    private void AddAll(IReadOnlyList<AudioClip> clips)
    {
        foreach (var clip in clips) if (clip) pool.Add(clip);
    }

    /// <summary>The next track of the situation: not the last one, and if it can be, not the same song either.</summary>
    private void PlayNext(float fade)
    {
        nextTrackAt = -1f;
        var clips = Pool(playing ?? MusicContext.Day);
        if (clips.Count == 0) return;

        AudioClip pick = null;
        for (var attempt = 0; attempt < 8 && pick == null; ++attempt)
        {
            var clip = clips[Random.Range(0, clips.Count)];
            if (clips.Count > 1 && clip == lastClip) continue;
            // two versions of one song are two tracks; prefer another song next, but take it if there is none
            if (attempt < 6 && Song(clip) == lastSong && HasOtherSong(clips)) continue;
            pick = clip;
        }
        if (!pick) pick = clips[0];

        lastClip = pick;
        lastSong = Song(pick);
        Play(pick, fade);
    }

    private bool HasOtherSong(List<AudioClip> clips)
    {
        foreach (var clip in clips) if (Song(clip) != lastSong) return true;
        return false;
    }

    /// <summary>A track's song: its name without the prompt number in front and the version mark at the end.</summary>
    private static string Song(AudioClip clip)
    {
        var name = clip ? clip.name : "";
        var dot = name.IndexOf('.');
        if (dot > 0 && dot <= 3 && char.IsDigit(name[0])) name = name.Substring(dot + 1);
        var bracket = name.LastIndexOf(" (");
        if (bracket > 0 && name.EndsWith(")")) name = name.Substring(0, bracket);
        return name.Trim();
    }

    /// <summary>
    /// Starts the fading of the provided AudioClip and the running clip
    /// </summary>
    /// <param name="clip">AudioClip to fade-in</param>
    public void Play(AudioClip clip) => Play(clip, fadeDuration);

    private void Play(AudioClip clip, float fade)
    {
        //Kill all playing
        for (var i = 0; i < fader.Length; ++i)
        {
            if (fader[i] != null)
            {
                StopCoroutine(fader[i]);
                fader[i] = null;
            }
        }

        //Fade-out the active play, if it is not silent (eg: first start)
        if (_player[ActivePlayer].isPlaying && _player[ActivePlayer].volume > 0)
        {
            fader[0] = FadeAudioSource(_player[ActivePlayer], 1f, fade, false, () => { fader[0] = null; });
            StartCoroutine(fader[0]);
        }
        else
        {
            _player[ActivePlayer].Stop();
        }

        //Fade-in the new clip
        int NextPlayer = (ActivePlayer + 1) % _player.Length;
        _player[NextPlayer].clip = clip;
        _player[NextPlayer].volume = 0f;
        gain[NextPlayer] = library ? library.Gain(clip) : 1f;
        _player[NextPlayer].Play();
        fader[1] = FadeAudioSource(_player[NextPlayer], gain[NextPlayer], fade, true, () => { fader[1] = null; });
        StartCoroutine(fader[1]);

        //Register new active player
        ActivePlayer = NextPlayer;
    }

    /// <summary>
    /// Fades a player in to the music volume or out to silence over <paramref name="duration"/>. The
    /// target is read every frame, so a volume change during a fade is kept. A player faded out is
    /// stopped, rather than left looping at zero.
    /// </summary>
    IEnumerator FadeAudioSource(AudioSource player, float trackGain, float duration, bool fadeIn, System.Action finishedCallback)
    {
        var start = player.volume;
        var elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            player.volume = Mathf.Lerp(start, fadeIn ? _volume * trackGain : 0f, elapsed / duration);
            yield return null;
        }

        player.volume = fadeIn ? _volume * trackGain : 0f;
        if (!fadeIn) player.Stop();

        finishedCallback?.Invoke();
    }
}
