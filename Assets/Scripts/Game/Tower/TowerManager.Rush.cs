using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RavenNest.Combat;
using UnityEngine;

/// <summary>
///     The boss rush (docs/tower-rush-and-auto-design.md part A, docs/tower-design.md section 25; asked for on Discord
///     2026-12-07): !tower rush takes the climbing group through the stream's beaten bosses one after another, lowest
///     part first. For each boss the group goes to its part (on a part of rooms straight into the boss's room), gathers
///     for up to half a minute, gets a 20 s countdown (no intro) and fights; a win is one line in chat and a short break,
///     a loss the usual regroup and one more try, a second loss ends the rush. Bosses still away are skipped and swept
///     up at the end once they are back; the rush never reads a scroll. It pays the plain repeat rewards. The order and
///     the numbers are RavenNest.Combat.TowerRush (tested); this runs it.
/// </summary>
public sealed partial class TowerManager
{
    public enum RushStage
    {
        /// <summary>On the way to the next boss (or about to be).</summary>
        Moving,
        /// <summary>On the boss's part, waiting for everyone to be there.</summary>
        Gathering,
        Countdown,
        Fight,
        /// <summary>The boss fell: the server's answer is awaited.</summary>
        Saving,
        /// <summary>A short break after a win before the next boss.</summary>
        Break,
        /// <summary>Lost once: the group regroups for one more try.</summary>
        Regroup,
    }

    /// <summary>A boss rush that is on (<see cref="Rush"/>): what the panel and !tower rush info show.</summary>
    public sealed class BossRush
    {
        /// <summary>The range of steps it covers.</summary>
        public int From { get; internal set; }
        public int To { get; internal set; }

        /// <summary>The boss it is on now, or just beat (its step), 0 before the first.</summary>
        public int Step { get; internal set; }

        /// <summary>The part it is on: where !tower goes meanwhile.</summary>
        public Area Area { get; internal set; }

        public RushStage Stage
        {
            get => stage;
            internal set
            {
                if (stage == value) return;
                stage = value;
                StageSince = Time.time;
            }
        }
        private RushStage stage;

        /// <summary>
        ///     When the stage last changed (Time.time): the watchdog (TowerManager.RushWatchdog). Starts with the rush: at 0
        ///     the first boss of every rush counted as stuck since the game started and was skipped at once.
        /// </summary>
        public float StageSince { get; private set; } = Time.time;

        /// <summary>Bosses beaten in it so far.</summary>
        public int Wins { get; internal set; }

        /// <summary>When it started (Time.time).</summary>
        public float StartedAt { get; internal set; }

        /// <summary>When the stage's wait ends (Time.time): the longest a gathering takes, a break's end.</summary>
        public float StageUntil { get; internal set; }

        /// <summary>The bosses it is to fight: those back when it started, and any picked up since.</summary>
        public int Count => Planned.Count;

        /// <summary>The bosses done with: beaten, skipped, refused or held.</summary>
        public int DoneCount => Done.Count;

        /// <summary>The boss's place in the rush, 1 for the first: "Rush 5 / 38".</summary>
        public int Index => Mathf.Clamp(Stage == RushStage.Break ? Done.Count : Done.Count + 1, 1, Mathf.Max(1, Count));

        internal readonly HashSet<int> Planned = new HashSet<int>();
        internal readonly HashSet<int> Done = new HashSet<int>();
        internal readonly Dictionary<int, int> Losses = new Dictionary<int, int>();
        // the step from which the next boss is looked for (the sweep starts over from From)
        internal int Cursor;
        // the earliest the next countdown may start: two wins at least TowerRush.MinWinGapSeconds apart
        internal float NotBefore = -1000f;
        internal float FellAt;
        internal float EmptySince = -1f;
        // the streamer, a moderator or the panel's Challenge: the next countdown now, without the gathering or the break
        internal bool Hurry;
        internal float NextTry;
        // who goes to the first boss: the group and the town (not those resting or there by choice)
        internal List<PlayerController> FirstGroup;
        // bosses the watchdog skipped one after another (a win sets it back to 0)
        internal int Stuck;
    }

    private BossRush rush;

    // the part whose route is to open to the boss as its players arrive (MoveGroup with rally)
    private Area rallyArea;

    /// <summary>The boss rush that is on, or null.</summary>
    public BossRush Rush => rush;

    public bool Rushing => rush != null;

    /// <summary>The part the boss rush is on, or null.</summary>
    public Area RushArea => rush?.Area;

    /// <summary>The key of the vote to end the rush (a majority only).</summary>
    public const string RushStopVote = "rush stop";

    /// <summary>The key of a vote for a rush over a range of steps: "rush 21 60".</summary>
    public static string RushVote(int from, int to) => "rush " + from.ToString(CultureInfo.InvariantCulture) + " " + to.ToString(CultureInfo.InvariantCulture);

    /// <summary>A vote's key as a rush's range; false when it is not one.</summary>
    public static bool TryParseRushVote(string key, out int from, out int to)
    {
        from = to = 0;
        if (key == null || !key.StartsWith("rush ") || key == RushStopVote) return false;
        var parts = key.Split(' ');
        return parts.Length == 3
            && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out from)
            && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out to);
    }

    /// <summary>Seconds left of the open rush vote (any range), 0 when none is open.</summary>
    public int RushVoteSecondsLeft()
    {
        foreach (var kv in votes)
            if (Time.time < kv.Value.Ends && TryParseRushVote(kv.Key, out _, out _)) return VoteSecondsLeft(kv.Key);
        return 0;
    }

    /// <summary>The highest part whose boss the stream has beaten, as a step (0 for none).</summary>
    public int HighestBeaten => State == null ? 0 : Mathf.Clamp(State.Floor - 1, 0, Tower.TopFloor);

    private bool RushOwns(Area area) => rush != null && area != null && rush.Area == area;

    /// <summary>The boss the rush goes on to after the one it is on (its step), 0 when it is the last.</summary>
    public int RushNextStep()
    {
        var r = rush;
        if (r == null) return 0;
        // before the first, or while it moves on: the one it is going to; else the one after the current boss
        var done = new HashSet<int>(r.Done);
        if (r.Step > 0) done.Add(r.Step);
        return TowerRush.Next(r.From, r.To, r.Step > 0 ? r.Step + 1 : r.Cursor, done, BossBackIn);
    }

    // "floor 4, part 8, Big Gorp", or "the end of the rush"
    private string RushNextText(int next)
    {
        var def = Tower.Get(next);
        return next > 0 && def != null
            ? string.Format(Localization.UI_TOWER_RUSH_NEXT, TowerWords.Floor(next), TowerWords.Part(next), ShortName(def.Boss.Name))
            : Localization.UI_TOWER_RUSH_NEXT_END;
    }

    /// <summary>"84-101": the low and the high end of how many minutes the bosses take.</summary>
    public static string RushMinutes(IEnumerable<int> steps)
    {
        var low = TowerRush.EstimateMinutes(steps);
        return low.ToString(CultureInfo.InvariantCulture) + "-" + TowerRush.EstimateMaxMinutes(low).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The bosses of a rush still to come (back ones not done), for its time left.</summary>
    public List<int> RushLeft()
    {
        var list = new List<int>();
        var r = rush;
        if (r == null) return list;
        foreach (var s in TowerRush.Back(r.From, r.To, BossBackIn)) if (!r.Done.Contains(s)) list.Add(s);
        return list;
    }

    // ---- Starting and stopping ---------------------------------------------------------------------------------

    public enum RushResult { Started, Voted, NotReady, NotInTower, NothingBeaten, NothingBack, UnderWay, Already, Nobody }

    /// <summary>
    ///     !tower rush: the streamer or a moderator starts it at once; anyone else of the climbing group votes for it,
    ///     as for a boss (one voice passes after a minute, a majority at once). <paramref name="joinOpen"/>: a voice
    ///     without a range counts for a rush vote that is open, whatever its range. Refused with nothing back in the
    ///     range, during a boss attempt or a clear, or with nobody in the tower.
    /// </summary>
    public RushResult StartRush(PlayerController player, int from, int to, bool canForce, bool joinOpen, out int votesNeeded)
    {
        votesNeeded = 0;
        if (State == null)
        {
            if (!stateRequested) RefreshState();
            return RushResult.NotReady;
        }
        if (rush != null) return RushResult.Already;
        var highest = HighestBeaten;
        if (highest < 1) return RushResult.NothingBeaten;
        to = Mathf.Min(to, highest);
        if (!canForce && joinOpen)
        {
            foreach (var kv in votes)
                if (Time.time < kv.Value.Ends && TryParseRushVote(kv.Key, out var openFrom, out var openTo)) { from = openFrom; to = openTo; break; }
        }
        var back = TowerRush.Back(from, to, BossBackIn);
        if (back.Count == 0) return RushResult.NothingBack;
        if (attempt != TowerPhase.Closed || clearing != null || MovingToNewTown || Opening) return RushResult.UnderWay;
        var group = RushGroup();
        if (group.Count == 0) return RushResult.Nobody;
        var key = RushVote(from, to);
        if (!canForce)
        {
            if (!CanVote(player)) return RushResult.NotInTower;
            votesNeeded = AddVote(key, player, false, true);
            if (votesNeeded > 0)
            {
                if (VoteJustOpened)
                    Announce(Localization.MSG_TOWER_RUSH_VOTE_OPENED, player.PlayerName, back.Count, TowerWords.Floor(from), TowerWords.Part(from),
                        TowerWords.Floor(to), TowerWords.Part(to), (int)VoteSeconds, votesNeeded);
                return RushResult.Voted;
            }
        }
        votes.Remove(key);
        BeginRush(from, to, group);
        return RushResult.Started;
    }

    // a rush vote's time is up (one voice is enough, as for the boss): it starts as the streamer's would
    private void PassRushVote(int from, int to)
    {
        var result = StartRush(null, from, to, true, false, out _);
        if (result == RushResult.NothingBack)
        {
            var next = TowerRush.NextBack(from, Mathf.Min(to, HighestBeaten), BossBackIn, out var seconds);
            var def = Tower.Get(next);
            Announce(Localization.MSG_TOWER_RUSH_NOTHING_BACK, TowerWords.Floor(from), TowerWords.Part(from), TowerWords.Floor(to), TowerWords.Part(to),
                def != null ? def.Boss.Name : "-", TowerRepeat.Wait(seconds));
        }
        else if (result == RushResult.UnderWay) Announce(Localization.MSG_TOWER_RUSH_BUSY);
        else if (result == RushResult.Nobody) Announce(Localization.MSG_TOWER_RUSH_NOBODY);
    }

    // who goes along: the climbing group (not those on a part of their own) and the town, but those resting by the
    // campfire, there by choice (!tower town, !tower rest) or knocked out
    private List<PlayerController> RushGroup()
    {
        var list = GroupPlayers();
        foreach (var p in TownPlayers())
        {
            var h = p.towerHandler;
            if (!p || p.isDestroyed || h == null || ownTown.Contains(p) || h.Resting || h.RestOnArrival || h.Held || p.Stats.IsDead) continue;
            list.Add(p);
        }
        return list;
    }

    // everyone with the rush now: on its part and on the way there
    private List<PlayerController> RushMembers(BossRush r)
    {
        var list = r.Area != null ? PlayersOn(r.Area) : new List<PlayerController>();
        if (r.Area != null) foreach (var p in r.Area.Pending) if (p && !list.Contains(p)) list.Add(p);
        return list;
    }

    private void BeginRush(int from, int to, List<PlayerController> group)
    {
        votes.Clear();
        bossVoteStep = null;
        // the tower's own calls are off while it runs (TowerManager.Auto)
        AutoRushStarted();
        rush = new BossRush { From = from, To = to, Cursor = from, StartedAt = Time.time, FirstGroup = group };
        rush.Stage = RushStage.Moving;
        foreach (var s in TowerRush.Back(from, to, BossBackIn)) rush.Planned.Add(s);
        // everyone with !auto tower comes along, those who had left a finished tower too: with anyone still inside it never
        // emptied, and they stayed out of every rush after (Admiral_Ner on Discord, 2026-12-15). In a moment, when it has its part
        leftByThemselves.Clear();
        nextAutoJoin = Time.time + 2f;
        Announce(TowerChat.Result, Localization.MSG_TOWER_RUSH_STARTED, rush.Count, TowerWords.Floor(from), TowerWords.Part(from), TowerWords.Floor(to), TowerWords.Part(to), RushMinutes(rush.Planned));
        var away = TowerRush.Away(from, to, BossBackIn);
        if (away.Count > 0)
            Announce(TowerChat.Parts, Localization.MSG_TOWER_RUSH_AWAY, away.Count, string.Join(", ", away.Take(8).Select(Tower.Short)) + (away.Count > 8 ? ", ..." : ""));
        Shinobytes.Debug.Log("Tower: boss rush from " + Tower.Short(from) + " to " + Tower.Short(to) + ", " + rush.Count + " back, " + away.Count + " away, " + group.Count + " player(s).");
    }

    public enum RushStopResult { Stopped, Voted, NotRushing, NotInTower }

    /// <summary>
    ///     !tower rush stop: the streamer or a moderator at once; anyone else of the group votes, and only a majority of
    ///     those who are here ends it (one voice must not end everyone's rush). A fight under way is fought out.
    /// </summary>
    public RushStopResult StopRush(PlayerController player, bool canForce, out int votesNeeded)
    {
        votesNeeded = 0;
        if (rush == null) return RushStopResult.NotRushing;
        if (!canForce)
        {
            if (!CanVote(player)) return RushStopResult.NotInTower;
            votesNeeded = AddVote(RushStopVote, player, true, true);
            if (votesNeeded > 0)
            {
                if (VoteJustOpened) Announce(Localization.MSG_TOWER_RUSH_STOP_VOTE_OPENED, player.PlayerName, votesNeeded, (int)VoteSeconds);
                return RushStopResult.Voted;
            }
        }
        EndRush(RushEnd.Stopped);
        return RushStopResult.Stopped;
    }

    /// <summary>
    ///     !tower rush skip (the streamer or a moderator): the boss the rush is on (or goes to next) is left out, also
    ///     during its countdown or fight, and the rush goes on. False when there is none to skip.
    /// </summary>
    public bool SkipRushBoss(out string boss)
    {
        boss = null;
        var r = rush;
        if (r == null || r.Stage == RushStage.Saving) return false;
        // between bosses: the one it goes to next; else the one it is on
        var step = r.Stage == RushStage.Break || r.Stage == RushStage.Moving ? TowerRush.Next(r.From, r.To, r.Cursor, r.Done, BossBackIn) : r.Step;
        if (step <= 0) return false;
        var def = Tower.Get(step);
        boss = def != null ? def.Boss.Name : Tower.Short(step);
        // its countdown or fight ends with nothing paid
        if (attempt != TowerPhase.Closed && r.Area != null && fightArea == r.Area && r.Step == step) EndAttempt();
        r.Done.Add(step);
        r.Cursor = Mathf.Max(r.Cursor, step + 1);
        r.Hurry = false;
        if (r.Stage != RushStage.Break) r.Stage = RushStage.Moving;
        Announce(TowerChat.Boss, Localization.MSG_TOWER_RUSH_SKIPPED, boss);
        return true;
    }

    /// <summary>The streamer's, a moderator's or the panel's call during a rush: its next countdown now (not during a regroup).</summary>
    private bool RushCallNow()
    {
        var r = rush;
        if (r == null || r.Stage == RushStage.Countdown || r.Stage == RushStage.Fight || r.Stage == RushStage.Saving || r.Stage == RushStage.Regroup) return false;
        r.Hurry = true;
        return true;
    }

    private enum RushEnd { Complete, Stopped, Held, Empty, Closed }

    // The rush is over: said (a gold banner when every boss of it is done), and mid-climb the group goes back to the
    // climb's part. A countdown of the rush's that has not begun is called off; a fight under way is fought out (as a
    // plain repeat). Closing the tower or the rush emptying moves nobody.
    private void EndRush(RushEnd how, string boss = null)
    {
        var r = rush;
        if (r == null) return;
        rush = null;
        rallyArea = null;
        votes.Remove(RushStopVote);
        var area = r.Area;
        if (attempt == TowerPhase.Countdown && area != null && fightArea == area) EndAttempt();
        var time = TowerRush.Duration(Time.time - r.StartedAt);
        switch (how)
        {
            case RushEnd.Complete:
                Announce(TowerChat.Result, Localization.MSG_TOWER_RUSH_DONE, r.Wins, time);
                if (r.Wins > 0) Shinobytes.UI.TowerHudView.ShowRecord(Localization.UI_TOWER_RUSH_DONE, string.Format(Localization.UI_TOWER_RUSH_DONE_LINE, r.Wins, time));
                break;
            case RushEnd.Stopped:
                Announce(TowerChat.Result, Localization.MSG_TOWER_RUSH_STOPPED, r.Wins, time);
                break;
            case RushEnd.Held:
                Announce(TowerChat.Result, Localization.MSG_TOWER_RUSH_HELD, boss ?? "", r.Wins, time);
                break;
            case RushEnd.Empty:
                Announce(TowerChat.Result, Localization.MSG_TOWER_RUSH_EMPTY, r.Wins);
                break;
        }
        Shinobytes.Debug.Log("Tower: boss rush ended (" + how + ") after " + r.Wins + " win(s) of " + r.Count + " in " + time + ".");
        // the whole tower is beaten: there is no climb to go back to, so they stay and train, and it is said (players wondered
        // whether they should have gone to the town: Admiral_Ner on Discord, 2026-12-15; the owner keeps it so for now)
        if (AllCleared && how != RushEnd.Closed && how != RushEnd.Empty && area != null && areas.Contains(area) && CountOn(area) > 0)
            Announce(TowerChat.Parts, Localization.MSG_TOWER_RUSH_STAY, TowerWords.Floor(area.Step), TowerWords.Part(area.Step));
        if (how == RushEnd.Closed || how == RushEnd.Empty || AllCleared || area == null || !areas.Contains(area) || area.Step == StreamFloor) return;
        if (attempt != TowerPhase.Closed || clearing != null) return;
        var group = RushMembers(r);
        group.RemoveAll(p => OnOwnWay(p));
        if (group.Count > 0 && MoveGroup(StreamFloor, group, out _))
            Announce(TowerChat.Parts, Localization.MSG_TOWER_RUSH_TO_CLIMB, TowerWords.Floor(StreamFloor), TowerWords.Part(StreamFloor));
    }

    // ---- Every frame -------------------------------------------------------------------------------------------

    private void UpdateRush()
    {
        var r = rush;
        if (r == null || State == null) return;
        // its part went (the debug menu's layouts): it moves the group again
        if (r.Area != null && (r.Area.Unloading || r.Area.Closing || !areas.Contains(r.Area)))
        {
            r.Area = null;
            if (r.Stage != RushStage.Saving && r.Stage != RushStage.Fight) r.Stage = RushStage.Moving;
        }

        // nobody with it for a while: it ends (a fight and its answer are waited for)
        var area = r.Area;
        if (area != null && r.Stage != RushStage.Fight && r.Stage != RushStage.Saving)
        {
            if (CountOn(area) + area.Pending.Count > 0) r.EmptySince = -1f;
            else if (r.EmptySince < 0f) r.EmptySince = Time.time;
            else if (Time.time - r.EmptySince > TowerRush.EmptySeconds)
            {
                EndRush(RushEnd.Empty);
                return;
            }
        }

        if (RushWatchdog(r)) return;

        switch (r.Stage)
        {
            case RushStage.Moving:
                RushMove(r);
                break;
            case RushStage.Gathering:
                RushGather(r);
                break;
            case RushStage.Countdown:
            case RushStage.Fight:
                if (attempt == TowerPhase.Fight && fightArea == r.Area) r.Stage = RushStage.Fight;
                else if (attempt == TowerPhase.Closed)
                {
                    // called off (nobody was left on the part as it began): it gathers again
                    r.Stage = RushStage.Gathering;
                    r.StageUntil = Time.time + TowerRush.GatherSeconds;
                }
                break;
            case RushStage.Saving:
                if (Time.time - r.FellAt > RushAnswerSeconds) RushGiveUp(r.Step, "timeout");
                break;
            case RushStage.Break:
                if (r.Hurry || Time.time >= r.StageUntil) r.Stage = RushStage.Moving;
                break;
            case RushStage.Regroup:
                if (RetrySecondsLeft <= 0f)
                {
                    r.Stage = RushStage.Gathering;
                    r.StageUntil = Time.time + TowerRush.GatherSeconds;
                }
                break;
        }
    }

    /// <summary>
    ///     The longest the rush may stand on its way to a boss or gathering for it (fights took up to 5:32, and another
    ///     part's fight holds it up meanwhile). wcorbee's rush stood after 6-7 for seven hours with nothing in the log
    ///     to say why (Discord, 2026-12-18).
    /// </summary>
    private const float RushStuckSeconds = 360f;

    // Moving or gathering for longer than that: what it waits on goes in the log, the boss is left out and the rush goes
    // on; three in a row and the rush ends, so it never stands still for good. True when it acted.
    private bool RushWatchdog(BossRush r)
    {
        if (r.Stage != RushStage.Moving && r.Stage != RushStage.Gathering) return false;
        if (Time.time - r.StageSince < RushStuckSeconds) return false;
        var step = r.Stage == RushStage.Gathering && r.Area != null ? r.Area.Step : TowerRush.Next(r.From, r.To, r.Cursor, r.Done, BossBackIn);
        var a = r.Area;
        var sb = new System.Text.StringBuilder();
        sb.Append("Tower: rush stuck ").Append((int)(Time.time - r.StageSince)).Append(" s in ").Append(r.Stage)
            .Append(" for ").Append(step > 0 ? Tower.Short(step) : "-").Append(", step ").Append(r.Step)
            .Append(", attempt ").Append(attempt).Append(fightArea != null ? " on " + Tower.Short(fightArea.Step) : "")
            .Append(", clearing ").Append(clearing != null ? Tower.Short(clearing.Step) : "-")
            .Append(", scene loading ").Append(sceneLoading).Append(", moving to town ").Append(MovingToNewTown)
            .Append(", retry ").Append(RetrySecondsLeft.ToString("0", CultureInfo.InvariantCulture))
            .Append(", not before ").Append((r.NotBefore - Time.time).ToString("0", CultureInfo.InvariantCulture))
            .Append(", next try ").Append((r.NextTry - Time.time).ToString("0", CultureInfo.InvariantCulture))
            .Append(", back in ").Append(step > 0 ? BossBackIn(step) : -1);
        if (a != null)
            sb.Append(", its part ").Append(Tower.Short(a.Step)).Append(" loading ").Append(a.Loading).Append(" floor ").Append(a.Floor ? "yes" : "no")
                .Append(" on it ").Append(CountOn(a)).Append(" pending ").Append(a.Pending.Count).Append(" unloading ").Append(a.Unloading);
        sb.Append(", areas:");
        foreach (var x in areas)
            sb.Append(' ').Append(Tower.Short(x.Step)).Append('[').Append(x.Loading ? "L" : "").Append(x.Unloading ? "U" : "").Append(x.Closing ? "C" : "")
                .Append(x.Floor ? "" : "-").Append(CountOn(x)).Append('/').Append(x.Pending.Count).Append(" slot ").Append(x.Slot).Append(']');
        Shinobytes.Debug.LogWarning(sb.ToString());

        if (++r.Stuck >= 3 || step <= 0)
        {
            EndRush(RushEnd.Stopped);
            return true;
        }
        var def = Tower.Get(step);
        r.Done.Add(step);
        r.Cursor = Mathf.Max(r.Cursor, step + 1);
        r.Hurry = false;
        // on at once (a short break first, so the stage's time starts again even when it was Moving)
        r.Stage = RushStage.Break;
        r.StageUntil = Time.time;
        Announce(TowerChat.Boss, Localization.MSG_TOWER_RUSH_SKIPPED, def != null ? def.Boss.Name : Tower.Short(step));
        return true;
    }

    // to the next boss's part: the group goes (on a part of rooms into the boss's room), or the rush is done
    private void RushMove(BossRush r)
    {
        if (Time.time < r.NextTry || attempt != TowerPhase.Closed || clearing != null) return;
        var next = TowerRush.Next(r.From, r.To, r.Cursor, r.Done, BossBackIn);
        if (next == 0)
        {
            EndRush(RushEnd.Complete);
            return;
        }
        var group = r.FirstGroup ?? RushMembers(r);
        group.RemoveAll(p => !p || p.isDestroyed || p.towerHandler == null || !p.towerHandler.InTower);
        if (group.Count == 0)
        {
            EndRush(RushEnd.Empty);
            return;
        }
        var was = r.Step;
        // the next part keeps its place while it opens (Reserved)
        r.Step = next;
        if (!MoveGroup(next, group, out var target, true))
        {
            // every place is taken by a move still under way: a moment
            r.Step = was;
            r.NextTry = Time.time + 1f;
            return;
        }
        r.FirstGroup = null;
        // swept up: a boss that was away when it started and is back now
        r.Planned.Add(next);
        r.Area = target;
        r.Stage = RushStage.Gathering;
        r.StageUntil = Time.time + TowerRush.GatherSeconds;
        r.EmptySince = -1f;
    }

    // everyone there (loaded, nobody on the way), or half a minute: its countdown
    private void RushGather(BossRush r)
    {
        var area = r.Area;
        if (area == null)
        {
            r.Stage = RushStage.Moving;
            return;
        }
        var loaded = !area.Loading && area.Floor;
        if (!loaded) return;
        if (area.Pending.Count > 0 && Time.time < r.StageUntil && !r.Hurry) return;
        // two wins at least TowerRush.MinWinGapSeconds apart (the server refuses a clear too soon after the last)
        if (Time.time < r.NotBefore) return;
        if (attempt != TowerPhase.Closed || clearing != null || RetrySecondsLeft > 0f || CountOn(area) == 0) return;
        var def = area.Definition;
        // fought or called away meanwhile: on to the next
        if (def == null || BossBackIn(area.Step) != 0)
        {
            r.Done.Add(area.Step);
            r.Cursor = Mathf.Max(r.Cursor, area.Step + 1);
            r.Stage = RushStage.Moving;
            return;
        }
        r.Hurry = false;
        StartCountdown(area, TowerRush.CountdownSeconds, false);
        r.Stage = RushStage.Countdown;
        Announce(TowerChat.Boss, Localization.MSG_TOWER_RUSH_COUNTDOWN, r.Index, r.Count, TowerWords.Floor(area.Step), TowerWords.Part(area.Step), def.Boss.Name, TowerRush.CountdownSeconds);
    }

    // The way to the boss's room opens before the players arrive (they arrive in it: TowerRoute.Arrival); an area still
    // loading does it as it arrives (LoadRoutine).
    private void RallyOnArrival(Area area)
    {
        rallyArea = area;
        var route = area != null && area.Floor && !area.Loading ? area.Floor.Route : null;
        if (route && route.Valid) route.OpenToBoss();
    }

    // ---- What the fights say -----------------------------------------------------------------------------------

    // its boss fell (Won, before the server's answer): it waits for that
    private void RushFell(int step)
    {
        var r = rush;
        if (r == null || r.Step != step) return;
        r.Stage = RushStage.Saving;
        r.FellAt = Time.time;
    }

    /// <summary>The server took the win: the rush's line, its break, and on. False when the rush has ended meanwhile.</summary>
    private bool RushWon(int step, TowerFloorDefinition def, string time, int players, long coins, int items)
    {
        var r = rush;
        if (r == null || r.Step != step || r.Stage != RushStage.Saving) return false;
        r.Done.Add(step);
        r.Wins++;
        r.Stuck = 0;
        r.Losses.Remove(step);
        r.Cursor = step + 1;
        var fall = def.IsFloorBoss ? FloorBossFallSeconds : BossFallSeconds;
        r.NotBefore = (float)TowerRush.CountdownNotBefore(r.FellAt);
        r.StageUntil = r.FellAt + (float)TowerRush.BreakAfter(fall);
        r.Stage = RushStage.Break;
        Announce(TowerChat.Result, Localization.MSG_TOWER_RUSH_WON, r.Done.Count, r.Count, def.Boss.Name, time, players,
            coins.ToString("N0", CultureInfo.InvariantCulture), items, RushNextText(TowerRush.Next(r.From, r.To, r.Cursor, r.Done, BossBackIn)));
        // the balance check the owner asked for (A8): every repeat kill of a rush in the log
        Shinobytes.Debug.Log("Tower: rush kill " + r.Done.Count + "/" + r.Count + " " + Tower.Short(step) + " in " + time + " with " + players + " player(s).");
        return true;
    }

    /// <summary>The server refused the clear: the boss is skipped and the rush goes on. False when the rush has ended meanwhile.</summary>
    private bool RushRefused(int step, TowerFloorDefinition def, string reason)
    {
        var r = rush;
        if (r == null || r.Step != step) return false;
        r.Done.Add(step);
        r.Cursor = step + 1;
        r.StageUntil = Time.time + TowerRush.BreakSeconds;
        r.NotBefore = Mathf.Max(r.NotBefore, (float)TowerRush.CountdownNotBefore(r.FellAt));
        r.Stage = RushStage.Break;
        Announce(Localization.MSG_TOWER_RUSH_REFUSED, def != null ? def.Boss.Name : "", reason ?? "");
        return true;
    }

    /// <summary>
    ///     How long after its boss fell the rush waits for the server's answer at most: past all the tries (SaveClear), the
    ///     last one's own timeout (100 s) and the fall. It never came once, and the rush stood on that part for hours.
    /// </summary>
    private const float RushAnswerSeconds = SaveClearSeconds + 120f;

    // The win's answer never came, or handling it failed: the boss is left out and the rush goes on to the next, as after
    // a refused clear, so it is never stuck waiting.
    private void RushGiveUp(int step, string why)
    {
        var r = rush;
        if (r == null || r.Step != step || r.Stage != RushStage.Saving) return;
        Shinobytes.Debug.LogWarning("Tower: rush gave up on " + Tower.Short(step) + " (" + why + ").");
        var def = Tower.Get(step);
        if (clearing != null && clearing == r.Area) clearing = null;
        RushRefused(step, def, why == "error" ? "something went wrong" : "no answer from the server");
    }

    // lost (Lost): one more try after the regroup, a second loss ends the rush
    private void RushLost(Area on, TowerFloorDefinition def)
    {
        var r = rush;
        if (r == null || on == null || r.Area != on || def == null) return;
        r.Losses.TryGetValue(r.Step, out var losses);
        r.Losses[r.Step] = ++losses;
        if (losses >= TowerRush.MaxLosses)
        {
            r.Done.Add(r.Step);
            EndRush(RushEnd.Held, def.Boss.Name);
            return;
        }
        r.Stage = RushStage.Regroup;
        Announce(TowerChat.Boss, Localization.MSG_TOWER_RUSH_RETRY, def.Boss.Name);
    }
}
