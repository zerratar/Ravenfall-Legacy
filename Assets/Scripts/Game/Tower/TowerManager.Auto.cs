using RavenNest.Combat;
using UnityEngine;

/// <summary>
///     The tower going on by itself (docs/tower-rush-and-auto-design.md part B, docs/tower-design.md section 25; from
///     Admiral_Ner on Discord, 2026-12-09): with the setting on (Settings, World: "Tower goes on by itself", on by
///     default) the climb's boss is called on its own two minutes after its objectives are done when enough players
///     are on the part, and after a clear everyone in the town climbs on after a short break. Anyone in the tower can
///     ask for five more minutes once per timer (!tower wait); the streamer or a moderator holds it until they call
///     the boss or the climb by hand (or !tower wait off). Votes pause the timers, a boss rush turns them off, and
///     nothing goes on while nobody has typed a command for a quarter of an hour (an idle crowd overnight keeps
///     training). With the setting off it is the tower as before: every call by hand or by vote.
/// </summary>
public sealed partial class TowerManager
{
    /// <summary>Seconds from the objectives being done to the boss's own call, and from its being ready again.</summary>
    public const float AutoBossSeconds = 120f, AutoBossAgainSeconds = 60f;

    /// <summary>After a lost attempt the boss is called on its own this long after the regroup.</summary>
    public const float AutoRetrySeconds = 30f;

    /// <summary>The players on the part the boss is called with at least (a floor boss: more).</summary>
    public const int AutoBossPlayers = 3, AutoFloorBossPlayers = 5;

    /// <summary>Losses in a row on a part after which the own call waits for more players or a call by hand.</summary>
    public const int AutoPauseLosses = 2;

    /// <summary>The town's break after a clear (after a floor boss: longer), counted after the arrival's fly-over.</summary>
    public const float AutoTownSeconds = 180f, AutoTownFloorBossSeconds = 300f;

    /// <summary>What !tower wait adds, and how often a complete tower says the boss rush is there.</summary>
    public const float AutoWaitSeconds = 300f, RushHintSeconds = 1800f;

    public enum AutoWait { None, Counting, NeedsPlayers, Paused, Held }

    // the climb's boss: when it is called on its own (-1: not counting), the part it counts for, and its losses in a row
    private float autoBossAt = -1f;
    private int autoBossStep;
    private int autoLossStep, autoLosses;
    private bool autoAfterLoss;
    // two losses in a row: no own call until the part has more players (autoPausedWith then) or a call by hand
    private bool autoPaused;
    private int autoPausedWith;
    // the town's break: when everyone climbs on (-1: no break)
    private float autoClimbAt = -1f;
    // a viewer's !tower wait was used on the timer that runs; the streamer or a moderator holds the tower
    private bool autoWaitUsed;
    private bool autoHeld;
    // the boss's own call is made (CallBoss is not a call by hand then)
    private bool autoCalling;
    private float nextRushHint;
    // looked at twice a second; the time since the last look, for timers that stand still
    private float nextAutoLook, lastAutoLook;
    private const float AutoLookSeconds = 0.5f;

    private static bool AutoOn => SettingsApplier.TowerAutoProgress;

    /// <summary>The streamer or a moderator holds the tower (!tower wait): nothing is called or climbed on its own.</summary>
    public bool AutoHeld => AutoOn && autoHeld;

    // nobody in the tower typed a command lately (ActivePlayers) and nobody inside has !auto tower on: the timers stand
    // still, and the HUD says why. A stream climbing on !auto tower alone types nothing, and its town break stood at
    // 2:17 for good (Admiral_Ner on Discord, 2026-12-16): those players asked the tower to take them along
    private bool autoNobodyHere;

    private bool AnyAutoJoinerInside()
    {
        if (autoJoiners.Count == 0) return false;
        foreach (var p in AllPlayers())
            if (p && autoJoiners.Contains(p.Id)) return true;
        return false;
    }

    /// <summary>The town break's countdown waits for someone in the tower to type a command.</summary>
    public bool AutoWaitsForChat => AutoOn && autoClimbAt >= 0f && autoNobodyHere;

    /// <summary>Seconds until everyone in the town climbs on by themselves, -1 when no break counts.</summary>
    public float AutoClimbSecondsLeft => AutoOn && autoClimbAt >= 0f ? Mathf.Max(0f, autoClimbAt - Time.time) : -1f;

    /// <summary>
    ///     Where the climb's boss's own call stands, for the panel: counting (<paramref name="seconds"/> left), waiting
    ///     for players on the part (<paramref name="needed"/> in all), paused after two losses, held, or none.
    /// </summary>
    public AutoWait AutoBoss(out float seconds, out int needed)
    {
        seconds = 0f;
        needed = 0;
        if (!AutoOn || State == null || !State.BossOpen || AllCleared || rush != null) return AutoWait.None;
        var def = Tower.Get(StreamFloor);
        if (def == null) return AutoWait.None;
        needed = def.IsFloorBoss ? AutoFloorBossPlayers : AutoBossPlayers;
        if (autoHeld) return AutoWait.Held;
        if (autoPaused) return AutoWait.Paused;
        if (autoBossAt >= 0f)
        {
            seconds = Mathf.Max(0f, autoBossAt - Time.time);
            return AutoWait.Counting;
        }
        var push = AreaAt(StreamFloor);
        return push == null || CountOn(push) < needed ? AutoWait.NeedsPlayers : AutoWait.None;
    }

    // ---- The hooks ---------------------------------------------------------------------------------------------

    /// <summary>The climb's objectives are done (SetState): the line that says when its boss is called; false with the setting off.</summary>
    private bool AutoBossOpened(Area push)
    {
        if (!AutoOn || rush != null || push == null || push.Definition == null) return false;
        var step = push.Step;
        var needed = push.Definition.IsFloorBoss ? AutoFloorBossPlayers : AutoBossPlayers;
        AutoNewPart(step);
        autoBossAt = Time.time + AutoBossSeconds;
        autoWaitUsed = false;
        Announce(TowerChat.Boss, Localization.MSG_TOWER_BOSS_OPEN_AUTO, TowerWords.Floor(step), TowerWords.Part(step), TowerWords.BossKind(step), push.Definition.Boss.Name,
            Mathf.RoundToInt(AutoBossSeconds / 60f), needed);
        return true;
    }

    // the climb is on another part: its count of losses and its pause start over
    private void AutoNewPart(int step)
    {
        if (autoBossStep == step) return;
        autoBossStep = step;
        autoBossAt = -1f;
        autoLosses = 0;
        autoAfterLoss = false;
        autoPaused = false;
        autoWaitUsed = false;
    }

    /// <summary>Everyone is in the town after a clear (AfterClearRoutine): its break starts, said in the town's line; false with the setting off.</summary>
    private bool AutoTownBreak(string town, TowerFloorDefinition next, bool afterFloorBoss)
    {
        if (!AutoOn || rush != null || next == null) return false;
        var seconds = afterFloorBoss ? AutoTownFloorBossSeconds : AutoTownSeconds;
        autoClimbAt = Time.time + seconds;
        autoWaitUsed = false;
        Announce(TowerChat.Parts, Localization.MSG_TOWER_IN_TOWN_AUTO, town, TowerWords.Floor(next.Number), TowerWords.Part(next.Number), next.Name, Mathf.RoundToInt(seconds / 60f));
        return true;
    }

    // a boss called by hand or by vote: its own call, its pause and any hold are over
    private void AutoBossCalledByHand()
    {
        autoBossAt = -1f;
        autoPaused = false;
        autoLosses = 0;
        autoAfterLoss = false;
        autoHeld = false;
    }

    // a climb by hand or by vote: the break and any hold are over
    private void AutoClimbedByHand()
    {
        autoClimbAt = -1f;
        autoHeld = false;
    }

    // a boss rush started: the timers are off while it runs (the boss's is counted afresh after it)
    private void AutoRushStarted()
    {
        autoBossAt = -1f;
        autoClimbAt = -1f;
    }

    // an attempt on the climb's part was lost: called again on its own after the regroup, or paused after two in a row
    private void AutoLost(int step, Area on)
    {
        if (State == null || IsBeaten(step) || step != StreamFloor) return;
        AutoNewPart(step);
        autoLosses++;
        autoAfterLoss = true;
        autoBossAt = -1f;
        if (!AutoOn || autoLosses < AutoPauseLosses || autoPaused) return;
        autoPaused = true;
        autoPausedWith = on != null ? CountOn(on) : 0;
        var def = Tower.Get(step);
        Announce(TowerChat.Boss, Localization.MSG_TOWER_BOSS_AUTO_PAUSED, def != null ? def.Boss.Name : "", AutoMorePlayers(autoPausedWith));
    }

    // how many more players unpause it: a quarter more, at least two
    private static int AutoMorePlayers(int had) => Mathf.Max(2, Mathf.CeilToInt(had / 4f));

    // ---- !tower wait --------------------------------------------------------------------------------------------

    public enum WaitResult { Added, Held, HeldAlready, Released, AlreadyUsed, Nothing, Off, NotInTower, NotHeld, Denied }

    /// <summary>
    ///     !tower wait (or hold): anyone in the tower adds five minutes to the timer that runs, once per timer; the
    ///     streamer or a moderator holds the tower until a boss or a climb by hand, or !tower wait off
    ///     (<paramref name="release"/>). <paramref name="what"/> is what waits: 1 the boss, 2 the climb. Added, Held
    ///     and Released are said to everyone here; the rest is the caller's to reply.
    /// </summary>
    public WaitResult Wait(PlayerController player, bool canForce, bool release, out int what, out float secondsLeft)
    {
        what = 0;
        secondsLeft = 0f;
        if (!AutoOn) return WaitResult.Off;
        if (release)
        {
            if (!canForce) return WaitResult.Denied;
            if (!autoHeld) return WaitResult.NotHeld;
            autoHeld = false;
            Announce(Localization.MSG_TOWER_WAIT_RELEASED);
            return WaitResult.Released;
        }
        if (canForce)
        {
            if (!autoHeld) Announce(Localization.MSG_TOWER_WAIT_HELD);
            autoHeld = true;
            return WaitResult.Held;
        }
        if (!CanVote(player)) return WaitResult.NotInTower;
        if (autoHeld) return WaitResult.HeldAlready;
        if (autoBossAt < 0f && autoClimbAt < 0f) return WaitResult.Nothing;
        if (autoWaitUsed) return WaitResult.AlreadyUsed;
        autoWaitUsed = true;
        if (autoBossAt >= 0f)
        {
            autoBossAt += AutoWaitSeconds;
            what = 1;
            secondsLeft = autoBossAt - Time.time;
            var def = Tower.Get(StreamFloor);
            Announce(Localization.MSG_TOWER_WAIT_BOSS, player.PlayerName, def != null ? def.Boss.Name : "", TowerRepeat.Wait(Mathf.CeilToInt(secondsLeft)));
        }
        else
        {
            autoClimbAt += AutoWaitSeconds;
            what = 2;
            secondsLeft = autoClimbAt - Time.time;
            Announce(Localization.MSG_TOWER_WAIT_CLIMB, player.PlayerName, TowerRepeat.Wait(Mathf.CeilToInt(secondsLeft)));
        }
        return WaitResult.Added;
    }

    // ---- Every frame -------------------------------------------------------------------------------------------

    private void UpdateAuto()
    {
        if (!AutoOn || State == null)
        {
            autoBossAt = -1f;
            autoClimbAt = -1f;
            return;
        }
        if (rush != null) return;
        if (Time.time < nextAutoLook) return;
        var elapsed = lastAutoLook > 0f ? Time.time - lastAutoLook : 0f;
        lastAutoLook = Time.time;
        nextAutoLook = Time.time + AutoLookSeconds;
        // a vote that is open, the tower held, nobody here: the timers stand still
        autoNobodyHere = ActivePlayers() == 0 && !AnyAutoJoinerInside();
        var still = votes.Count > 0 || autoHeld || autoNobodyHere;
        UpdateAutoBoss(still, elapsed);
        UpdateAutoClimb(still, elapsed);
        UpdateRushHint();
    }

    private void UpdateAutoBoss(bool still, float elapsed)
    {
        var def = Tower.Get(StreamFloor);
        if (AllCleared || def == null || !State.BossOpen)
        {
            autoBossAt = -1f;
            return;
        }
        AutoNewPart(StreamFloor);
        if (still)
        {
            if (autoBossAt >= 0f) autoBossAt += elapsed;
            return;
        }
        var push = AreaAt(StreamFloor);
        if (autoPaused)
        {
            // more players came: it goes on by itself again
            if (push == null || CountOn(push) < autoPausedWith + AutoMorePlayers(autoPausedWith)) return;
            autoPaused = false;
            autoLosses = 0;
        }
        if (!AutoBossReady(push, def))
        {
            // not ready anymore: the timer clears, and starts afresh once it is
            autoBossAt = -1f;
            return;
        }
        if (autoBossAt < 0f)
        {
            autoBossAt = Time.time + (autoAfterLoss ? AutoRetrySeconds : AutoBossAgainSeconds);
            autoAfterLoss = false;
            autoWaitUsed = false;
        }
        if (Time.time < autoBossAt) return;
        autoBossAt = -1f;
        autoCalling = true;
        try
        {
            CallBoss(null, true, out _, StreamFloor);
        }
        finally
        {
            autoCalling = false;
        }
    }

    // the climb's part has enough of the group on it and nothing else goes on
    private bool AutoBossReady(Area push, TowerFloorDefinition def)
    {
        if (push == null || push.Loading || !push.Floor || attempt != TowerPhase.Closed || clearing != null || RetrySecondsLeft > 0f) return false;
        if (TowerCutscene.Playing || Opening || introBoss || MovingToNewTown) return false;
        var on = CountOn(push);
        if (on < (def.IsFloorBoss ? AutoFloorBossPlayers : AutoBossPlayers)) return false;
        // at least half the climbing group is there
        return on * 2 >= GroupPlayers().Count;
    }

    private void UpdateAutoClimb(bool still, float elapsed)
    {
        if (autoClimbAt < 0f) return;
        var town = TownPlayers();
        if (town.Count == 0 || AllCleared)
        {
            autoClimbAt = -1f;
            return;
        }
        // counted after the arrival's fly-over and the look at the world tower: it stands still meanwhile
        if (still || TowerCutscene.Playing || ArrivalDue || MovingToNewTown || WorldTower.HoldsArrival || TownLoading || clearing != null || Opening)
        {
            autoClimbAt += elapsed;
            return;
        }
        if (Time.time < autoClimbAt) return;
        autoClimbAt = -1f;
        // up through !tower: not those resting by the campfire, there by choice, or knocked out
        var up = 0;
        foreach (var p in town)
        {
            var h = p ? p.towerHandler : null;
            if (h == null || p.isDestroyed || h.Resting || h.RestOnArrival || h.Held || ownTown.Contains(p) || p.Stats.IsDead) continue;
            var r = Join(p);
            if (r == JoinResult.Joined || r == JoinResult.Loading || r == JoinResult.Elsewhere) up++;
        }
        var floor = Tower.Get(StreamFloor);
        var name = CurrentTown != null ? CurrentTown.Name : "";
        if (up > 0) Announce(TowerChat.Parts, Localization.MSG_TOWER_CLIMB_AUTO, up, name, TowerWords.Floor(StreamFloor), TowerWords.Part(StreamFloor), floor != null ? floor.Name : "");
    }

    // a complete tower has no boss of its own to call: now and then it says the boss rush is there
    private void UpdateRushHint()
    {
        if (!AllCleared || AllPlayers().Count == 0 || attempt != TowerPhase.Closed)
        {
            nextRushHint = 0f;
            return;
        }
        if (nextRushHint <= 0f)
        {
            // the first a little while after the tower filled (MSG_TOWER_TOP was just said after the last clear)
            nextRushHint = Time.time + 120f;
            return;
        }
        if (Time.time < nextRushHint) return;
        nextRushHint = Time.time + RushHintSeconds;
        var back = TowerRush.Back(1, HighestBeaten, BossBackIn);
        if (back.Count > 0) Announce(TowerChat.Parts, Localization.MSG_TOWER_RUSH_HINT, back.Count);
    }
}
