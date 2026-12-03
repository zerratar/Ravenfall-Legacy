using Assets.Scripts;
using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class RaidManager : MonoBehaviour, IEvent
{
    [SerializeField] private GameCamera camera;
    [SerializeField] private ChunkManager chunkManager;
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private RaidNotifications notifications;
    [SerializeField] private GameObject raidBossPrefab;

    [SerializeField] private float minTimeBetweenRaids = 600;
    [SerializeField] private float maxTimeBetweenRaids = 3000;
    [SerializeField] private float minHealthToJoin = 0.1f;

    private readonly List<PlayerController> raidingPlayers
        = new List<PlayerController>();

    private readonly object mutex = new object();

    private float nextRaidTimer = 0f;

    private float minTimeoutSeconds = 90f;
    private float maxTimeoutSeconds = 900f;
    private float timeoutTimer = 0f;

    private DateTime raidStartedTime;
    private DateTime raidEndedTime;

    public IReadOnlyList<PlayerController> Raiders { get { lock (mutex) return raidingPlayers; } }
    public RaidBossController Boss { get; private set; }
    public RaidNotifications Notifications => notifications;

    //private float lastRaidEndTime = 0f;

    public int Counter => raidIndex;

    public float SecondsLeft => timeoutTimer;
    public float SecondsUntilNextRaid => nextRaidTimer;
    public bool Started => nextRaidTimer < 0f;

    public bool IsBusy { get; internal set; }
    public bool HasBeenAnnounced { get; private set; }
    public PlayerController Initiator { get; private set; }

    public string EventName => breakRun != null ? breakRun.Name : "Raid " + Boss?.name ?? "Raid";
    public bool IsEventActive => Started || (BossEnemy && !BossEnemy.Stats.IsDead);

    // ---- Breaks (v0.9.8, docs/tower-worlds-proposal.md section 17) ----------------------------------------------

    private BreakRun breakRun;
    private bool breakLoading;

    /// <summary>The break out now, or null (none, or a classic raid boss).</summary>
    public BreakRun Break => breakRun;

    /// <summary>The boss of the raid: a break's guardian or the classic raid boss.</summary>
    public EnemyController BossEnemy => breakRun != null ? breakRun.Guardian : Boss ? Boss.Enemy : null;

    public Transform BossTransform => breakRun != null ? (breakRun.Guardian ? breakRun.Guardian.transform : null) : Boss ? Boss._transform : null;

    public IslandController BossIsland => breakRun != null ? breakRun.Island : Boss ? Boss.Island : null;

    public int BossLevel => BossEnemy ? BossEnemy.Stats.CombatLevel : 0;

    /// <summary>Breaks happen (the streamer's setting; off: raids are the classic ones and gates just close).</summary>
    public static bool BreaksOn => SettingsApplier.GateBreaks;

    /// <summary>How long a break stands before it goes back through its gate.</summary>
    public const float BreakSeconds = 20f * 60f;

    public string RequiredCode;

    private RaidDifficultySystem difficultySystem = new RaidDifficultySystem();

    private int raidIndex = 0;

    private int isProcessingRewardQueue;

    private void Start()
    {
        nextRaidTimer = UnityEngine.Random.Range(minTimeBetweenRaids, maxTimeBetweenRaids);
    }

    public RaidJoinResult CanJoin(PlayerController player)
    {
        if (!Started || !BossEnemy)
        {
            return RaidJoinResult.NoActiveRaid;
        }

        lock (mutex)
        {
            if (raidingPlayers.Contains(player))
            {
                return RaidJoinResult.AlreadyJoined;
            }
        }

        var currentHealth = (float)BossEnemy.Stats.Health.CurrentValue;
        var maxHealth = BossEnemy.Stats.Health.MaxValue;
        if (currentHealth / maxHealth < minHealthToJoin)
        {
            return RaidJoinResult.MinHealthReached;
        }

        return RaidJoinResult.CanJoin;
    }

    public RaidJoinResult CanJoin(PlayerController player, string code)
    {
        var canJoin = CanJoin(player);
        if (canJoin == RaidJoinResult.CanJoin && !EventCode.Matches(this.RequiredCode, code))
        {
            return RaidJoinResult.WrongCode;
        }

        return canJoin;
    }


    internal int GetPlayerCount()
    {
        return raidingPlayers.Count;
    }

    public void Join(PlayerController player)
    {
        if (!Started)
        {
            return;
        }

        if (!player || player == null)
        {
            return;
        }

        lock (mutex)
        {
            var bossHealth = BossEnemy.Stats.Health;
            if (raidingPlayers.Count == 0 || bossHealth.CurrentValue == bossHealth.MaxValue)
            {
                // reset the start time until someone joins or boss health is the same.
                raidStartedTime = DateTime.Now;
            }

            player.InterruptAction();

            if (!raidingPlayers.Contains(player))
            {
                raidingPlayers.Add(player);
            }
        }

        player.EnsureComponents();
        player.raidHandler.OnEnter();
        // a break's guardian takes the numbers for the raiders there are while it is untouched
        if (breakRun != null) breakRun.Rescale(raidingPlayers.Count);

        // whenever a player joins, we take the sum of all combat skills and equipment
        // this needs to be recorded for every raid that occurs
        difficultySystem.Track(raidIndex, player);
        gameManager.raidStatsJson.Update();
    }

    public void Leave(PlayerController player, bool reward = false, bool timeout = false)
    {
        if (!player || player == null)
        {
            return;
        }

        lock (mutex)
        {
            if (raidingPlayers.Remove(player))
            {
                player.EnsureComponents();
                player.raidHandler.OnLeave(reward, timeout);
            }
        }

        // if user chose to leave themselves, update the raidstatsjson
        if (!reward && !timeout)
        {
            gameManager.raidStatsJson.Update();
        }
    }

    private bool StartRaid(bool hasInitiator, PlayerController? initiator = null, Action<string> onActivated = null)
    {
        if (gameManager.Events.TryStart(this, hasInitiator))
        {
            this.HasBeenAnnounced = false;

            RequiredCode = gameManager.RequireCodeForDungeonOrRaid ? EventCode.New() : null;

            // a break comes out when breaks are on: the floor's layout loads a moment for its monsters, and the raid
            // begins when they are out (the classic boss when that fails)
            if (BreaksOn && TowerManager.Instance)
            {
                OpenBreakAsync(null, initiator, onActivated);
                return true;
            }

            var raidBossSpawned = SpawnRaidBoss();
            if (!raidBossSpawned)
            {
                Shinobytes.Debug.LogWarning("Raid boss failed to spawn. Raid will be cancelled.");
                gameManager.Events.End(this);
                return false;
            }

            BeginRaid(initiator, onActivated);
            return true;
        }
        else if (initiator != null)
        {
            gameManager.RavenBot?.Announce(Localization.MSG_RAID_START_ERROR);
        }
        else
        {
            if (gameManager.Events.IsEventCooldownActive)
            {
                Shinobytes.Debug.LogWarning("Raid could not be started. There is an active cooldown. " + gameManager.Events.EventCooldownTimeLeft + " seconds left.");
            }
            else
            {
                Shinobytes.Debug.LogWarning("Raid could not be started.");
            }
        }

        nextRaidTimer = gameManager.Events.RescheduleTime;
        return false;
    }

    /// <summary>
    ///     A gate nobody went into breaks (DungeonManager): its guardian and horde come out on an island at once, the
    ///     kit taken from its place before the place went. False when no raid can start now.
    /// </summary>
    public bool StartBreak(BreakRun.Kit kit)
    {
        if (kit == null || Started || breakLoading || !gameManager.Events.TryStart(this, true))
        {
            kit?.Destroy();
            return false;
        }
        HasBeenAnnounced = false;
        RequiredCode = gameManager.RequireCodeForDungeonOrRaid ? EventCode.New() : null;
        OpenBreakAsync(kit, null, null);
        return true;
    }

    private async void OpenBreakAsync(BreakRun.Kit kit, PlayerController initiator, Action<string> onActivated)
    {
        breakLoading = true;
        try
        {
            if (kit == null)
            {
                var tower = TowerManager.Instance;
                var streamStep = tower.State != null ? tower.State.Floor : 1;
                var level = GateRun.GroupLevel(gameManager.Players.GetAllPlayers().Where(x => x && !x.IsBot).ToList());
                var definition = RavenNest.Combat.Gates.Open(streamStep, level, new System.Random(), RavenNest.Combat.GateGoal.Boss);
                var done = new System.Threading.Tasks.TaskCompletionSource<TowerManager.GatePlace>();
                var place = tower.LoadGatePlace(definition.Layout, p => done.TrySetResult(p));
                await done.Task;
                if (place.Floor && !place.Failed) kit = BreakRun.Kit.From(place.Floor, definition);
                tower.UnloadGatePlace(place);
            }

            if (kit != null && SpawnBreak(kit))
            {
                BeginRaid(initiator, onActivated);
                return;
            }
            kit?.Destroy();

            // no break could come out: the classic raid boss
            Shinobytes.Debug.LogWarning("Break: no monsters could come out, a classic raid instead.");
            if (SpawnRaidBoss())
            {
                BeginRaid(initiator, onActivated);
                return;
            }
            gameManager.Events.End(this);
            nextRaidTimer = gameManager.Events.RescheduleTime;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Break could not be opened: " + exc);
            kit?.Destroy();
            gameManager.Events.End(this);
            nextRaidTimer = gameManager.Events.RescheduleTime;
        }
        finally
        {
            breakLoading = false;
        }
    }

    /// <summary>A place on an island a raid (or a gate's portal, where its break would come out) could be.</summary>
    public Chunk BreakChunk()
    {
        return chunkManager
            ? chunkManager.GetChunks()
                .Where(x => x.Type != TaskType.Alchemy && x.Type != TaskType.Cooking && x.Type != TaskType.Crafting && x.Type != TaskType.Arena)
                .Where(x => x.Island && !x.Island.EventOnly && !x.Island.Locked)
                .OrderBy(x => UnityEngine.Random.value)
                .FirstOrDefault()
            : null;
    }

    // the break's guardian and horde out on an island the raid could be on: out of the gate's portal, or out of a
    // portal opened for it (GatePortal), in front of it
    private bool SpawnBreak(BreakRun.Kit kit)
    {
        var portal = kit.Portal;
        var chunk = portal && portal.Chunk != null && portal.Island && !portal.Island.Locked ? portal.Chunk : BreakChunk();
        if (chunk == null) return false;
        if (!portal || portal.Chunk != chunk)
        {
            if (portal) portal.Close();
            portal = kit.Portal = GatePortal.OpenForBreak(kit.Gate, chunk, GatePortal.SpotFor(chunk, kit.Gate.Rank));
        }
        else portal.Broken();
        var spot = portal ? portal.Front : BossSpot(chunk);
        var expected = Mathf.Max(5, gameManager.Players.GetPlayerCount(true) / 3);
        breakRun = BreakRun.Open(this, kit, chunk.Island, spot, expected);
        if (breakRun == null) return false;
        chunk.Island.Statistics.RaidBossesSpawned++;
        timeoutTimer = BreakSeconds;
        return true;
    }

    // the raid is on: the boss (a break's guardian or the classic one) is out
    private void BeginRaid(PlayerController initiator, Action<string> onActivated)
    {
        {
            Initiator = initiator;

            notifications.OnBeforeRaidStart();
            gameManager.Music.PlayRaidBossMusic();

            if (!notifications.gameObject.activeSelf)
                notifications.gameObject.SetActive(true);

            nextRaidTimer = -1f;
            raidStartedTime = DateTime.Now;
            // (not from a boss fight in the tower; there the raid gets a look and the tower keeps the camera)
            if (WorldTowerCamera.RaidMayLook) camera.EnableRaidCamera();

            notifications.ShowRaidBossAppeared(RequiredCode);

            gameManager.raidStatsJson.Update();

            if (onActivated != null)
            {
                onActivated(RequiredCode);
            }
            else
            {
                Announce();
            }

            AutoJoinPlayers();
        }
    }


    // Everyone with auto join on is charged in one call when the raid starts, and only those the server let join do
    // (paid, or free: patrons get some free a day). The server used to work it out from the join counts in the saves,
    // which was not reliable. Players short of coins are asked too, since a patron's free join needs none; if they
    // could not join they are left out quietly as before.
    private async void AutoJoinPlayers()
    {
        var autoJoinCost = gameManager.SessionSettings.AutoJoinRaidCost;
        var candidates = new List<PlayerController>();
        foreach (var player in gameManager.Players.GetAllPlayers())
        {
            // a regatta racer finishes the race first (the raid would put the boat away and knock them out)
            // nor anyone held where they are (the tower, a dungeon, Ravebridge, a war, a duel): they were charged and
            // pulled out mid-climb
            if (player.IsBot || Regatta.InRace(player) || player.HeldForEvents ||
                CanJoin(player) != RaidJoinResult.CanJoin || Initiator == player
                || player.raidHandler.AutoJoinCounter <= 0)
            {
                continue;
            }

            candidates.Add(player);
        }

        if (candidates.Count == 0)
        {
            return;
        }

        int[] results = null;
        try
        {
            results = await gameManager.RavenNest.Players.AutoJoinRaidResults(candidates.Select(x => x.Id).ToArray());
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("Auto join raid could not be charged, joining " + candidates.Count + " players without it: " + exc.Message);
        }

        var playersToJoin = new List<PlayerController>();
        var playersFailed = new List<PlayerController>();
        var playersAtLimit = new List<PlayerController>();
        for (var i = 0; i < candidates.Count; ++i)
        {
            var player = candidates[i];
            if (!player || CanJoin(player) != RaidJoinResult.CanJoin)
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

            if (player.raidHandler.AutoJoinCounter != int.MaxValue)
            {
                player.raidHandler.AutoJoinCounter--;
            }

            // the cost: the server's coin update (ResourceUpdate) brings the new amount; changing it here too raced that update

            player.raidHandler.AutoJoinCount++;

            playersToJoin.Add(player);
            Join(player);
        }

        if (playersToJoin.Count > 0)
        {
            gameManager.AnnounceAutoRaidJoin(playersToJoin);
        }

        if (playersFailed.Count > 0)
        {
            gameManager.AnnounceAutoRaidJoinFailed(playersFailed);
        }

        gameManager.AnnounceAutoJoinLimitReached(playersAtLimit);
    }

    public bool ForceStartRaid()
    {
        return StartRaid(true, null, null);
    }

    public bool StartRaid(PlayerController initiator = null, Action<string> onActivated = null)
    {
        return StartRaid(initiator != null, initiator, onActivated);
    }

    public void Announce()
    {
        if (breakRun != null)
        {
            var island = breakRun.Island ? breakRun.Island.Identifier : "";
            var message = gameManager.RequireCodeForDungeonOrRaid ? Localization.MSG_BREAK_START_CODE : Localization.MSG_BREAK_START;
            gameManager.RavenBot?.Announce(message, breakRun.Name, BossLevel.ToString(), island);
            this.HasBeenAnnounced = true;
            return;
        }

        // the boss rolls an element each time: say which, so a fighter in the wrong set knows why the fight drags
        var element = CombatRules.Enabled && Boss.Enemy.BossElement != RavenNest.Combat.Element.Physical ? Boss.Enemy.BossElement.ToString().ToLowerInvariant() : null;
        if (gameManager.RequireCodeForDungeonOrRaid)
        {
            if (element != null) gameManager.RavenBot?.Announce(Localization.MSG_RAID_START_CODE_ELEMENT, Boss.Enemy.Stats.CombatLevel.ToString(), element);
            else gameManager.RavenBot?.Announce(Localization.MSG_RAID_START_CODE, Boss.Enemy.Stats.CombatLevel.ToString());
        }
        else if (element != null)
        {
            gameManager.RavenBot?.Announce(Localization.MSG_RAID_START_ELEMENT, Boss.Enemy.Stats.CombatLevel.ToString(), element);
        }
        else
        {
            gameManager.RavenBot?.Announce(Localization.MSG_RAID_START, Boss.Enemy.Stats.CombatLevel.ToString());
        }
        this.HasBeenAnnounced = true;
    }

    public void EndRaid(bool bossKilled, bool timeout)
    {
        try
        {
            if (!bossKilled && timeout)
            {
                if (!gameManager.HasMessageFilter("RaidResult"))
                    gameManager.RavenBot.Announce(Localization.MSG_RAID_TIMEOUT);

                Shinobytes.Debug.Log("Raid boss was not killed in time.");
            }
            else
            {
                Shinobytes.Debug.Log("Raid boss was slain!");
            }

            gameManager.Music.PlayBackgroundMusic();

            camera.DisableFocusCamera();

            notifications.HideRaidInfo();

            RemovePlayers(bossKilled, timeout);

            if (Boss != null && Boss.gameObject != null)
            {
                Destroy(Boss.gameObject);
            }

            if (breakRun != null)
            {
                if (!bossKilled && !gameManager.HasMessageFilter("RaidResult")) gameManager.RavenBot.Announce(Localization.MSG_BREAK_GONE, breakRun.Gate.Part?.Boss?.Name ?? "");
                breakRun.Close();
                breakRun = null;
            }

            gameManager.Ferry.AssignBestCaptain();
            gameManager.raidStatsJson.Update();
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Error when attempting to end raid: " + exc);
        }
        finally
        {
            gameManager.Events.End(this);

            nextRaidTimer = UnityEngine.Random.Range(minTimeBetweenRaids, maxTimeBetweenRaids);
            raidEndedTime = DateTime.Now;

            raidIndex++;
            difficultySystem.Next();

            Boss = null;
            RequiredCode = null;
        }
    }

    private void RemovePlayers(bool bossKilled, bool timeout)
    {
        try
        {
            lock (mutex)
            {
                var playersToLeave = raidingPlayers.ToList();
                if (bossKilled)
                {
                    RewardItemDrops(playersToLeave);
                }

                foreach (var player in playersToLeave)
                {
                    Leave(player, bossKilled, timeout);
                }
            }

            gameManager.raidStatsJson.Update();
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Error when attempting to remove players from raid: " + exc);
        }
    }

    private Queue<Func<Task>> rewardQueue = new Queue<Func<Task>>();

    public async void RewardItemDrops(List<PlayerController> players)
    {
        // only players within at least 20% participation time will have chance for item drop.
        if (players.Count(x => !x.IsBot) == 0)
        {
            return;
        }

        var playersInRaid = players.Where(x => x.raidHandler.GetParticipationPercentage() >= 0.2);

        var playersToBeRewarded = playersInRaid.OrderByDescending(x => x.raidHandler.GetParticipationPercentage()).Select(x => x.Id).ToArray();

        // a break pays as a cleared gate of its rank, and its sigils count for the climb; for quests it is a won raid
        if (breakRun != null)
        {
            var gate = breakRun.Gate;
            await gameManager.Dungeons.RewardGateAsync((int)gate.Rank, gate.BossStep, gate.Red, 0, playersToBeRewarded, isBreak: true);
            return;
        }

        await RewardPlayersAsync(playersToBeRewarded);
    }

    public async Task RewardPlayersAsync(Guid[] playersToBeRewarded, int retryCount = 0)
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

            await Task.Delay((int)MathF.Min(retryCount * 1000, 10000));
        }

        // make sure we retry later when we have server connection.
        if (!gameManager.RavenNest.ServerReady)
        {
            rewardQueue.Enqueue(() => RewardPlayersAsync(playersToBeRewarded, retryCount));
            return;
        }

        var rewards = await gameManager.RavenNest.Game.GetRaidRewardsAsync(playersToBeRewarded);
        if (rewards == null)
        {
            // it could be that we are offline, or temporary issue saving. Lets enqueue it for later.
            rewardQueue.Enqueue(() => RewardPlayersAsync(playersToBeRewarded, retryCount + 1));

            if (retryCount == 0 && !gameManager.HasMessageFilter("RaidResult"))
            {
                gameManager.RavenBot.Announce(Localization.MSG_RAID_VICTORY_NO_CONNECTION);
            }
            return;
        }

        AddItems(rewards);
    }

    private async void AddItems(EventItemReward[] rewards)
    {
        var result = gameManager.AddItems(rewards, raidIndex: raidIndex);

        if (!gameManager.HasMessageFilter("RaidResult"))
        {
            if (result.Count > 0)
            {
                gameManager.RavenBot.Announce(Localization.MSG_RAID_VICTORY_TREASURE, result.Count.ToString());

            }
            else
            {
                gameManager.RavenBot.Announce(Localization.MSG_RAID_VICTORY_NO_TREASURE);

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


    public float GetParticipationPercentage(DateTime enterTime)
    {
        var participationTime = raidEndedTime - enterTime;
        return (float)(participationTime.TotalSeconds / (raidEndedTime - raidStartedTime).TotalSeconds);
    }

    // Update is called once per frame
    private void Update()
    {
        if (Overlay.IsOverlay || PlayerSettings.Instance.DisableRaids.GetValueOrDefault())
        {
            return;
        }

        if (GameCache.IsAwaitingGameRestore)
        {
            rewardQueue.Clear();
            return;
        }

        var playerCount = playerManager.GetPlayerCount(true);

        if (!Started && playerCount == 0 && !Boss)
        {
            // try force ending the event if it's still active
            //gameManager.Events.End(this);
            return;
        }

        if (rewardQueue.Count > 0 && Interlocked.CompareExchange(ref isProcessingRewardQueue, 1, 0) == 0)
        {
            ProcessRewardQueueAsync();
        }

        if (nextRaidTimer > 0f)
        {
            nextRaidTimer -= GameTime.deltaTime;
            if (nextRaidTimer <= 0f)
            {
                StartRaid();
            }
        }

        if (Started && playerCount == 0)
        {
            EndRaid(false, false);
            return;
        }

        var boss = BossEnemy;
        if (!boss && Started)
        {
            EndRaid(true, false);
            return;
        }

        if (breakRun != null && Started) breakRun.Update();

        if (notifications && boss)
        {
            if (boss.Stats.Health.CurrentValue <= 0)
            {
                EndRaid(true, false);
                return;
            }

            timeoutTimer -= GameTime.deltaTime;
            if (timeoutTimer <= 0f && boss.Stats.Health.CurrentValue > 0)
            {
                EndRaid(false, true);
                return;
            }

            var proc = (float)boss.Stats.Health.CurrentValue / boss.Stats.Health.MaxValue;
            if (proc < minHealthToJoin)
            {
                notifications.HideRaidJoinInfo();
            }

            notifications.SetRaidBossLevel(boss.Stats.CombatLevel);
            notifications.SetHealthBarValue(proc, boss.Stats.Health.MaxValue);
            notifications.UpdateRaidTimer(timeoutTimer);
            notifications.SetRaiderCount(Raiders.Count);
        }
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

    /// <summary>How far from a cliff, wall or shore the boss wants to stand: it grows to 3.5 times a player's size.</summary>
    private const float BossRoom = 5f;

    /// <summary>
    ///     Where the raid boss appears by an area: on the walkable ground near its centre, somewhere players can walk to
    ///     from the island's spawn, clear of cliffs and walls (the centre dropped onto the first rock below it stood the
    ///     boss in Ironhill's iron mountain). The old spot, the centre a little up, when the navmesh has nothing there.
    /// </summary>
    internal static Vector3 BossSpot(Chunk chunk)
    {
        var centre = chunk.CenterPointWorld;
        var mask = NavMeshHelper.AreaMaskAt(centre);
        var hasStart = UnityEngine.AI.NavMesh.SamplePosition(chunk.Island ? chunk.Island.SpawnPosition : centre, out var start, 10f, mask);
        var path = new UnityEngine.AI.NavMeshPath();
        var best = centre + Vector3.up * 3.4f;
        var bestRoom = -1f;
        for (var i = 0; i < 16; i++)
        {
            var offset = i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * 14f;
            if (!UnityEngine.AI.NavMesh.SamplePosition(centre + new Vector3(offset.x, 0f, offset.y), out var hit, 6f, mask)) continue;
            if (hasStart && (!UnityEngine.AI.NavMesh.CalculatePath(start.position, hit.position, mask, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)) continue;
            var room = UnityEngine.AI.NavMesh.FindClosestEdge(hit.position, out var edge, mask) ? edge.distance : 0f;
            if (room >= BossRoom) return hit.position;
            if (room > bestRoom)
            {
                best = hit.position;
                bestRoom = room;
            }
        }
        return best;
    }

    private bool SpawnRaidBoss()
    {
        try
        {
            if (!raidBossPrefab)
            {
                Shinobytes.Debug.LogError("NO RAID BOSS PREFAB SET!!!");
                return false;
            }

            var spawnPosition = Vector3.zero;
            if (chunkManager)
            {
                // never on an event island (Ravebridge) or the mangrove island where the stream has not opened it
                var randomChunk = chunkManager
                    .GetChunks()
                    .Where(x => x.Type != TaskType.Alchemy && x.Type != TaskType.Cooking && x.Type != TaskType.Crafting && x.Type != TaskType.Arena)
                    .Where(x => !x.Island || !x.Island.EventOnly && !x.Island.Locked)
                    .OrderBy(x => UnityEngine.Random.value)
                    .FirstOrDefault();

                if (randomChunk != null)
                {
                    spawnPosition = BossSpot(randomChunk);
                    randomChunk.Island.Statistics.RaidBossesSpawned++;
                }
            }

            var difficulty = difficultySystem.GetDifficulty(raidIndex);
            if (difficulty == null)
            {
                return false;
            }

            Boss = Instantiate(raidBossPrefab, spawnPosition, Quaternion.identity).GetComponent<RaidBossController>();
            //Boss.Create(lowestStats, highestStats, rngLowEq, rngHighEq);
            Boss.Create(difficulty.BossSkills, difficulty.BossEquipmentStats);

            Boss.UnlockMovement();

            timeoutTimer = Mathf.Min(maxTimeoutSeconds, Mathf.Max(minTimeoutSeconds, Boss.Enemy.Stats.CombatLevel * 0.8249123f));
            return true;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Failed to spawn raid boss: " + exc);
            return false;
        }
    }

}

public enum RaidJoinResult
{
    CanJoin,
    MinHealthReached,
    AlreadyJoined,
    NoActiveRaid,
    WrongCode
}
