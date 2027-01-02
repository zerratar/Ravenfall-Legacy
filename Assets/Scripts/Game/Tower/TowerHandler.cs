using UnityEngine;

/// <summary>
///     A player in the tower (docs/tower-design.md, section 8): enters a loaded floor, fights its enemies (or heals the
///     others in it when training Healing), or strolls about a tower town (<see cref="TowerTown"/>), and goes back to
///     what they were doing when they leave or fall. Moving between the town and a floor keeps the way back. Works like
///     the dungeon's handler and shares its way back (<see cref="WorldReturn"/>).
/// </summary>
public class TowerHandler : IAwayHandler
{
    private readonly PlayerController player;
    private readonly WorldReturn back = new WorldReturn();
    // what the player trained in the tower town when they last went up from it (a !train there is kept for the next
    // time they come down); until then the town gives what they trained outside the tower
    private TaskType townTask;
    private string townTaskArgument;
    private bool hasTownTask;
    private TowerFloor floor;
    private TowerTown town;
    private float nextStroll;

    /// <summary>How long the players stand and cheer when a guardian falls, before anyone walks off.</summary>
    public const float CheerSeconds = 2.2f;
    private float cheerUntil;
    private EnemyController enemyTarget;
    private PlayerController healTarget;
    private EnemyController boss;

    // The monsters this player found no way to, and until when. This player's alone, and for a while (a monster walks
    // on, a gate opens). The shared EnemyController.IsUnreachable was for everyone and for good: in a guardian's fight
    // it took a helper from everyone as soon as one player had no way to it, and everyone nearest to it then went for
    // the part's other monsters, rooms away (a Discord report on v0.9.7, 2026-12-01; shown with a crowd of 33); and on
    // a part with no rooms nothing ever took the mark off again, so one player standing where no path leads marked
    // every monster of the part within a second or two, and the whole group stood about with nothing to fight until
    // the part was filled again (the second report, 2026-12-01).
    private readonly System.Collections.Generic.Dictionary<EnemyController, float> noWay = new System.Collections.Generic.Dictionary<EnemyController, float>();
    private const float NoWaySeconds = 6f;
    private bool NoWayTo(EnemyController enemy) => noWay.TryGetValue(enemy, out var until) && Time.time < until;

    // ---- Nothing to do on a part (docs/tower-design.md, "Standing about") ---------------------------------------
    // A player on a part who has had no monster to go for this long, though some stand, has no way to any of them
    // (they stand on ground the paths do not reach): back to the arrival, where every way starts.
    private const float StrandedSeconds = 5f;
    private const float RescueEvery = 20f;
    private float targetAt;
    private float nextRescue;
    private float nextIdleLog;

    /// <summary>When this player last had a monster to go for on a part (Time.time); the tests read it.</summary>
    public float TargetAt => targetAt;

    /// <summary>How many times this player was put back at the arrival for having no way to anything (the tests).</summary>
    public int Rescues { get; private set; }

    private readonly CutOffCheck cutOff = new CutOffCheck();

    // no monster to go for this frame
    private void NothingToFight()
    {
        if (!floor || floor.Definition == null) return;
        var idle = Time.time - targetAt;
        if (idle < StrandedSeconds) return;
        var standing = floor.StandingFor(player.Position, null);
        if (standing == 0)
        {
            // none stand: the part's own matter (TowerFloor.Mend brings back a monster whose return never came)
            return;
        }
        if (Time.time < nextRescue) return;
        nextRescue = Time.time + RescueEvery;
        var from = player.Position;
        noWay.Clear();
        if (!RespawnSpot(out var spot)) return;
        player.InterruptAction();
        player.teleportHandler.Teleport(spot, true);
        player.Movement.Unlock();
        Rescues++;
        targetAt = Time.time;
        if (Time.time >= nextIdleLog)
        {
            nextIdleLog = Time.time + 120f;
            Shinobytes.Debug.LogWarning("Tower: " + player.Name + " had no way to any of the " + standing + " monsters standing on "
                + TowerWords.Floor(floor.Definition.Number) + "-" + TowerWords.Part(floor.Definition.Number) + " for " + idle.ToString("0") + " s (stood at "
                + (from - floor.Spawn).ToString("0") + " from the arrival), and was put back at the arrival.");
        }
    }

    public bool InTower { get; private set; }

    public AwayPlace Place => AwayPlace.Tower;
    public bool IsAway => InTower;
    public WorldReturn Return => back;
    public Vector3 SpawnPosition => floor ? floor.Spawn : town ? town.Spawn : player.Position;
    public TowerFloor Floor => floor;
    public TowerTown Town => town;

    /// <summary>
    ///     The floor this player is level synced to (docs/tower-design.md section 12), or 0 off the floors (towns too).
    /// </summary>
    public int SyncFloor => InTower && floor && floor.Definition != null ? floor.Definition.Number : 0;

    /// <summary>
    ///     How much of the real health pool one point of synced health is: damage and healing taken on a floor are
    ///     multiplied by it, so a big health bar loses the same share as the synced pool would. 1 off the floors.
    /// </summary>
    public float SyncHealthScale
    {
        get
        {
            var synced = SyncFloor;
            if (synced <= 0 || player.Stats?.Health == null) return 1f;
            var real = player.Stats.Health.MaxValue;
            var level = RavenNest.Combat.Tower.SyncLevel(synced);
            var pool = Mathf.Min(real, CombatRules.PlayerMaxHealth(level) + RavenNest.Combat.Tower.SyncGearHealth(player.Stats.Health.GearHealth, player.Stats.Health.ArmorHealth, level));
            return pool > 0 ? Mathf.Max(1f, real / (float)pool) : 1f;
        }
    }

    /// <summary>In a tower town (not on a floor).</summary>
    public bool InTown => InTower && town;

    /// <summary>Resting at the town's resting place (!tower rest): rested as in the Onsen, no training meanwhile.</summary>
    public bool Resting { get; private set; }

    /// <summary>Rest as soon as the town is reached (!tower rest from outside it, while the town loads).</summary>
    public bool RestOnArrival;

    private Transform restSpot;
    private bool seated;
    private float seatBy;

    // training in town: the work place for the skill (TowerTown.Work), what it looks like there
    private string workKind;
    private Transform workSpot;
    private Vector3 workOffset;
    private bool working;
    private float workBy;
    private float nextWork;

    /// <summary>The stand at a town work place this player has, or null.</summary>
    public Transform WorkSpot => workSpot;

    /// <summary>
    ///     The island's experience is paid here (PlayerProgression.TrainAway): in a town while not resting, and on a part
    ///     for every skill. A skill the part's fights do not train (a woodcutter fighting along) gets the island's rate as
    ///     it is; combat skills and Healing get what they earn by fighting and healing, and the island's rate when that is
    ///     less, so a boss fight, its countdown, recovering, being knocked out and the walk between monsters never pay
    ///     less than the island (the owner, 2026-11-26: climbing is never worse than the island).
    /// </summary>
    public bool TrainsAway
    {
        get
        {
            if (!InTower) return false;
            if (town) return !Resting;
            return floor && player.ActiveSkill != RavenNest.Models.Skill.None;
        }
    }

    /// <summary>
    ///     The share more experience a combat skill or Healing earns here (TowerManager.ExpBonus): 5% for each floor the
    ///     stream has reached, on every part, the climb's or a cleared one, on everything earned there; nothing in a town.
    /// </summary>
    public double ExpBonus => InTower && floor && floor.Definition != null && TowerManager.Instance ? TowerManager.Instance.ExpBonus : 0;

    public enum RestResult { Resting, AlreadyResting, NotInTown, Full }

    /// <summary>!tower rest in a town: off to a free spot at the resting place, to sit, meditate or sleep there.</summary>
    public RestResult StartResting()
    {
        if (!InTown) return RestResult.NotInTown;
        if (Resting) return RestResult.AlreadyResting;
        var spot = town.TakeRestSpot(player);
        if (!spot) return RestResult.Full;
        StopWorking();
        restSpot = spot;
        Resting = true;
        seated = false;
        seatBy = Time.time + 25f;
        player.InterruptAction();
        player.taskTarget = null;
        player.SetDestination(spot.position);
        return RestResult.Resting;
    }

    /// <summary>Up again: a new task, the floor, or leaving the tower.</summary>
    public void StopResting() => StopResting(true);

    private void StopResting(bool standUp)
    {
        if (!Resting) return;
        Resting = false;
        RestOnArrival = false;
        var spot = restSpot;
        restSpot = null;
        if (town && spot) town.ReleaseRestSpot(spot, player);
        if (!seated || !player) return;
        seated = false;
        player.Animations.ClearOnsenAnimations();
        if (standUp && spot)
        {
            var at = spot.position - spot.forward * 1.2f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            player.teleportHandler.Teleport(at, true);
        }
        player.Movement.Unlock();
    }

    private void UpdateResting()
    {
        if (seated || !restSpot) return;
        var flat = restSpot.position - player.Position;
        flat.y = 0f;
        if (flat.sqrMagnitude > 1.2f * 1.2f && Time.time < seatBy)
        {
            if (!player.Movement.IsMoving) player.SetDestination(restSpot.position);
            return;
        }

        // seated as in the Onsen: locked in place, the spot's pose
        player.Movement.Lock();
        player.transform.SetPositionAndRotation(restSpot.position, restSpot.rotation);
        player.InCombat = false;
        player.ClearTarget();
        var name = restSpot.name;
        if (name.StartsWith("Sleep")) player.Animations.Sleep();
        else if (name.StartsWith("Meditate")) player.Animations.Meditate();
        else player.Animations.Sit();
        seated = true;
    }

    public TowerHandler(PlayerController player)
    {
        this.player = player;
    }

    /// <summary>Not away, not in a raid, duel, arena, war or Ravebridge, and standing.</summary>
    public bool CanEnter => player && !player.isDestroyed && !player.Removed && !InTower && !player.IsAway
        && !player.raidHandler.InRaid && !player.duelHandler.InDuel && !player.arenaHandler.InArena
        && !player.streamRaidHandler.InWar && !player.InRavebridge && !player.Stats.IsDead;

    /// <summary>In a boss attempt: the boss is the only target.</summary>
    public bool InBossFight => boss;

    public bool Enter(TowerFloor target) => EnterPlace(target, null);

    public bool Enter(TowerTown target) => EnterPlace(null, target);

    /// <summary>
    ///     Into a floor or a town. From the other one (the town to a floor, or back) the way back to the world is kept;
    ///     not during a boss attempt.
    /// </summary>
    private bool EnterPlace(TowerFloor targetFloor, TowerTown targetTown)
    {
        TowerPlace place = targetFloor ? (TowerPlace)targetFloor : targetTown;
        if (!place) return false;
        var moving = InTower && !boss && player && !player.isDestroyed && !player.Stats.IsDead;
        if (!moving && !CanEnter) return false;
        if (moving && (place == floor || place == town)) return false;

        if (!moving) back.Leave(player);
        else AwayTaskLog.Set(player, back.Task, back.TaskArgument); // still away: kept fresh for a restart
        heldSince = -1f;
        var fromTown = moving && town;
        if (!moving) hasTownTask = false;
        else if (fromTown && targetFloor)
        {
            townTask = player.GetTask();
            townTaskArgument = player.GetTaskArgument();
            hasTownTask = true;
        }
        var restAfter = RestOnArrival && targetTown;
        RestOnArrival = false;
        StopResting(false);
        StopWorking();
        // off to another place while recovering from a boss fight: up, and no longer out
        EndWatching();
        enemyTarget = null;
        healTarget = null;
        noWay.Clear();
        targetAt = Time.time;
        player.attackTarget = null;
        floor = targetFloor;
        town = targetTown;
        InTower = true;
        nextStroll = Time.time + Random.Range(2f, 6f);

        player.InterruptAction();
        var offset = Random.insideUnitCircle * 3f;
        var spot = place.Spawn + new Vector3(offset.x, 0f, offset.y);
        if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
        player.teleportHandler.Teleport(spot);
        player.Stats.Health.Reset();
        player.Island = null;
        player.taskTarget = null;
        // !tower skill, as !dungeon skill on the way into a dungeon (what was trained before is kept in the way back).
        // It is for the floors: the tower town trains what they trained outside the tower, or what they last picked
        // in the town (Admiral_Ner on Discord, 2026-12-07: the town kept them on the tower skill). A move from one
        // part to another leaves a !train on the floor alone.
        if (player.TowerSkill.HasValue)
        {
            if (targetFloor && (!moving || fromTown)) player.SetTaskBySkillSilently(player.TowerSkill.Value);
            else if (targetTown) TrainTownTask();
        }
        if (restAfter) StartResting();
        return true;
    }

    // the town's training: the last !train in the town, else what they did before they went in
    private void TrainTownTask()
    {
        var task = hasTownTask ? townTask : back.Task;
        var arg = hasTownTask ? townTaskArgument : back.TaskArgument;
        if (task == TaskType.None) return;
        player.SetTask(task, arg, true);
    }

    /// <summary>
    ///     Somebody picked their training here (!train, !farm and so on). It used to last until they left: outside, what they
    ///     trained before they went in came back (Lenszel on Discord, 2026-12-23: Farming was All again every day). Only a
    ///     combat skill picked on a floor by somebody with a !tower skill stays there: it stands in for that skill.
    /// </summary>
    public void TaskPicked(TaskType task, string argument, bool combat)
    {
        if (!InTower || task == TaskType.None) return;
        if (!town && combat && player.TowerSkill.HasValue) return;
        back.Task = task;
        back.TaskArgument = argument;
        AwayTaskLog.Set(player, task, argument);
        if (!hasTownTask) return;
        townTask = task;
        townTaskArgument = argument;
    }

    public void Exit(string why = null)
    {
        if (!InTower || !player || !player.Movement) return;
        // which way out it was: a sailor's way back is the ferry, out at sea (Admiral_Ner on Discord, 2026-12-12: "thrown
        // to the middle of the ocean" after a boss or a floor change)
        if (why != null) Shinobytes.Debug.Log("Tower: " + player.Name + " back to the world (" + why + ")");
        player.Movement.EnableLocalAvoidance();
        Clear();
        // auto rest decides when they rest, not that they rested on the way in: that put them straight back in the onsen
        // past the hold above (Lenszel on Discord, 2026-12-24)
        if (back.WasResting && player.onsenHandler.AutoRestOn) back.WasResting = false;
        back.Back(player, "the tower");
    }

    private float heldSince = -1f;

    /// <summary>Between two towns: the old one goes while the new one loads (TowerManager.JoinTown).</summary>
    public bool Held => InTower && heldSince >= 0f;

    /// <summary>
    ///     Still in the tower but in no place for a moment: the town they are in goes and the next loads. They used to be
    ///     sent back to the world for it and taken in again after, and a sailor sat on the ferry out at sea meanwhile, or
    ///     stayed there when the way back in failed (Admiral_Ner on Discord, 2026-12-12).
    /// </summary>
    public void Hold()
    {
        if (!InTower) return;
        StopResting(false);
        StopWorking();
        EndWatching();
        enemyTarget = null;
        healTarget = null;
        boss = null;
        floor = null;
        town = null;
        heldSince = Time.time;
        if (player) player.attackTarget = null;
    }

    /// <summary>
    ///     Knocked out in the tower: they get back up at the place's arrival (<see cref="RespawnSpot"/>), as on an
    ///     island, instead of being sent out of the tower (most viewers do not watch chat, and would quietly drop out of
    ///     the stream's climb). Out of a boss attempt for good: they sit the rest of it out on the floor's monsters.
    /// </summary>
    public void Died()
    {
        if (boss && floor && floor.Definition != null && player) TowerManager.Instance?.PlayerFell(player, floor.Definition.Number);
        saidOut = false;
        StandFromWatching();
        boss = null;
        enemyTarget = null;
        healTarget = null;
        if (player) player.attackTarget = null;
        StopResting(false);
        StopWorking();
    }

    /// <summary>Where a knocked out player gets back up: by the arrival of the floor or town they are in.</summary>
    public bool RespawnSpot(out Vector3 spot)
    {
        spot = default;
        TowerPlace place = floor ? (TowerPlace)floor : town;
        if (!InTower || !place) return false;
        var offset = Random.insideUnitCircle * 3f;
        spot = place.Spawn + new Vector3(offset.x, 0f, offset.y);
        if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
        return true;
    }

    public void BossFightStarted(EnemyController target)
    {
        boss = target;
        noWay.Clear();
        enemyTarget = null;
        player.attackTarget = null;
    }

    public void BossFightEnded()
    {
        boss = null;
        noWay.Clear();
        enemyTarget = null;
        // the attempt ended while they recovered: whole again, like everyone who goes on (not at the sliver of health
        // the recovery had reached, among the part's monsters)
        if (SatOut && player && !player.Stats.IsDead)
        {
            player.Stats.Health.Reset();
            if (player.HealthBar) player.HealthBar.UpdateHealth();
        }
        EndWatching();
    }

    /// <summary>
    ///     Knocked out in a boss attempt and recovering: up again by the arrival, they recover there
    ///     (<see cref="UpdateWatching"/>) for <see cref="RavenNest.Combat.TowerRecovery.Seconds"/> and
    ///     then walk back into the fight by themselves, at a share of their health. It has to read at a glance as
    ///     "knocked out and recovering", not as players who stand about and do not help (the owner, 2026-11-24).
    /// </summary>
    public bool SatOut { get; private set; }

    // this recovery's time (one fixed length, whatever the floor and however often they fell)
    private float recoverFrom, recoverUntil;

    /// <summary>Seconds until a recovering player goes back into the fight (0 when not recovering).</summary>
    public float RecoverSecondsLeft => SatOut ? Mathf.Max(0f, recoverUntil - Time.time) : 0f;

    private bool saidOut;
    private float nextCheer;
    private float nextWatchStep;
    // how this one waits, picked once when they get up: 0 sits, 1 sits cross-legged, 2 stands, 3 stands and cheers
    private int watchKind;
    private Vector3 watchSpot;
    private bool watchSpotSet;
    private bool watchSettled;
    private float nextWatchWord;

    /// <summary>TowerManager.PlayerFell: this player fell in the fight and sits the rest of it out.</summary>
    public void SitOut()
    {
        StandFromWatching();
        SatOut = true;
        saidOut = false;
        watchSpotSet = false;
        nextWatchStep = 0f;
        recoverFrom = Time.time;
        recoverUntil = Time.time + (float)RavenNest.Combat.TowerRecovery.Seconds;
    }

    /// <summary>TowerManager.Rejoin: recovered, up and back into the fight at a share of their health.</summary>
    public void Recovered(EnemyController guardian)
    {
        EndWatching();
        SetRecoveryHealth(1f);
        BossFightStarted(guardian);
    }

    // the health bar is the recovery's clock: it fills to the share they come back with as the time passes
    private void SetRecoveryHealth(float share)
    {
        var health = player.Stats.Health;
        var want = Mathf.Max(1, Mathf.RoundToInt(health.MaxValue * (float)RavenNest.Combat.TowerRecovery.ReturnHealth * Mathf.Clamp01(share)));
        if (want == health.CurrentValue) return;
        health.Add(want - health.CurrentValue);
        if (player.HealthBar) player.HealthBar.UpdateHealth();
    }

    // up from the ground (or just free to walk again): the attempt ended, or they have to move
    private void StandFromWatching()
    {
        if (!watchSettled) return;
        watchSettled = false;
        if (!player || player.isDestroyed) return;
        player.Animations.ClearOnsenAnimations();
        player.Movement.Unlock();
    }

    // no longer out: the attempt ended, or they left the part (the town, another part, the world)
    private void EndWatching()
    {
        StandFromWatching();
        SatOut = false;
    }

    /// <summary>
    ///     Out of the fight and back up: off to a place of one's own beside the arrival (to both sides of the way
    ///     in, so the doorway and the walk to the guardian stay clear), turned to the fight, and down on the ground
    ///     there. Most sit, some sit cross-legged, some stand, a few cheer the others on now and then; each the same
    ///     way for the whole attempt. Never within the guardian's slam: when it comes near, up and further back.
    /// </summary>
    private void UpdateWatching()
    {
        var tower = TowerManager.Instance;
        var guardian = tower ? tower.FightBoss : null;
        if (!saidOut)
        {
            saidOut = true;
            CombatPaths.Word(player, Localization.UI_TOWER_RECOVERING, new Color(0.8f, 0.85f, 0.95f));
            player.InterruptAction();
            player.attackTarget = null;
            var pick = (player.Id.GetHashCode() & 0x7fffffff) % 10;
            watchKind = pick < 5 ? 0 : pick < 7 ? 1 : pick < 9 ? 2 : 3;
            nextCheer = Time.time + Random.Range(3f, 7f);
        }
        if (!guardian || guardian.Stats.IsDead) return;
        // recovered: back into the fight
        if (Time.time >= recoverUntil)
        {
            tower.Rejoin(player);
            return;
        }
        SetRecoveryHealth(Mathf.InverseLerp(recoverFrom, recoverUntil, Time.time));
        var bossAt = guardian.transform.position;
        var safe = TowerManager.WatchDistance(guardian);
        var fromBoss = watchSpot - bossAt;
        fromBoss.y = 0f;
        if (!watchSpotSet || fromBoss.magnitude < safe)
        {
            if (watchSpotSet && Time.time < nextWatchStep) return;
            nextWatchStep = Time.time + 1.5f;
            watchSpot = WatchSpot(bossAt, safe);
            watchSpotSet = true;
            StandFromWatching();
        }

        var to = watchSpot - player.Position;
        to.y = 0f;
        if (to.sqrMagnitude > 1.2f * 1.2f)
        {
            StandFromWatching();
            if (!player.Movement.IsMoving || Time.time >= nextStroll)
            {
                nextStroll = Time.time + 2f;
                if (!player.SetDestination(watchSpot)) player.Movement.DisableLocalAvoidance();
            }
            return;
        }

        var look = bossAt - player.Position;
        look.y = 0f;
        if (!watchSettled)
        {
            // there: turned to the fight, and down
            watchSettled = true;
            player.Movement.Lock();
            player.InCombat = false;
            if (look.sqrMagnitude > 0.01f) player.transform.rotation = Quaternion.LookRotation(look.normalized);
            if (watchKind == 0) player.Animations.Sit();
            else if (watchKind == 1) player.Animations.Meditate();
            nextWatchWord = Time.time + Random.Range(6f, 10f);
            return;
        }
        // said again now and then: someone who looks in mid fight sees why these players do not help
        if (Time.time >= nextWatchWord)
        {
            nextWatchWord = Time.time + Random.Range(8f, 12f);
            CombatPaths.Word(player, string.Format(Localization.UI_TOWER_RECOVERING_LEFT, Mathf.CeilToInt(RecoverSecondsLeft)), new Color(0.8f, 0.85f, 0.95f));
        }
        if (watchKind < 2) return;
        // standing: an eye on the guardian, and a few cheer the others on
        if (look.sqrMagnitude > 0.01f)
            player.transform.rotation = Quaternion.Slerp(player.transform.rotation, Quaternion.LookRotation(look.normalized), Mathf.Clamp01(Time.deltaTime * 4f));
        if (watchKind == 3 && Time.time >= nextCheer)
        {
            nextCheer = Time.time + Random.Range(5f, 9f);
            player.Cheer();
        }
    }

    // This player's own place to recover: beside the arrival, 2.5 to 7.5 m to one side of the line from the arrival
    // to the guardian and up to 4 m along it, by their id (the same place all attempt); clear of the guardian's slam.
    private Vector3 WatchSpot(Vector3 bossAt, float safe)
    {
        var home = floor.Spawn;
        var ahead = bossAt - home;
        ahead.y = 0f;
        ahead = ahead.sqrMagnitude > 1f ? ahead.normalized : floor.transform.forward;
        var side = Vector3.Cross(Vector3.up, ahead);
        var h = player.Id.GetHashCode() & 0x7fffffff;
        var lateral = (2.5f + ((h >> 4) & 15) / 15f * 5f) * (((h >> 3) & 1) == 0 ? -1f : 1f);
        var along = -0.5f + ((h >> 9) & 15) / 15f * 4.5f;
        var spot = home + side * lateral + ahead * along;
        var away = spot - bossAt;
        away.y = 0f;
        if (away.magnitude < safe + 2f) spot = bossAt + (away.sqrMagnitude > 0.01f ? away.normalized : -ahead) * (safe + 2f);
        if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
        return spot;
    }

    /// <summary>The floor was filled for the next floor (the boss fell): new monsters to fight.</summary>
    public void FloorChanged(TowerFloor target)
    {
        EndWatching();
        floor = target;
        enemyTarget = null;
        noWay.Clear();
        targetAt = Time.time;
        player.attackTarget = null;
        player.Stats.Health.Reset();
        // a floor of rooms starts again at its first room, behind shut gates: back to its arrival
        if (target && target.Route && target.Route.Valid && player && !player.Stats.IsDead)
        {
            player.InterruptAction();
            var offset = Random.insideUnitCircle * 3f;
            var spot = target.Spawn + new Vector3(offset.x, 0f, offset.y);
            if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
            player.teleportHandler.Teleport(spot);
        }
    }

    private void Clear()
    {
        StopResting(false);
        StopWorking();
        enemyTarget = null;
        healTarget = null;
        boss = null;
        EndWatching();
        floor = null;
        town = null;
        // back on the island: a moment before auto rest takes them (they often come out to make quest items, and making
        // items holds it again). Five minutes was so long that they thought auto rest was broken (Discord, 2026-12-25)
        if (InTower && player.onsenHandler) player.onsenHandler.HoldAutoRest(120f);
        InTower = false;
        player.attackTarget = null;
        player.taskTarget = null;
    }

    /// <summary>
    ///     The guardian fell: they cheer where they stand for <see cref="CheerSeconds"/> before anyone walks off (they
    ///     cheered and walked straight off still in the cheer, floating, playtest 2026-11-26).
    /// </summary>
    public void Celebrate()
    {
        if (!player || player.isDestroyed || player.Stats.IsDead) return;
        enemyTarget = null;
        healTarget = null;
        player.attackTarget = null;
        player.Movement.Lock();
        player.Cheer();
        cheerUntil = Time.time + CheerSeconds;
    }

    /// <summary>
    ///     When they last stood in a guardian's fight as it fell (Time.time), not knocked out and not recovering by the
    ///     arrival: the winners, whom the group camera keeps in the picture until the move to the town.
    /// </summary>
    public float WonAt { get; private set; } = -1000f;

    public void MarkWon() => WonAt = Time.time;

    public void Update()
    {
        if (!InTower) return;
        // the ferry has no say in the tower: one that took the player (a !sail of their name, a task at sea) pinned them
        // to the middle of the world, the open sea, while they fought on (Admiral_Ner on Discord, 2026-12-12)
        var ferry = player.ferryHandler;
        if (ferry && (ferry.OnFerry || ferry.Active))
        {
            Shinobytes.Debug.LogWarning("Tower: " + player.Name + " was on the ferry in the tower (" + ferry.State + "), put back.");
            ferry.RemoveFromFerry();
            if (ferry.Active) ferry.Cancel();
            if (RespawnSpot(out var spot)) player.teleportHandler.Teleport(spot, true);
            return;
        }
        if (heldSince >= 0f)
        {
            // the next town never took them: out after all, rather than nowhere
            if (Time.time - heldSince > 60f) Exit("held between towns for a minute");
            return;
        }
        // knocked out: the body lies where it fell until it is back up (PlayerController.Respawn). Without this a
        // body was still given orders: on a part of rooms the walk to its place in the guardian's room, elsewhere
        // the way to the next monster, and it slid there lying down (the owner, 2026-11-24)
        if (player.Stats.IsDead) return;
        // cheering a fallen guardian: they stand for it
        if (Time.time < cheerUntil) return;
        if (town)
        {
            UpdateTown();
            return;
        }
        if (!floor)
        {
            // the floor (or town) went away under the player (unloaded): back to the world
            Exit("its place went away");
            return;
        }

        // up on a doorway or a ledge no way leads off: set down beside it, whatever they were fighting from there
        if (cutOff.IsCutOff(player, floor.Spawn, enemyTarget ? enemyTarget.Position : (Vector3?)null, out var ground))
        {
            Shinobytes.Debug.LogWarning("Tower: " + player.Name + " stood cut off at " + (player.Position - floor.Spawn).ToString("0.0")
                + " from the arrival" + (floor.Definition != null ? " of " + TowerWords.Floor(floor.Definition.Number) + "-" + TowerWords.Part(floor.Definition.Number) : "")
                + ", set down at " + (ground - floor.Spawn).ToString("0.0") + ".");
            noWay.Clear();
            enemyTarget = null;
            player.InterruptAction();
            player.teleportHandler.Teleport(ground, true);
            player.Movement.Unlock();
            Rescues++;
            return;
        }

        // out of the boss attempt: watching it from the arrival
        if (SatOut)
        {
            UpdateWatching();
            return;
        }

        // a floor of rooms (TowerRoute): when the boss is called, everyone walks to the boss's room and waits for it there
        var route = floor.Route;
        if (route && route.Valid && route.Rallying && !boss)
        {
            UpdateRally(route);
            return;
        }

        // the sun is on its way down: into the shade first
        if (player.UpdateShelter()) return;

        if (player.TrainingHealing)
        {
            UpdateHealing();
            return;
        }

        // in an attempt the boss's helpers come first, then the boss, and nothing else: never the part's other
        // monsters. A helper this player has no way to is left to the others, and this player goes for the boss
        var fighting = boss && !boss.Stats.IsDead;
        if (fighting)
        {
            var add = floor.NearestAdd(player.Position, NoWayTo);
            if (!enemyTarget || enemyTarget.Stats.IsDead || (enemyTarget != boss && (!IsAdd(enemyTarget) || NoWayTo(enemyTarget))) || (enemyTarget == boss && add))
                enemyTarget = add ? add : boss;
        }
        else
        {
            if (enemyTarget && (enemyTarget.Stats.IsDead || NoWayTo(enemyTarget))) enemyTarget = null;
            if (!enemyTarget) enemyTarget = floor.NearestEnemy(player.Position, NoWayTo);
        }
        if (!enemyTarget)
        {
            if (!fighting) NothingToFight();
            return;
        }
        // the last time before this frame: a target with no way to it gives the time back (below)
        var wayAt = targetAt;
        targetAt = Time.time;

        // a big boss is reached at its edge: its hit range grows with its size
        var range = player.GetAttackRange();
        var scale = enemyTarget.transform.lossyScale.x;
        range = Mathf.Max(range, enemyTarget.GetHitRange() * scale, enemyTarget == boss ? range + scale : range);
        // around whatever they fight everyone takes their own place on a ring at its edge, instead of all on one spot,
        // and fights from there (or from wherever they stand once that place is reached). A group that arrives
        // together picks the same nearest monster again and again: without the ring (it was the boss's only) six
        // players stood on one spot the whole part through, and on stream looked like one
        var target = enemyTarget.transform.position;
        var destination = target;
        var distance = Vector3.Distance(player.Position, target);
        var inReach = distance <= range;
        var ringed = RingPlace(enemyTarget, target, range, out var place);
        if (ringed)
        {
            destination = place;
            inReach = inReach && (Vector3.Distance(player.Position, destination) < 1.5f || distance < range * 0.5f);
        }

        if (inReach)
        {
            if (!player.IsReadyForAction)
            {
                player.Movement.Lock();
                return;
            }
            player.Attack(enemyTarget);
            return;
        }

        // no way to one's own place (a wall, a ledge): straight at it as before, and only then is it out of reach
        // Charge or Lunge: a dash to it when it is out of reach
        if (player.Combat.CloseGap(target, range, ringed ? destination : (Vector3?)null)) return;
        if (!player.SetDestination(destination) && (!ringed || !player.SetDestination(target)))
        {
            player.Movement.DisableLocalAvoidance();
            if (enemyTarget == boss) return;
            // this player's own matter, and for a while: never the shared mark (see noWay)
            noWay[enemyTarget] = Time.time + NoWaySeconds;
            enemyTarget = null;
            // the time without a way counts on: a player with no way to anything is put back at the arrival
            targetAt = wayAt;
        }
    }

    /// <summary>The boss is called on a floor of rooms: off to a place of one's own in the boss's room, and wait there.</summary>
    private void UpdateRally(TowerRoute route)
    {
        if (enemyTarget || player.attackTarget)
        {
            enemyTarget = null;
            healTarget = null;
            player.InterruptAction();
            player.attackTarget = null;
        }
        var spot = route.RallyPoint(player);
        var flat = spot - player.Position;
        flat.y = 0f;
        if (flat.sqrMagnitude < 1.5f * 1.5f)
        {
            if (player.Movement.IsMoving) player.Movement.Lock();
            return;
        }
        if (!player.Movement.IsMoving || Time.time >= nextStroll)
        {
            nextStroll = Time.time + 2f;
            if (!player.SetDestination(spot)) player.Movement.DisableLocalAvoidance();
        }
    }

    // this player's place on the ring round what they fight: found again only when the target changes or moves on
    private EnemyController ringTarget;
    private Vector3 ringFrom, ringPlace;
    private float ringRange;
    private bool ringFound;

    private bool RingPlace(EnemyController enemy, Vector3 at, float range, out Vector3 place)
    {
        if (enemy != ringTarget || (at - ringFrom).sqrMagnitude > 1f || Mathf.Abs(range - ringRange) > 0.25f)
        {
            ringTarget = enemy;
            ringFrom = at;
            ringRange = range;
            var angle = (player.Id.GetHashCode() & 1023) / 1024f * Mathf.PI * 2f;
            var wanted = at + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (range * 0.8f);
            // walked out from the target along the navmesh: a wall or a shut gate on the way ends the place there, on
            // the target's own side (a place sampled behind a wall sent players round through the next room)
            ringFound = UnityEngine.AI.NavMesh.SamplePosition(at, out var from, 2f, UnityEngine.AI.NavMesh.AllAreas);
            ringPlace = !ringFound ? at
                : UnityEngine.AI.NavMesh.Raycast(from.position, wanted, out var hit, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : wanted;
        }
        place = ringPlace;
        return ringFound;
    }

    private bool IsAdd(EnemyController enemy)
    {
        foreach (var a in floor.Adds) if (a == enemy) return true;
        return false;
    }

    /// <summary>
    ///     In a town: off to the work place of the skill being trained and at it there (the experience is the island's,
    ///     see <see cref="TrainsAway"/>), or, with no place for it, wander to a spot now and then and linger there.
    /// </summary>
    private void UpdateTown()
    {
        if (Resting) { UpdateResting(); return; }
        var kind = TowerTown.WorkKind(player.ActiveSkill);
        if (!town.HasWork(kind)) kind = null;
        if (kind != workKind)
        {
            StopWorking();
            workKind = kind;
            if (kind != null)
            {
                workSpot = town.TakeWorkSpot(player, kind, out var shared);
                // a stand others have: a little to one side of them
                workOffset = shared && workSpot && kind != "Sailing" ? workSpot.right * Random.Range(-1.1f, 1.1f) - workSpot.forward * Random.Range(0f, 0.8f) : Vector3.zero;
                workBy = Time.time + 30f;
                player.InterruptAction();
                player.taskTarget = null;
                if (workSpot) player.SetDestination(workSpot.position + workOffset);
            }
        }
        if (workSpot)
        {
            UpdateWorking();
            return;
        }

        if (Time.time < nextStroll) return;
        nextStroll = Time.time + Random.Range(12f, 30f);
        var spot = town.RandomStroll();
        var offset = Random.insideUnitCircle * 1.5f;
        spot += new Vector3(offset.x, 0f, offset.y);
        if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) spot = hit.position;
        player.SetDestination(spot);
    }

    private void UpdateWorking()
    {
        var stand = workSpot.position + workOffset;
        if (!working)
        {
            var flat = stand - player.Position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.6f * 0.6f && Time.time < workBy)
            {
                if (!player.Movement.IsMoving) player.SetDestination(stand);
                return;
            }
            // stuck on the way (a crowd, a corner): there at once
            if (flat.sqrMagnitude > 3f * 3f) player.teleportHandler.Teleport(stand, true);
            player.Movement.Lock();
            player.InCombat = false;
            player.ClearTarget();
            player.transform.rotation = Quaternion.Euler(0f, workSpot.eulerAngles.y, 0f);
            // a seat (a bench by the boat): on it, as resting does
            if (Seated) player.transform.SetPositionAndRotation(workSpot.position, Quaternion.Euler(0f, workSpot.eulerAngles.y, 0f));
            working = true;
            StartWork();
            nextWork = Time.time + Random.Range(0.6f, 1.6f);
            return;
        }
        if (Time.time < nextWork) return;
        player.transform.rotation = Quaternion.Euler(0f, workSpot.eulerAngles.y, 0f);
        nextWork = Time.time + DoWork();
    }

    private Vector3 WorkTarget => workSpot.position + workSpot.forward * 1.5f + Vector3.up;

    // the work done sitting (its stands are seats, placed at the sitting height)
    private bool Seated => workKind == "Sailing";

    private void StartWork()
    {
        var animations = player.Animations;
        var equipment = player.Equipment;
        switch (workKind)
        {
            case "Woodcutting": equipment.ShowHatchet(); animations.StartWoodcutting(); break;
            case "Mining": equipment.ShowPickAxe(); animations.StartMining(); break;
            case "Fishing": equipment.ShowFishingRod(); animations.StartFishing(); break;
            case "Farming": equipment.ShowRake(); animations.StartFarming(); break;
            case "Cooking": equipment.HideEquipments(); animations.StartCooking(); break;
            case "Crafting": equipment.ShowHammer(); animations.StartCrafting(); break;
            case "Alchemy": equipment.HideEquipments(); animations.StartBrewing(); break;
            case "Gathering": equipment.HideEquipments(); animations.StartGathering(true); break;
            case "Taming": equipment.HideEquipments(); animations.StartGathering(false); break;
            case "Sailing": equipment.HideEquipments(); animations.Sit(); break;
            case "Melee":
            case "Ranged":
            case "Magic":
            case "Healing":
                var type = WorkAttackType;
                equipment.ShowWeapon(type);
                animations.StartCombat(WorkWeaponAnimation(type), equipment.HasShield);
                break;
        }
    }

    /// <summary>One stroke of the work (a chop, a cast); the seconds until the next.</summary>
    private float DoWork()
    {
        var animations = player.Animations;
        var at = WorkTarget;
        switch (workKind)
        {
            case "Woodcutting":
                animations.Chop(0);
                GameSounds.Play(SoundKind.WoodChop, at, 0.5f, 1f, player);
                return 2f;
            case "Mining":
                animations.Mine();
                GameSounds.Play(SoundKind.RockImpact, at, 0.5f, 0.35f, player);
                return 2f;
            case "Fishing":
                animations.Fish();
                if (Random.value < 0.4f) GameSounds.Play(SoundKind.WaterSplash, at, 0.4f, 0.7f, player);
                return 3f;
            case "Farming":
                GameSounds.Play(SoundKind.Soil, at, 0.4f, 0.3f, player);
                return 3f;
            case "Cooking":
                GameSounds.Play(SoundKind.Sizzle, at, 0.35f, 0.2f, player);
                return 3f;
            case "Crafting":
                animations.Craft();
                GameSounds.Play(Random.value < 0.6f ? SoundKind.Hammer : SoundKind.Saw, at, 0.45f, 0.3f, player);
                return 3f;
            case "Alchemy":
                animations.Brew();
                GameSounds.Play(SoundKind.Bubbles, at, 0.35f, 0.2f, player);
                return 3f;
            case "Gathering":
                animations.Gather(true);
                GameSounds.Play(SoundKind.Foliage, at, 0.35f, 0.4f, player);
                return 3f;
            case "Taming":
                return 6f;
            case "Sailing":
                return 10f;
            default:
                var type = WorkAttackType;
                var weapon = WorkWeaponAnimation(type, out var count);
                animations.Attack(weapon, Random.Range(0, Mathf.Max(1, count)), player.Equipment.HasShield);
                return type == AttackType.Healing ? 2.2f : Random.Range(1.5f, 2f);
        }
    }

    private AttackType WorkAttackType => workKind == "Ranged" ? AttackType.Ranged : workKind == "Magic" ? AttackType.Magic : workKind == "Healing" ? AttackType.Healing : AttackType.Melee;

    // the animator's weapon numbers, as PlayerCombat's (a dual wielder swings with both: Weapon 9)
    private int WorkWeaponAnimation(AttackType type) => WorkWeaponAnimation(type, out _);

    private int WorkWeaponAnimation(AttackType type, out int attacks)
    {
        attacks = 0;
        switch (type)
        {
            case AttackType.Healing: return 6;
            case AttackType.Magic: return 4;
            case AttackType.Ranged: return 3;
            default: return PlayerAnimationController.MeleeWeaponAnimation(player, out attacks);
        }
    }

    /// <summary>Done at the work place (another skill, resting, leaving the town): up and free again.</summary>
    private void StopWorking()
    {
        var spot = workSpot;
        var kind = workKind;
        workSpot = null;
        workKind = null;
        if (town && spot) town.ReleaseWorkSpot(spot, player);
        if (!working || !player) return;
        working = false;
        player.Animations.ResetAnimationStates();
        if (kind == "Sailing") player.Animations.ClearOnsenAnimations();
        player.Equipment.HideEquipments();
        player.Movement.Unlock();
    }

    private void UpdateHealing()
    {
        // healing itself with nobody else in need: who else needs it is looked at when the next heal is due, not every frame
        if (!healTarget || healTarget.Stats.IsDead || !healTarget.towerHandler.InTower
            || (healTarget.Stats.HealthPercent > 0.9f && (healTarget != player || player.IsReadyForAction)))
        {
            healTarget = null;
            var lowest = 0.9f;
            foreach (var p in player.GameManager.Players.GetAllPlayers())
            {
                if (!p || p.Stats.IsDead || !p.towerHandler.InTower || p.towerHandler.Floor != floor) continue;
                if (p.Stats.HealthPercent < lowest)
                {
                    lowest = p.Stats.HealthPercent;
                    healTarget = p;
                }
            }
            if (!healTarget) healTarget = player;
        }

        if (Vector3.Distance(player.Position, healTarget.Position) <= player.GetAttackRange())
        {
            if (!player.IsReadyForAction)
            {
                player.Movement.Lock();
                return;
            }
            player.Heal(healTarget);
            return;
        }

        if (!player.SetDestination(healTarget.Position)) player.Movement.DisableLocalAvoidance();
    }
}
