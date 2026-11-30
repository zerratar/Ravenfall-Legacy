using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RavenNest.Combat;
using UnityEngine;

/// <summary>
///     One gate (a dungeon from v0.9.8, docs/tower-worlds-proposal.md section 16): a tower layout of a floor the stream
///     has reached, loaded as a place of its own (TowerManager.LoadGatePlace) and filled with that floor's monsters at
///     the gate's level, with one of its guardians at the end. The dungeon's event runs around it as before (announce,
///     joining, auto join, scrolls, rewards); this is the place and what happens in it:
///     <list type="bullet">
///         <item>the boss goal: through the rooms (a layout with a route), or through the place's monsters, then the
///         guardian;</item>
///         <item>the waves goal: the place's monsters come again in waves, then the guardian;</item>
///         <item>a red gate: knocked out players get back up inside instead of going home.</item>
///     </list>
///     Nothing in it counts for the tower's climb: its part has no objective but its guardian, and the tower's areas
///     never see it.
/// </summary>
public sealed class GateRun
{
    public enum GatePhase { Loading, Waiting, Fighting, Boss, Over }

    /// <summary>A room or the place may go this long without a monster falling before the way on opens anyway.</summary>
    public const float StallSeconds = 90f;

    /// <summary>The guardian comes when this share of a place without rooms is left standing.</summary>
    public const float BossAtShareLeft = 0.15f;

    /// <summary>A wave is over when this share of it is left (the stragglers go with it).</summary>
    public const float WaveShareLeft = 0.1f;

    /// <summary>A red gate is lost when its guardian still stands after this long.</summary>
    public const float RedGateSeconds = 15f * 60f;

    private readonly DungeonManager manager;
    private BossKit kit;
    private float lastProgress;
    private int lastAlive = -1;
    private float started;

    public GateDefinition Gate { get; }
    public TowerManager.GatePlace Place { get; private set; }
    public TowerFloor Floor => Place != null ? Place.Floor : null;
    public GatePhase Phase { get; private set; } = GatePhase.Loading;

    /// <summary>What chat and the panel call it: "A C-rank gate to the Crypt".</summary>
    public string Name { get; }

    /// <summary>The waves goal: the wave the group fights now (from 1) and how many there are.</summary>
    public int Wave { get; private set; }
    public int Waves { get; }

    /// <summary>The guardian while it stands (or lies, until the gate closes).</summary>
    public EnemyController Boss => Floor ? Floor.Boss : null;

    /// <summary>The guardian's level, known from the gate's numbers before it is out.</summary>
    public int BossLevel => Gate.Part?.Boss != null ? Math.Max(1, (int)Math.Round(Gate.Level * Gate.Part.Boss.LevelScale)) : Gate.Level;

    public string BossName => Gate.Part?.Boss?.Name ?? "";

    public float Seconds => Phase == GatePhase.Loading || Phase == GatePhase.Waiting ? 0f : Time.time - started;

    /// <summary>A red gate's time left, in seconds (0 for a plain gate).</summary>
    public float RedSecondsLeft => Gate.Red && started > 0f ? Mathf.Max(0f, RedGateSeconds - (Time.time - started)) : 0f;

    public GateRun(DungeonManager manager, GateDefinition gate)
    {
        this.manager = manager;
        Gate = gate;
        Waves = gate.Goal == GateGoal.Waves ? WavesFor(gate.Rank) : 0;
        Name = NameOf(gate);
    }

    /// <summary>How many waves a waves gate has: three for E to C, four for B and A, five for S.</summary>
    public static int WavesFor(GateRank rank) => rank <= GateRank.C ? 3 : rank <= GateRank.A ? 4 : 5;

    /// <summary>
    ///     "A C-rank gate to the Crypt". Now and then the old dungeon's name, for nostalgia (it was the only dungeon
    ///     there was until gates came).
    /// </summary>
    public static string NameOf(GateDefinition gate)
    {
        var area = Tower.AreaName(gate.Layout);
        if (area.StartsWith("The ")) area = "the " + area.Substring(4);
        if (UnityEngine.Random.value < 0.03f) return gate.Title + " to Lunas Tickle Basement";
        return gate.Title + " to " + area;
    }

    /// <summary>Loads the layout and fills it; false when it could not be loaded (the dungeon then uses its old place).</summary>
    public Task<bool> LoadAsync()
    {
        var done = new TaskCompletionSource<bool>();
        var tower = TowerManager.Instance;
        if (!tower || string.IsNullOrEmpty(Gate.Layout))
        {
            done.SetResult(false);
            return done.Task;
        }
        Place = tower.LoadGatePlace(Gate.Layout, place =>
        {
            if (place.Failed || !place.Floor || place.Unloading)
            {
                done.TrySetResult(false);
                return;
            }
            Fill();
            Phase = GatePhase.Waiting;
            done.TrySetResult(true);
        });
        return done.Task;
    }

    // the place filled for the gate, nothing coming back once it falls (a gate is cleared, not trained on)
    private void Fill()
    {
        var floor = Floor;
        if (!floor) return;
        floor.Apply(Gate.Part);
        foreach (var e in floor.Enemies) if (e) e.AutomaticRespawn = false;
        floor.GatePlayers = manager.GetPlayers();
    }

    /// <summary>
    ///     The players go in: the gate fits itself to them (its monsters' level and the level they count at), the place
    ///     is filled again at that level, and the first wave or room begins.
    /// </summary>
    public void Begin(IReadOnlyList<PlayerController> players)
    {
        if (!Floor) return;
        Gates.Fit(Gate, GroupLevel(players));
        Fill();
        Floor.SetPressure(TowerPressure.Of(players.Count, 1.0));
        Wave = Waves > 0 ? 1 : 0;
        Phase = GatePhase.Fighting;
        started = Time.time;
        lastProgress = Time.time;
        lastAlive = -1;
        if (Waves > 0) Announce(Localization.MSG_GATE_WAVE, Wave, Waves);
    }

    /// <summary>The level a group counts as: the average of its combat levels.</summary>
    public static int GroupLevel(IReadOnlyList<PlayerController> players)
    {
        var sum = 0;
        var count = 0;
        if (players != null)
        {
            foreach (var p in players)
            {
                if (!p || p.isDestroyed || p.Stats == null) continue;
                sum += p.Stats.CombatLevel;
                count++;
            }
        }
        return count == 0 ? 1 : Mathf.Max(1, sum / count);
    }

    /// <summary>One frame of the gate: the rooms, the waves, the guardian's moves, the way it ends.</summary>
    public void Update()
    {
        var floor = Floor;
        if (!floor || Phase == GatePhase.Over || Phase == GatePhase.Loading || Phase == GatePhase.Waiting) return;
        FollowGroup();

        if (Gate.Red && RedSecondsLeft <= 0f)
        {
            Phase = GatePhase.Over;
            manager.EndDungeonFailed(false);
            Announce(Localization.MSG_GATE_RED_TIME, BossName);
            return;
        }

        if (Phase == GatePhase.Boss)
        {
            var boss = Boss;
            if (!boss)
            {
                Phase = GatePhase.Over;
                manager.EndDungeonFailed(false);
                return;
            }
            if (boss.Stats.IsDead)
            {
                Phase = GatePhase.Over;
                kit?.End();
                manager.EndDungeonSuccess();
                return;
            }
            kit?.Update();
            return;
        }

        // Fighting: how much stands, and how long since something fell
        var route = floor.Route && floor.Route.Valid ? floor.Route : null;
        var alive = route ? floor.AliveIn(Mathf.Min(route.Active, route.Hold)) : floor.AliveEnemies();
        if (alive != lastAlive)
        {
            lastAlive = alive;
            lastProgress = Time.time;
        }
        var stalled = Time.time - lastProgress >= StallSeconds;

        if (Waves > 0)
        {
            var total = Mathf.Max(1, floor.Enemies.Count);
            if (alive > Mathf.CeilToInt(total * WaveShareLeft) && !stalled) return;
            if (Wave >= Waves)
            {
                BeginBoss();
                return;
            }
            Wave++;
            Fill();
            Floor.SetPressure(TowerPressure.Of(manager.GetAlivePlayerCount(), 1.0));
            lastAlive = -1;
            lastProgress = Time.time;
            Announce(Localization.MSG_GATE_WAVE, Wave, Waves);
            return;
        }

        if (route)
        {
            // TowerRoute opens the rooms before the hold by itself; past the hold is the guardian's room
            if (route.Active < route.Hold) return;
            if (alive > 0 && !stalled) return;
            BeginBoss();
            return;
        }

        var all = Mathf.Max(1, floor.Enemies.Count);
        if (alive > Mathf.FloorToInt(all * BossAtShareLeft) && !stalled) return;
        BeginBoss();
    }

    private void BeginBoss()
    {
        var floor = Floor;
        if (floor.Route && floor.Route.Valid) floor.Route.OpenToBoss();
        var pressure = TowerPressure.Of(Mathf.Max(1, manager.GetAlivePlayerCount()), 1.0);
        var boss = floor.SpawnBoss(pressure);
        if (!boss)
        {
            Shinobytes.Debug.LogError("Gate: " + Gate.Layout + " has no template for the guardian " + Gate.Part.Boss?.Model);
            Phase = GatePhase.Over;
            manager.EndDungeonFailed(false);
            return;
        }
        Phase = GatePhase.Boss;
        kit = new BossKit(boss, Gate.Part, floor, Fighters, (message, args) => Announce(message, args));
        foreach (var p in manager.GetPlayers()) if (p) p.ClearTarget();
        Announce(Localization.MSG_GATE_GUARDIAN, BossName, BossLevel);
    }

    // the players in the gate who stand now
    private List<PlayerController> Fighters()
    {
        var list = new List<PlayerController>();
        foreach (var p in manager.GetPlayers())
            if (p && !p.isDestroyed && p.dungeonHandler != null && p.dungeonHandler.InDungeon && !p.Stats.IsDead) list.Add(p);
        return list;
    }

    /// <summary>
    ///     Whom a player goes for: the guardian's helpers first, then the guardian; before it, the nearest monster of the
    ///     rooms the group has reached.
    /// </summary>
    public EnemyController NextTarget(PlayerController player)
    {
        var floor = Floor;
        if (!floor || !player) return null;
        if (Phase == GatePhase.Boss)
        {
            var add = floor.NearestAdd(player.Position);
            if (add) return add;
            var boss = Boss;
            return boss && !boss.Stats.IsDead ? boss : null;
        }
        if (Phase != GatePhase.Fighting) return null;
        return floor.NearestEnemy(player.Position);
    }

    /// <summary>The monsters of the place, the guardian's helpers and the guardian (for the aggro of those near a fight).</summary>
    public IReadOnlyList<EnemyController> Enemies()
    {
        var list = new List<EnemyController>();
        var floor = Floor;
        if (!floor) return list;
        list.AddRange(floor.Enemies);
        list.AddRange(floor.Adds);
        if (floor.Boss) list.Add(floor.Boss);
        return list;
    }

    /// <summary>The monsters and the guardian's helpers still standing; not the guardian (it has its own bar).</summary>
    public int AliveEnemies()
    {
        var floor = Floor;
        if (!floor) return 0;
        return floor.AliveEnemies() + floor.AliveAdds();
    }

    /// <summary>Where players arrive and get back up: the room the group has reached.</summary>
    public Vector3 StartingPoint => Floor ? Floor.Spawn : Vector3.zero;

    /// <summary>Where a knocked out player in a red gate gets back up: by the arrival of the room the group is in.</summary>
    public Vector3 RespawnSpot()
    {
        var spot = StartingPoint;
        var offset = UnityEngine.Random.insideUnitCircle * 3f;
        spot += new Vector3(offset.x, 0f, offset.y);
        if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
        return spot;
    }

    // what the dungeon camera looks at: a point that follows the group (a tower place is far bigger than the old
    // dungeon's rooms, and the players walk off after its monsters)
    private Transform cameraPoint;

    /// <summary>
    ///     What the dungeon camera looks at: the middle of the players who stand, drawn toward the guardian in its
    ///     fight; the arrival before anyone is in.
    /// </summary>
    public Transform CameraPoint
    {
        get
        {
            if (!Floor) return null;
            if (!cameraPoint)
            {
                cameraPoint = new GameObject("Gate Camera Point").transform;
                cameraPoint.position = StartingPoint;
            }
            return cameraPoint;
        }
    }

    // the camera point eases toward where the fight is
    private void FollowGroup()
    {
        var point = CameraPoint;
        if (!point) return;
        var sum = Vector3.zero;
        var count = 0;
        foreach (var p in manager.GetPlayers())
        {
            if (!p || p.isDestroyed || p.Stats.IsDead || p.dungeonHandler == null || !p.dungeonHandler.InDungeon) continue;
            sum += p.Position;
            count++;
        }
        var want = count > 0 ? sum / count : StartingPoint;
        var boss = Boss;
        if (Phase == GatePhase.Boss && boss && !boss.Stats.IsDead) want = Vector3.Lerp(want, boss.transform.position, 0.4f);
        point.position = Vector3.Lerp(point.position, want, 1f - Mathf.Exp(-3f * Time.deltaTime));
    }

    /// <summary>"Room 2 of 4", "Wave 2 of 3", "Guardian" for the panel.</summary>
    public string Progress
    {
        get
        {
            if (Phase == GatePhase.Boss) return Localization.UI_GATE_GUARDIAN;
            if (Waves > 0) return string.Format(Localization.UI_GATE_WAVE, Wave, Waves);
            var floor = Floor;
            var route = floor && floor.Route && floor.Route.Valid ? floor.Route : null;
            if (route) return string.Format(Localization.UI_GATE_ROOM, Mathf.Min(route.Active + 1, route.FightingRooms), route.FightingRooms);
            return Localization.UI_GATE_CLEAR;
        }
    }

    /// <summary>The gate closes: the guardian's marks go, its scene unloads.</summary>
    public void Close()
    {
        kit?.End();
        kit = null;
        Phase = GatePhase.Over;
        if (cameraPoint) UnityEngine.Object.Destroy(cameraPoint.gameObject);
        cameraPoint = null;
        var floor = Floor;
        if (floor)
        {
            floor.DespawnBoss();
            floor.GatePlayers = null;
        }
        var tower = TowerManager.Instance;
        if (tower && Place != null) tower.UnloadGatePlace(Place);
    }

    private void Announce(string message, params object[] args)
    {
        var game = GameManager.Instance;
        if (!game || game.RavenBot == null || game.HasMessageFilter("DungeonResult")) return;
        var texts = new object[args.Length];
        for (var i = 0; i < args.Length; i++) texts[i] = args[i]?.ToString() ?? "";
        game.RavenBot.Announce(message, texts);
    }
}
