using Assets.Scripts;
using RavenNest.Models;
using Shinobytes.Linq;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class DungeonManager : MonoBehaviour, IEvent
{
    private const int MinPlayerCountForHealthScaling = 10;

    [SerializeField] private DungeonController[] dungeons;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject dungeonBossPrefab;
    [SerializeField] private DungeonNotifications dungeonNotifications;
    [SerializeField] private float minTimeBetweenDungeons = 900;
    [SerializeField] private float maxTimeBetweenDungeons = 2700;
    [SerializeField] private float timeForDungeonStart = 120;
    [SerializeField] private float notificationUpdate = 30;
    [SerializeField] private EnemyPool dungeonEnemyPool;

    [Header("Dungeon Boss Settings")]
    [SerializeField] private float healthScale = 100f;
    [SerializeField] private float equipmentStatsScale = 0.33f;
    [SerializeField] private float combatStatsScale = 0.75f;
    [SerializeField] private float mobsCombatStatsScale = 0.33f;

    private float lastDungeonRewardTime;

    private readonly object mutex = new object();

    private readonly HashSet<Guid> joinedPlayerId = new();
    private readonly List<PlayerController> joinedPlayers = new();
    private readonly List<PlayerController> deadPlayers = new();
    private readonly List<PlayerController> alivePlayers = new();

    private DungeonController currentDungeon;

    // the gate of this dungeon (v0.9.8, docs/tower-worlds-proposal.md section 16), or null when the old place runs
    private GateRun gate;

    /// <summary>The gate open now, or null (none, or the old dungeon's place because no gate could load).</summary>
    public GateRun Gate => gate;

    private float dungeonStartTimer;
    private float nextDungeonTimer;
    private float notificationTimer;
    private DateTime startedTime;

    public PlayerController Initiator { get; private set; }

    private DungeonManagerState state;
    public float SecondsUntilStart => dungeonStartTimer;
    public float SecondsUntilNext => nextDungeonTimer;
    public DungeonNotifications Notifications => dungeonNotifications;
    public bool Active => state == DungeonManagerState.Active || state == DungeonManagerState.Started;
    public bool Started => state == DungeonManagerState.Started;
    public DungeonController Dungeon => currentDungeon;
    public bool IsBusy { get; internal set; }
    public TimeSpan Elapsed => DateTime.UtcNow - startedTime;

    private bool yieldSpecialReward = false;

    private int dungeonIndex;
    private DungeonBossController generatedBoss;

    public string RequiredCode;

    public int Counter => dungeonIndex;

    private ConcurrentQueue<Func<Task>> rewardQueue = new ConcurrentQueue<Func<Task>>();

    public bool HasBeenAnnounced { get; private set; }

    public string EventName => PlaceName;

    public bool IsEventActive => Active && (gate != null || Dungeon != null && Dungeon?.BossRoom?.Boss != null);

    /// <summary>What it is called: the gate's name, the old dungeon's, or "Dungeon".</summary>
    public string PlaceName => gate != null ? gate.Name : Dungeon ? Dungeon.Name : "Dungeon";

    /// <summary>A gate or the old place is there (the dungeon is open or running).</summary>
    public bool HasPlace => gate != null || Dungeon;

    /// <summary>The boss while it is there: the gate's guardian or the old dungeon's boss.</summary>
    public EnemyController BossEnemy => gate != null ? gate.Boss : Boss ? Boss.Enemy : null;

    /// <summary>The boss's level: known for a gate before its guardian is out.</summary>
    public int BossLevel => gate != null ? gate.BossLevel : Boss && Boss.Enemy ? Boss.Enemy.Stats.CombatLevel : 0;

    /// <summary>What the dungeon camera looks at.</summary>
    public Transform CameraPoint => gate != null ? gate.CameraPoint : Dungeon ? Dungeon.CameraPoint : null;

    /// <summary>The fight with the boss is on (the old boss room, or a gate's guardian).</summary>
    public bool InBossFight => gate != null ? gate.Phase == GateRun.GatePhase.Boss : Dungeon && Dungeon.Room && Dungeon.Room.RoomType == DungeonRoomType.Boss;

    private int isProcessingRewardQueue;
    private float adjustStatsTimer;

    public Vector3 StartingPoint
    {
        get
        {
            if (gate != null) return gate.StartingPoint;
            if (!this.Dungeon)
            {
                return Vector3.zero;
            }

            if (this.Dungeon.HasStartingPoint)
            {
                return this.Dungeon.StartingPoint;
            }

            var dsp = this.Dungeon.GetComponentInChildren<DungeonStartingPoint>();
            if (!dsp)
            {
                return Vector3.zero;
            }

            return dsp.transform.position + dsp.Offset;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsAlive(EnemyController x)
    {
        return !x.Stats.IsDead && x.Stats.Health.CurrentValue > 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetEnemyCount()
    {
        if (gate != null) return gate.Enemies().Count;
        return dungeonEnemyPool.HasLeasedEnemies ? dungeonEnemyPool.GetLeasedEnemies().Count : 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetAliveEnemyCount()
    {
        if (gate != null) return gate.AliveEnemies();
        return dungeonEnemyPool.HasLeasedEnemies ? dungeonEnemyPool.GetLeasedEnemies().Count(IsAlive) : 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasAliveEnemies()
    {
        if (gate != null) return gate.AliveEnemies() > 0;
        return dungeonEnemyPool.HasLeasedEnemies ? dungeonEnemyPool.GetLeasedEnemies().Any(IsAlive) : false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<EnemyController> GetAliveEnemies()
    {
        if (gate != null) return gate.Enemies().AsList(x => x && IsAlive(x) && x != gate.Boss);
        return dungeonEnemyPool.HasLeasedEnemies ? dungeonEnemyPool.GetLeasedEnemies().AsList(IsAlive) : new List<EnemyController>();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<EnemyController> GetEnemies()
    {
        if (gate != null) return gate.Enemies();
        return dungeonEnemyPool.HasLeasedEnemies ? dungeonEnemyPool.GetLeasedEnemies() : new List<EnemyController>();
    }

    internal EnemyController GetNextEnemyTarget(PlayerController player)
    {
        if (gate != null) return gate.NextTarget(player);
        var room = Dungeon.Room;
        var roomType = room.RoomType;

        if (roomType == DungeonRoomType.Start)
            return null;

        if (roomType == DungeonRoomType.Boss && room.Boss)
            return room.Boss.Enemy;

        if (roomType == DungeonRoomType.Room)
            return room.GetNextEnemyTarget(player);

        return null;
    }

    public DungeonBossController Boss
    {
        get
        {
            if (!Dungeon)
            {
                return null;
            }

            return Dungeon.BossRoom?.Boss;
        }
        set
        {
            if (Dungeon && Dungeon.BossRoom)
                Dungeon.BossRoom.Boss = value;

            generatedBoss = value;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        if (!gameManager) gameManager = FindAnyObjectByType<GameManager>();

        // level sync in a gate (docs/tower-worlds-proposal.md section 16)
        CombatRules.SyncGateLevel = f => f is PlayerController p && p.dungeonHandler != null ? p.dungeonHandler.SyncLevel : 0;

        if (dungeons == null || dungeons.Length == 0)
        {
            dungeons = GetComponentsInChildren<DungeonController>(true);
        }

        ScheduleNextDungeon();
    }

    /// <summary>
    ///     While the climb's part waits for sigils, the next gate opens within this many seconds (the usual wait is 25
    ///     minutes to two and a half hours, longer than a part takes).
    /// </summary>
    public const float SigilGateSeconds = 20f * 60f;

    private void ScheduleNextDungeon()
    {
        nextDungeonTimer = UnityEngine.Random.Range(minTimeBetweenDungeons, maxTimeBetweenDungeons);
        var tower = TowerManager.Instance;
        if (tower && tower.NeedsSigils()) nextDungeonTimer = Mathf.Min(nextDungeonTimer, UnityEngine.Random.Range(SigilGateSeconds * 0.5f, SigilGateSeconds));

    }

    internal int GetPlayerCount()
    {
        return joinedPlayers.Count;
    }

    internal IReadOnlyList<PlayerController> GetPlayers()
    {
        lock (mutex) return joinedPlayers;
    }

    internal int GetAlivePlayerCount()
    {
        return alivePlayers.Count;
    }

    internal int GetDeadPlayerCount()
    {
        return deadPlayers.Count;
    }

    internal IReadOnlyList<PlayerController> GetAlivePlayers()
    {
        return alivePlayers;
    }

    // Update is called once per frame
    private void Update()
    {
        if (PlayerSettings.Instance.DisableDungeons.GetValueOrDefault())
        {
            return;
        }

        if (GameCache.IsAwaitingGameRestore)
        {
            rewardQueue.Clear();
            return;
        }

        if (rewardQueue.Count > 0 && Interlocked.CompareExchange(ref isProcessingRewardQueue, 1, 0) == 0)
        {
            ProcessRewardQueueAsync();
        }

        if (adjustStatsTimer > 0)
        {
            adjustStatsTimer -= GameTime.deltaTime;
            if (adjustStatsTimer <= 0 && gate == null)
            {
                AdjustEnemyStats();
                AdjustBossStats();
            }
        }

        UpdateDungeonTimer();
        UpdateDungeonStartTimer();
        UpdateDungeon();
        if (Started && gate != null) gate.Update();
    }

    private async Task ProcessRewardQueueAsync()
    {
        try
        {
            if (rewardQueue.TryDequeue(out var addItems))
            {
                rewardQueue.Clear();
                await addItems();
            }
        }
        catch
        {
            rewardQueue.Clear();
        }
        finally
        {
            Interlocked.Exchange(ref isProcessingRewardQueue, 0);
        }
    }

    public void ToggleDungeon()
    {
        StartCoroutine(DoBadThings());
    }

    private IEnumerator DoBadThings()
    {
        //Shinobytes.Debug.LogWarning("Generating 100 dungeons...");
        //var start = DateTime.Now;
        //for (var i = 0; i < 100; ++i)
        //{
        if (this.state == DungeonManagerState.None)
        {
            yield return ForceActivateDungeon();
        }
        else
        {
            EndDungeonFailed();
            yield return null;
        }
        //}

        //Shinobytes.Debug.LogWarning("Took " + (DateTime.Now - start).TotalSeconds + " seconds.");
    }

    private void UpdateDungeon()
    {
        if (Keybinds.Pressed(Keybinds.Action.NextPlayer) && !gameManager.Tavern.IsActivated)
        {
            if (gameManager.Camera.ForcedFreeCamera)
            {
                gameManager.Camera.ReleaseFreeCamera();
            }
        }

        if (!Started)
        {
            return;
        }

        if (!Active)
        {
            // try force ending the event if it's still active
            gameManager.Events.End(this);
            return;
        }

        // In a dungeon the next player key leaves the free camera and the free camera key toggles it,
        // since the dungeon camera does not follow players one by one.
        if (Keybinds.Pressed(Keybinds.Action.FreeCamera))
        {
            if (gameManager.Camera.ForcedFreeCamera)
            {
                gameManager.Camera.ReleaseFreeCamera();
            }
            else
            {
                gameManager.Camera.ForceFreeCamera(false);
            }
        }
        else if (Keybinds.Pressed(Keybinds.Action.NextPlayer) && gameManager.Camera.ForcedFreeCamera)
        {
            gameManager.Camera.ReleaseFreeCamera();
        }

        gameManager.Camera.EnableDungeonCamera();

        UpdateDungeonUI();

        lock (mutex)
        {
            if (deadPlayers.Count == joinedPlayers.Count || joinedPlayers.All(x => !x || x == null))
            {
                EndDungeonFailed();
                return;
            }

            foreach (var alive in alivePlayers)
            {
                if (!alive.TrainingHealing)
                {
                    continue;
                }

                if (alive.Attackers.Count > 0)
                {
                    continue;
                }

                var enemy = GetNextEnemyTarget(alive);
                if (enemy != null && !enemy.TargetPlayer)
                {
                    enemy.SetTarget(alive);
                }
            }
        }
    }

    internal IReadOnlyList<EnemyController> GetEnemiesNear(Vector3 position)
    {
        var enemies = GetAliveEnemies();
        if (enemies.Count == 0)
        {
            return null;
        }

        return enemies.AsList(x => Vector3.Distance(position, x.Position) <= x.AggroRange);
    }

    private void HideDungeonUI()
    {
        Notifications.HideInformation();
    }

    private void UpdateDungeonUI()
    {
        if (this.Dungeon && Started && gate == null)
        {
            Notifications.UpdateInformation(this.GetAlivePlayerCount(), this.GetAliveEnemyCount(), this.Boss);
        }
    }

    private async Task<bool> ActivateDungeon(bool hasInitiator, PlayerController initiator = null, Action<string> onActivated = null)
    {
        try
        {
            if (gameManager.Events.TryStart(this, hasInitiator))
            {

                HasBeenAnnounced = false;

                await Notifications.OnDungeonActivated();

                var gateOpened = await OpenGate();
                if (!gateOpened) SelectRandomDungeon();

                if (gateOpened || SpawnDungeonBoss())
                {
                    Shinobytes.Debug.Log($"Dungeon #{(dungeonIndex + 1)} has been activated: " + PlaceName);
                    Initiator = initiator;
                    state = DungeonManagerState.Active;
                    dungeonStartTimer = timeForDungeonStart;
                    nextDungeonTimer = 0f;
                    RequiredCode = gameManager.RequireCodeForDungeonOrRaid ? EventCode.New() : null;

                    // the gate's portal opens on an island, with its beam to the tower (GatePortal)
                    if (gateOpened && gate != null)
                    {
                        try { GatePortal.OpenForGate(gate.Gate); }
                        catch (Exception exc) { Shinobytes.Debug.LogError("Gate portal could not be opened: " + exc); }
                    }

                    if (onActivated != null)
                    {
                        onActivated(RequiredCode);
                    }
                    else
                    {
                        AnnounceDungeon(RequiredCode);
                    }

                    AutoJoinPlayers();
                }
                else
                {
                    Shinobytes.Debug.LogError($"Dungeon #{(dungeonIndex + 1)} boss could not be spawned.");
                    gameManager.Events.End(this);
                    return false;
                }

                gameManager.dungeonStatsJson.Update();
            }
            else
            {
                if (gameManager.Events.IsEventCooldownActive)
                {
                    Shinobytes.Debug.LogWarning("Dungeon could not be started. There is an active cooldown. " + gameManager.Events.EventCooldownTimeLeft + " seconds left.");
                }
                else
                {
                    Shinobytes.Debug.LogWarning("Dungeon could not be started.");
                }

                nextDungeonTimer = gameManager.Events.RescheduleTime;
                return false; // nothing opened: a scroll used for it is refunded by the caller (it said true, so it was not)
            }
            return true;
        }
        catch (Exception exc)
        {
            gameManager.Events.End(this);
            Shinobytes.Debug.LogError("Error trying to activate dungeon: " + exc);
            return false;
        }
    }

    // Everyone with auto join on is charged in one call when the dungeon opens, and only those the server took the coins
    // from join. The server used to work it out from the join counts in the saves, which was not reliable.
    private async void AutoJoinPlayers()
    {
        var autoJoinCost = gameManager.SessionSettings.AutoJoinDungeonCost;
        var candidates = new List<PlayerController>();
        foreach (var player in gameManager.Players.GetAllPlayers())
        {
            // a regatta racer finishes the race first (the dungeon would put the boat away and knock them out)
            // nor anyone held where they are (the tower, Ravebridge, a war, a duel): they were charged and pulled out
            // mid-climb
            if (player.IsBot || Regatta.InRace(player) || player.HeldForEvents ||
                CanJoin(player) != DungeonJoinResult.CanJoin ||
                Initiator == player ||
                player.dungeonHandler.AutoJoinCounter <= 0)
            {
                continue;
            }

            candidates.Add(player);
        }

        if (candidates.Count == 0)
        {
            return;
        }

        // players short of coins are asked too, since a patron's free join needs none; if they could not join they
        // are left out quietly as before
        int[] results = null;
        try
        {
            var ids = new Guid[candidates.Count];
            for (var i = 0; i < ids.Length; ++i) ids[i] = candidates[i].Id;
            results = await gameManager.RavenNest.Players.AutoJoinDungeonResults(ids);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("Auto join dungeon could not be charged, joining " + candidates.Count + " players without it: " + exc.Message);
        }

        var playersToJoin = new List<PlayerController>();
        var playersFailed = new List<PlayerController>();
        var playersAtLimit = new List<PlayerController>();
        for (var i = 0; i < candidates.Count; ++i)
        {
            var player = candidates[i];
            if (!player || CanJoin(player) != DungeonJoinResult.CanJoin)
            {
                continue;
            }

            if (results != null)
            {
                var result = i < results.Length ? results[i] : AutoJoinResult.NotEnoughCoins;
                if (result == AutoJoinResult.PersonalLimitReached)
                {
                    playersAtLimit.Add(player);
                    continue;
                }
                if (!AutoJoinResult.Joined(result))
                {
                    if (player.Resources.Coins >= autoJoinCost) playersFailed.Add(player);
                    continue;
                }
            }
            else if (player.Resources.Coins < autoJoinCost)
            {
                // the server could not be asked: everyone joins free, as before only those who could have paid
                continue;
            }

            if (player.dungeonHandler.AutoJoinCounter != int.MaxValue)
            {
                player.dungeonHandler.AutoJoinCounter--;
            }

            // the cost: the server's coin update (ResourceUpdate) brings the new amount; changing it here too raced that update

            player.dungeonHandler.AutoJoinCount++;
            playersToJoin.Add(player);
            Join(player);
        }

        if (playersToJoin.Count > 0)
        {
            gameManager.AnnounceAutoDungeonJoin(playersToJoin);
        }

        if (playersFailed.Count > 0)
        {
            gameManager.AnnounceAutoDungeonJoinFailed(playersFailed);
        }

        gameManager.AnnounceAutoJoinLimitReached(playersAtLimit);
    }

    public async Task<bool> ForceActivateDungeon()
    {
        return await ActivateDungeon(true, null, null);
    }

    public async Task<bool> ActivateDungeon(PlayerController initiator = null, Action<string> onActivated = null)
    {
        return await ActivateDungeon(initiator != null, initiator, onActivated);
    }

    public void ForceStartDungeon()
    {
        if (state != DungeonManagerState.Active)
            return;

        notificationTimer = 0f;
        nextDungeonTimer = 0f;
        dungeonStartTimer = 0f;
        Notifications.Hide();
        StartDungeon();
    }
    internal bool JoinedDungeon(PlayerController player)
    {
        lock (mutex)
        {
            return joinedPlayerId.Contains(player.Id);
        }
    }

    internal void Remove(PlayerController player)
    {
        lock (mutex)
        {
            joinedPlayerId.Remove(player.Id);
            joinedPlayers.Remove(player);
            deadPlayers.Remove(player);
            player.dungeonHandler.Clear();
        }
    }
    public DungeonJoinResult CanJoin(PlayerController player)
    {
        if (!Active) return DungeonJoinResult.NoActiveDungeon;

        if (!player || player == null)
        {
            return DungeonJoinResult.Error;
        }

        lock (mutex)
        {
            if (joinedPlayerId.Contains(player.Id))
                return DungeonJoinResult.AlreadyJoined;

            return DungeonJoinResult.CanJoin;
        }
    }

    public DungeonJoinResult CanJoin(PlayerController player, string code)
    {
        var result = CanJoin(player);
        if (result == DungeonJoinResult.CanJoin && !EventCode.Matches(this.RequiredCode, code))
        {
            return DungeonJoinResult.WrongCode;
        }
        return result;
    }

    public void Join(PlayerController player)
    {
        if (!Active) return;
        if (!player || player == null)
        {
            return;
        }

        lock (mutex)
        {
            if (joinedPlayerId.Contains(player.Id)) return;

            // don't interrupt until we are teleported to the dungeon.
            //player.InterruptAction();

            joinedPlayerId.Add(player.Id);
            joinedPlayers.Add(player);
            alivePlayers.Add(player);

            SpawnEnemies();

            adjustStatsTimer = 0.5f;
        }
    }

    /// <summary>Back up in a red gate (knocked out players get up inside it): standing again.</summary>
    public void PlayerBack(PlayerController player)
    {
        lock (mutex)
        {
            if (!player || !joinedPlayerId.Contains(player.Id)) return;
            deadPlayers.Remove(player);
            if (!alivePlayers.Contains(player)) alivePlayers.Add(player);
        }
    }

    public void PlayerDied(PlayerController player)
    {
        alivePlayers.Remove(player);
        if (deadPlayers.Contains(player)) return;
        deadPlayers.Add(player);
    }

    public void EndDungeonSuccess()
    {
        Shinobytes.Debug.Log("Dungeon ended in a success.");
        var players = GetPlayers();

        foreach (var player in players)
        {
            player.dungeonHandler.OnExit();
        }

        dungeonIndex++;

        //Debug.LogWarning("EndDungeonSuccess");
        // 1. reward all players
        RewardPlayers();

        // 2. show some victory UI
        ResetDungeon();

        gameManager.dungeonStatsJson.Update();
    }

    public void EndDungeonFailed(bool notifyChat = true)
    {
        if (notifyChat)
        {
            Shinobytes.Debug.Log("The dungeon has ended without any surviving players.");
        }
        else
        {
            Shinobytes.Debug.Log("The dungeon was stopped by a user.");
        }

        var players = GetPlayers();
        foreach (var player in players)
        {
            player.dungeonHandler.OnExit();
        }

        dungeonIndex++;

        //Debug.LogWarning("EndDungeonFailed");
        // 1. show sad UI
        ResetDungeon();

        if (notifyChat && !gameManager.HasMessageFilter("DungeonResult"))
        {
            gameManager.RavenBot.Announce(Localization.MSG_DUNGEON_ENDED_NO_SURVIVORS);
        }

        gameManager.dungeonStatsJson.Update();
    }

    private bool SpawnDungeonBoss()
    {
        if (!dungeonBossPrefab)
        {
            Shinobytes.Debug.LogError("NO DUNGEON BOSS PREFAB SET!!!");
            return false;
        }

        try
        {
            var players = gameManager.Players.GetAllPlayers();
            var highestStats = players.Max(x => x.Stats);
            var lowestStats = players.Min(x => x.Stats);
            var rngLowEq = players.Min(x => x.EquipmentStats);
            var rngHighEq = players.Max(x => x.EquipmentStats);

            Dungeon.BossRoom.Boss =
                  Instantiate(dungeonBossPrefab, Dungeon.BossSpawnPoint, Quaternion.identity)
                 .GetComponent<DungeonBossController>();

            if (!this.Boss)
            {
                Shinobytes.Debug.LogError("Failed to spawn dungeon boss. Unknown reason");
                return false;
            }

            var config = Dungeon.ActiveDungeonType;
            var combatScale = BossCombatScale(config);
            Boss.Create(
                lowestStats * combatStatsScale * combatScale,
                highestStats * combatStatsScale * combatScale,
                rngLowEq * equipmentStatsScale * combatScale,
                rngHighEq * equipmentStatsScale * combatScale,
                GetBossHealthScale());
            ApplyBossPool(config);

            return true;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Unable to create dungeon boss. Error: " + exc.Message);
            return false;
        }
    }

    private void AdjustEnemyStats()
    {
        var enemies = this.dungeonEnemyPool.GetLeasedEnemies();

        if (enemies.Count == 0)
        {
            return;
        }

        lock (mutex)
        {
            //generatedEnemies = generatedEnemies.Where(x => x != null && x.gameObject != null && x.transform != null).ToArray();

            var highestStats = joinedPlayers.Max(x => x.Stats);
            var lowestStats = joinedPlayers.Min(x => x.Stats);
            var rngLowEq = joinedPlayers.Min(x => x.EquipmentStats);
            var rngHighEq = joinedPlayers.Max(x => x.EquipmentStats);

            var avgCombatLevel = joinedPlayers.Sum(x => x.Stats.CombatLevel) / joinedPlayers.Count;
            var lerpAmount = avgCombatLevel / highestStats.CombatLevel;

            var avgDefense = joinedPlayers.Sum(x => x.Stats.Defense.Level) / joinedPlayers.Count;

            var config = Dungeon.ActiveDungeonType;
            foreach (var enemy in enemies)
            {
                var starting = lowestStats;
                var high = lowestStats + highestStats;
                enemy.Stats = Skills.Max(starting, Skills.Lerp(starting, high, lerpAmount) * mobsCombatStatsScale * config.MobsDifficultyScale);

                // ugly hax, but will at least make enemies possible to kill.
                if (enemy.Stats.Defense.CurrentValue > avgDefense)
                {
                    enemy.Stats.Defense.CurrentValue = avgDefense;
                }
            }
        }
    }

    private void AdjustBossStats()
    {
        lock (mutex)
        {
            if (!this.Boss)
            {
                return;
            }

            var highestStats = joinedPlayers.Max(x => x.Stats);
            var lowestStats = joinedPlayers.Min(x => x.Stats);
            var rngLowEq = joinedPlayers.Min(x => x.EquipmentStats);
            var rngHighEq = joinedPlayers.Max(x => x.EquipmentStats);

            var config = Dungeon.ActiveDungeonType;
            var combatScale = BossCombatScale(config);
            Boss.SetStats(
                lowestStats * combatStatsScale * combatScale,
                highestStats * combatStatsScale * combatScale,
                rngLowEq * equipmentStatsScale * combatScale,
                rngHighEq * equipmentStatsScale * combatScale,
                GetBossHealthScale());
            ApplyBossPool(config);
        }
    }

    // Combat v2's dungeon boss tuning (docs/combat-v2-design.md; the simulator's "bosses tuned"): Normal bosses fell in
    // under a minute and Heroic ones (2.5 times stronger) knocked a ten player group down 30 to 40 times. With the new
    // combat a dungeon type's combat scale moves toward 1 (2.5 becomes about 1.4) and the boss's health pool grows,
    // three times on Normal and twice on Heroic: Normal takes 1 to 3 minutes for ten players, Heroic about twice that.
    private const float BossCombatEase = 0.27f;
    private const float NormalBossPool = 3f;
    private const float HeroicBossPool = 2f;

    private static float BossCombatScale(DungeonType config)
    {
        return CombatRules.Enabled ? 1f + (config.BossCombatScale - 1f) * BossCombatEase : config.BossCombatScale;
    }

    private void ApplyBossPool(DungeonType config)
    {
        if (!CombatRules.Enabled || !Boss || Boss.Enemy == null || Boss.Enemy.Stats == null) return;
        var health = Boss.Enemy.Stats.Health;
        var pool = config.BossHealthScale > 1f ? HeroicBossPool : NormalBossPool;
        health.GearHealth = 0;
        health.GearHealth = (int)(health.MaxValue * (pool - 1f));
        health.CurrentValue = health.MaxValue;
    }

    private float GetBossHealthScale()
    {
        lock (mutex)
        {
            var playerCount = Mathf.Max(MinPlayerCountForHealthScaling, joinedPlayers.Count);
            var config = Dungeon.ActiveDungeonType;
            return healthScale * (playerCount / (float)MinPlayerCountForHealthScaling) * config.BossHealthScale;
        }
    }
    private void RewardPlayers()
    {
        lock (mutex)
        {
            var timeSinceLastReward = Time.time - lastDungeonRewardTime;
            if (timeSinceLastReward >= 5 || lastDungeonRewardTime <= 0)
            {
                RewardItemDrops(joinedPlayers);

                foreach (var player in joinedPlayers)
                {
                    if (gate != null) AddGateExperience(player);
                    else Dungeon.AddExperienceReward(player);
                }
            }
            else
            {
#if DEBUG
                Shinobytes.Debug.LogWarning("Dungeon ended very quickly. We will be skipping the reward this time.");
#endif
            }
            lastDungeonRewardTime = Time.time;
        }
    }

    public async void RewardItemDrops(IReadOnlyList<PlayerController> joinedPlayers)
    {
        var playersToBeRewarded = joinedPlayers.Select(x => x.Id).ToArray();
        if (gate != null)
        {
            var g = gate.Gate;
            await RewardGateAsync((int)g.Rank, g.BossStep, g.Red, gate.ExtraRolls, playersToBeRewarded);
            return;
        }
        var config = Dungeon.ActiveDungeonType;
        await RewardPlayersAsync(config.Tier, playersToBeRewarded);
    }

    public async Task RewardPlayersAsync(DungeonTier tier, Guid[] playersToBeRewarded, int retryCount = 0)
    {
        if (playersToBeRewarded == null || playersToBeRewarded.Length == 0)
        {
            return;
        }

        if (retryCount > 0)
        {
            if (retryCount > 1000)
            {
                return;
            }

            if (retryCount > 30)
            {
                await Task.Delay(60_000);
            }
            else
            {
                await Task.Delay((int)MathF.Min(retryCount * 1000, 10000));
            }
        }

        // make sure we retry later when we have server connection.
        if (!gameManager.RavenNest.ServerReady)
        {
            rewardQueue.Enqueue(() => RewardPlayersAsync(tier, playersToBeRewarded, retryCount));
            return;
        }

        var rewards = await gameManager.RavenNest.Game.GetDungeonRewardsAsync(tier, playersToBeRewarded);
        if (rewards == null)
        {
            // it could be that we are offline, or temporary issue saving. Lets enqueue it for later.
            rewardQueue.Enqueue(() => RewardPlayersAsync(tier, playersToBeRewarded, retryCount + 1));
            if (retryCount == 0 && !gameManager.HasMessageFilter("DungeonResult"))
            {
                gameManager.RavenBot.Announce(Localization.MSG_DUNGEON_VICTORY_NO_CONNECTION);
            }
            return;
        }

        AddItems(rewards);
    }

    /// <summary>A cleared gate's rewards from the server (api/tower/gate), queued and tried again as the old dungeon's are.</summary>
    /// <param name="isBreak">A won break (paid as a gate, counted as a won raid).</param>
    public async Task RewardGateAsync(int rank, int step, bool red, int extra, Guid[] playersToBeRewarded, int retryCount = 0, bool isBreak = false)
    {
        if (playersToBeRewarded == null || playersToBeRewarded.Length == 0) return;
        if (retryCount > 0)
        {
            if (retryCount > 1000) return;
            await Task.Delay(retryCount > 30 ? 60_000 : (int)MathF.Min(retryCount * 1000, 10000));
        }
        if (!gameManager.RavenNest.ServerReady)
        {
            rewardQueue.Enqueue(() => RewardGateAsync(rank, step, red, extra, playersToBeRewarded, retryCount, isBreak));
            return;
        }
        EventItemReward[] rewards = null;
        try
        {
            rewards = isBreak
                ? await gameManager.RavenNest.Tower.BreakWonAsync(rank, step, red, playersToBeRewarded)
                : await gameManager.RavenNest.Tower.GateClearedAsync(rank, step, red, extra, playersToBeRewarded);
        }
        catch (Exception exc) { Shinobytes.Debug.LogWarning("Gate rewards: " + exc.Message); }
        if (rewards == null)
        {
            rewardQueue.Enqueue(() => RewardGateAsync(rank, step, red, extra, playersToBeRewarded, retryCount + 1, isBreak));
            if (retryCount == 0 && !gameManager.HasMessageFilter(isBreak ? "RaidResult" : "DungeonResult"))
                gameManager.RavenBot.Announce(isBreak ? Localization.MSG_RAID_VICTORY_NO_CONNECTION : Localization.MSG_DUNGEON_VICTORY_NO_CONNECTION);
            return;
        }
        // the sigils it brought back for the climb (the server counted them with the clear)
        if (TowerManager.Instance) TowerManager.Instance.GateCleared(playersToBeRewarded.Length, red);
        Shinobytes.Debug.Log("Gate cleared: " + rewards.Length + " rewards for " + playersToBeRewarded.Length + " players (rank " + rank + ", step " + step + (red ? ", red" : "") + ", extra " + extra + ")");
        AddItems(rewards, isBreak);
    }

    // the old dungeon's experience for a cleared gate: Slayer, and the skill each player trains
    private void AddGateExperience(PlayerController player)
    {
        if (!player) return;
        var slayer = 70 * 0.125 * Math.Max(1, gameManager.SessionSettings.DungeonExpFactor);
        player.AddExp(Skill.Slayer, slayer);
        var skill = Math.Max(5, slayer * 0.5);
        if (player.dungeonHandler.Ferry.HasReturned && !player.dungeonHandler.Ferry.HasDestination)
        {
            player.AddExp(Skill.Sailing, skill);
            return;
        }
        player.AddExp(skill);
    }

    // a won break is paid here too (RaidManager): it says raid, under the raid's message filter (Admiral_Ner on
    // Discord, 2026-12-08: "when completing a raid, it says you beat a dungeon")
    private async void AddItems(EventItemReward[] rewards, bool isBreak = false)
    {
        var result = gameManager.AddItems(rewards, dungeonIndex: dungeonIndex);

        if (!gameManager.HasMessageFilter(isBreak ? "RaidResult" : "DungeonResult"))
        {
            if (result.Count > 0)
            {
                gameManager.RavenBot.Announce(isBreak ? Localization.MSG_RAID_VICTORY_TREASURE : Localization.MSG_DUNGEON_VICTORY_TREASURE, result.Count.ToString());
            }
            else
            {
                gameManager.RavenBot.Announce(isBreak ? Localization.MSG_RAID_VICTORY_NO_TREASURE : Localization.MSG_DUNGEON_VICTORY_NO_TREASURE);
            }
        }

        if (gameManager.HasMessageFilter("ItemDrop"))
        {
            return;
        }

        for (int i = 0; i < result.Messages.Count; i++)
        {
            if (i > 0)
            {
                await Task.Delay(100);
            }

            string msg = result.Messages[i];
            gameManager.RavenBot.Announce(msg);
        }
    }



    private void ResetDungeon()
    {
        try
        {
            RequiredCode = null;
            GatePortal.CloseGate();

            // Frozen rather than cleared, so the meters can show the result after the run.
            CombatMeter.Dungeon.End();

            if (!this.gameManager.Tavern.IsActivated)
            {
                gameManager.Camera.ReleaseFreeCamera();
            }

            state = DungeonManagerState.None;

            lock (mutex)
            {
                joinedPlayers.Clear();
                joinedPlayerId.Clear();
            }

            alivePlayers.Clear();
            deadPlayers.Clear();

            if (currentDungeon)
            {
                currentDungeon.ResetRooms();
            }

            if (gate != null)
            {
                gate.Close();
                gate = null;
            }

            dungeonEnemyPool.ReturnAll();

            HideDungeonUI();

            if (!currentDungeon)
            {
                notificationTimer = notificationUpdate;
                dungeonStartTimer = timeForDungeonStart;
                gameManager.Camera.DisableDungeonCamera();
                return;
            }

            currentDungeon.DisableContainer();
            currentDungeon.gameObject.SetActive(false);

            notificationTimer = notificationUpdate;
            dungeonStartTimer = timeForDungeonStart;

            gameManager.Camera.DisableDungeonCamera();
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Reset Dungeon Err: " + exc);
        }
        finally
        {
            ScheduleNextDungeon();

            state = DungeonManagerState.None;
            currentDungeon = null;
            Boss = null;
            gameManager.Events.End(this);
        }
    }

    private void UpdateDungeonStartTimer()
    {
        if (!Active || Started) return;
        var timeLeft = TimeSpan.FromSeconds(dungeonStartTimer);
        Notifications.UpdateTimer(timeLeft);

        UpdateTimer(ref dungeonStartTimer, StartDungeon);

        lock (mutex) if (joinedPlayers.Count == 0) return;
        UpdateTimer(ref notificationTimer, SendNotification);
    }

    private void SendNotification()
    {
        if (!Active || Started) return;

        var timeLeft = TimeSpan.FromSeconds(dungeonStartTimer);
        var secondsLeft = timeLeft.Seconds;
        var minutesLeft = timeLeft.Minutes;
        if (minutesLeft > 0)
        {
            gameManager.RavenBot.Announce(Localization.MSG_DUNGEON_STARTS_IN_MINUTES, minutesLeft.ToString("00"), secondsLeft.ToString("00"));
        }
        else
        {
            gameManager.RavenBot.Announce(Localization.MSG_DUNGEON_STARTS_IN_SECONDS, secondsLeft.ToString("00"));
        }
        notificationTimer = notificationUpdate;
    }

    private void UpdateDungeonTimer()
    {
        if (Started) return;
        if (nextDungeonTimer > 0f)
        {
            // the climb came to a part that asks for sigils since this wait began: no longer than a sigil gate's
            if (nextDungeonTimer > SigilGateSeconds && Time.frameCount % 300 == 0)
            {
                var tower = TowerManager.Instance;
                if (tower && tower.NeedsSigils()) nextDungeonTimer = UnityEngine.Random.Range(SigilGateSeconds * 0.5f, SigilGateSeconds);
            }
            nextDungeonTimer -= GameTime.deltaTime;
            if (nextDungeonTimer <= 0f)
            {
                ActivateDungeon();
            }
        }
    }

    private void UpdateTimer(ref float timer, Action action)
    {
        if (timer > 0f)
        {
            timer -= GameTime.deltaTime;
            if (timer <= 0f)
            {
                action();
            }
        }
    }

    private void StartDungeon()
    {
        Shinobytes.Debug.Log("Starting dungeon: " + PlaceName);
        if (gate != null)
        {
            StartGate();
            return;
        }
        SpawnEnemies();

        Notifications.Hide();

        lock (mutex)
        {
            if (joinedPlayers.Count == 0)
            {
                ResetDungeon();
                return;
            }
            startedTime = DateTime.UtcNow;
            state = DungeonManagerState.Started;
            CombatMeter.Dungeon.Begin();
            currentDungeon.Enter();
        }

        gameManager.dungeonStatsJson.Update();
    }

    public void AnnounceDungeon(string code)
    {
        if (gate != null)
        {
            AnnounceGate(code);
            return;
        }

        //var ioc = gameManager.gameObject.GetComponent<IoCContainer>();
        //var evt = ioc.Resolve<EventTriggerSystem>();
        //evt.TriggerEvent("dungeon", TimeSpan.FromSeconds(10));

        Notifications.SetTimeout(dungeonStartTimer);
        Notifications.SetLevel(Boss.Enemy.Stats.CombatLevel);
        Notifications.ShowDungeonActivated(code);

        var bossMesh = Boss.transform.GetChild(0);
        if (bossMesh)
        {
            var n = bossMesh.name.Split('_');
            var type = n[n.Length - 2];
            Boss.name = Utility.AddSpacesToSentence(type);
        }

        var config = Dungeon.ActiveDungeonType;
        if (config.Tier == DungeonTier.Dynamic)
        {
            if (bossMesh)
            {
                currentDungeon.Name = DungeonNameGenerator.Generate(Boss.name);
            }
            else
            {
                currentDungeon.Name = "Legendary Dungeon";
            }

            SpawnEnemies();
        }

        if (string.IsNullOrEmpty(currentDungeon.Name) && bossMesh)
        {
            currentDungeon.Name = DungeonNameGenerator.Generate(Boss.name);
        }

        // 1. announce dungeon event
        if (gameManager.RequireCodeForDungeonOrRaid)
        {
            gameManager.RavenBot.Announce(Localization.MSG_DUNGEON_AVAILABLE_CODE, currentDungeon.Name);
        }
        else
        {
            gameManager.RavenBot.Announce(Localization.MSG_DUNGEON_AVAILABLE, currentDungeon.Name);
        }

        HasBeenAnnounced = true;

        gameManager.dungeonStatsJson.Update();
    }

    // ---- Gates (v0.9.8, docs/tower-worlds-proposal.md section 16) -------------------------------------------------

    /// <summary>Tests in the editor: the next gates open as for a stream on this step (0: the stream's own).</summary>
    public static int TestStep;
    /// <summary>Tests in the editor: the next gates have this goal and are red or not (null: by chance).</summary>
    public static RavenNest.Combat.GateGoal? TestGoal;
    public static bool? TestRed;

    /// <summary>
    ///     Opens a gate for the stream: its rank from the stream's climb and the players likely to go in, its place a
    ///     layout of a floor the stream has reached, loaded and filled. False when none could be opened (no tower,
    ///     or its scene would not load): the old dungeon's place is used then.
    /// </summary>
    private async Task<bool> OpenGate()
    {
        if (gate != null)
        {
            gate.Close();
            gate = null;
        }
        var tower = TowerManager.Instance;
        if (!tower) return false;
        try
        {
            var streamStep = TestStep > 0 ? TestStep : tower.State != null ? tower.State.Floor : 1;
            var definition = RavenNest.Combat.Gates.Open(streamStep, GateRun.GroupLevel(LikelyPlayers()), new System.Random(), TestGoal, TestRed);
            var run = new GateRun(this, definition);
            gate = run;
            if (await run.LoadAsync()) return true;
            Shinobytes.Debug.LogWarning("Gate: " + definition.Layout + " could not be loaded, the old dungeon opens instead.");
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Gate could not be opened: " + exc);
        }
        if (gate != null) gate.Close();
        gate = null;
        return false;
    }

    // the players a gate is made for before anyone joined: everyone who is not a bot (all when that is nobody)
    private List<PlayerController> LikelyPlayers()
    {
        var all = gameManager.Players.GetAllPlayers();
        var list = new List<PlayerController>();
        foreach (var p in all) if (p && !p.IsBot) list.Add(p);
        if (list.Count == 0) list.AddRange(all);
        return list;
    }

    // the joined players go in: the gate fits itself to them and fills its place
    private void StartGate()
    {
        Notifications.Hide();
        lock (mutex)
        {
            if (joinedPlayers.Count == 0)
            {
                // nobody went in: with breaks on, the gate breaks (its guardian and horde out on an island, the
                // raid's event; docs/tower-worlds-proposal.md 17), its monsters taken from its place before it goes
                var kit = RaidManager.BreaksOn && gate != null && gate.Floor ? BreakRun.Kit.From(gate.Floor, gate.Gate) : null;
                var name = gate != null ? gate.Name : "";
                // the break comes out of the gate's portal (GatePortal): the kit keeps it, and closes it if no break comes
                if (kit != null) kit.Portal = GatePortal.TakeGate();
                ResetDungeon();
                if (kit != null && gameManager.Raid && gameManager.Raid.StartBreak(kit) && !gameManager.HasMessageFilter("DungeonResult"))
                    gameManager.RavenBot.Announce(Localization.MSG_BREAK_FROM_GATE, name);
                return;
            }
            startedTime = DateTime.UtcNow;
            state = DungeonManagerState.Started;
            CombatMeter.Dungeon.Begin();
            gate.Begin(joinedPlayers);
            foreach (var player in joinedPlayers) player.dungeonHandler.OnEnter();
            if (GatePortal.Gate) GatePortal.Gate.Entered();
        }
        gameManager.Ferry.AssignBestCaptain();
        gameManager.dungeonStatsJson.Update();
    }

    private void AnnounceGate(string code)
    {

        Notifications.SetTimeout(dungeonStartTimer);
        Notifications.SetLevel(gate.BossLevel);
        Notifications.ShowDungeonActivated(code);

        var g = gate.Gate;
        string goal;
        switch (g.Goal)
        {
            case RavenNest.Combat.GateGoal.Waves: goal = string.Format(Localization.UI_GATE_GOAL_WAVES, gate.Waves); break;
            case RavenNest.Combat.GateGoal.Race: goal = string.Format(Localization.UI_GATE_GOAL_RACE, GateRun.Clock(RavenNest.Combat.Gates.RaceSeconds(RavenNest.Combat.Gates.HasRooms(g.Layout)))); break;
            case RavenNest.Combat.GateGoal.Vault: goal = Localization.UI_GATE_GOAL_VAULT; break;
            case RavenNest.Combat.GateGoal.Escort: goal = Localization.UI_GATE_GOAL_ESCORT; break;
            default: goal = Localization.UI_GATE_GOAL_BOSS; break;
        }
        var message = gameManager.RequireCodeForDungeonOrRaid ? Localization.MSG_GATE_AVAILABLE_CODE : Localization.MSG_GATE_AVAILABLE;
        gameManager.RavenBot.Announce(message, gate.Name, g.Floor.ToString(), goal, gate.BossName, gate.BossLevel.ToString());
        if (g.Red) gameManager.RavenBot.Announce(Localization.MSG_GATE_RED, gate.BossName);

        HasBeenAnnounced = true;
        gameManager.dungeonStatsJson.Update();
    }

    private void SelectRandomDungeon()
    {
        if (dungeons == null || dungeons.Length == 0)
        {
            dungeons = GetComponentsInChildren<DungeonController>(true);
        }

        if (dungeons.Length == 0)
        {
            throw new Exception("Unable to select a dungeon as no dungeon could be found.");
        }

        currentDungeon = dungeons[0];
        var dungeonType = currentDungeon.DungeonTypes.Weighted(x => x.SpawnRate);
        currentDungeon.ActiveDungeonType = dungeonType;
        currentDungeon.gameObject.SetActive(true);
        currentDungeon.EnableContainer();
        SpawnEnemies();
    }

    private void SpawnEnemies()
    {
        if (!this.currentDungeon || this.dungeonEnemyPool.HasLeasedEnemies)
        {
            return;
        }

        dungeonEnemyPool.ReturnAll();

        foreach (var room in currentDungeon.Rooms)
        {
            if (room.gameObject.activeInHierarchy)
            {
                SpawnEnemiesInRoom(room);
            }
        }
    }

    private void SpawnEnemiesInRoom(DungeonRoomController room)
    {
        foreach (var point in room.GetComponentsInChildren<EnemySpawnPoint>())
        {
            var enemy = this.dungeonEnemyPool.Get();
            enemy.SpawnPoint = point;

            if (enemy.IsUnreachable)
            {
                Shinobytes.Debug.LogWarning(enemy.name + " in room: " + room.name + ", in dungeon: " + currentDungeon.Name + ", was unreachable in previous run.");
            }

            enemy.IsUnreachable = false; // reset unreachable flag.
            enemy.gameObject.SetActive(true);
            enemy.Lock();
            enemy.SetPosition(point.transform.position);
            enemy.transform.SetParent(room.EnemyContainer, true);


            // check if this will actually spawn in a room.

        }

        room.ReloadEnemies();
        room.ResetRoom();
    }
}

public enum DungeonJoinResult
{
    CanJoin,
    NoActiveDungeon,
    AlreadyJoined,
    WrongCode,
    Error
}

public class DungeonNameGenerator
{
    private readonly static string[] nameFormats = new string[] {
        "{0} of the {1} {2}",
        "The {1} {2} {0}",
    };

    private readonly static string[] elements = new string[]
    {
        "Twisting",
        "Burning",
        "Northern",
        "Freezing",
        "Nameless",
        "Southern",
        "Voiceless",
        "Screaming",
        "Haunting",
        "Wandering",
        "Chaotic",
        "Perished",
        "Unrelented",
    };

    private readonly static string[] types = new string[]
    {
        "Crypt",
        "Burrows",
        "Catacombs",
        "Caverns",
        "Pits",
        "Labyrinth",
        "Dungeon",
        "Chambers",
        "Vault"
    };
    public static string Generate(string bossName)
    {
        // For nostalgia!
        if (UnityEngine.Random.value < 0.1f)
        {
            return "Lunas Tickle Basement";
        }

        return string.Format(nameFormats.Random(), types.Random(), elements.Random(), bossName);
    }
}

public enum DungeonManagerState
{
    None,
    Active,
    Started,
    //RewardingPlayers
}