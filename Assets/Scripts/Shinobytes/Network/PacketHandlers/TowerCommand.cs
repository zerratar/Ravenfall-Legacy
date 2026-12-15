using System;
using System.Globalization;
using RavenNest.Combat;

/// <summary>
/// The tower from chat (docs/tower-design.md; the words and commands as built: docs/tower-worlds-proposal.md sections
/// 12 and 13). The bot sends "tower_command" with the action first: !tower (to the part the climb is on, or the town
/// when everyone waits there between parts), !tower leave, !tower info, !tower town (the floor's town, Mossgate first),
/// !tower talk elm (one of the town's people: their quest chain, or a rumour), !tower map (the floor map on screen for a
/// while), and the choices for everyone, which the streamer or a moderator makes at once and anyone in the tower can
/// vote for (section 16): !tower boss (an attempt on the part's guardian), !tower climb (from the town up to the next
/// part), !tower all part 3 (the climbing group goes to a part already reached) and !tower close (everyone
/// out for now). !tower vote climb is the same as !tower climb.
/// A place typed alone takes only the player who types it, the streamer too, to a part the stream has cleared, to
/// train there: !tower part 7 (a part of the floor they are on), !tower floor 2 (that floor's latest part),
/// !tower floor 2 part 7, or short !tower 2-7; !tower train 7 is !tower part 7. !tower part or !tower floor alone is
/// !tower: back to the climb. With all in front (or everyone, group) it is the climbing group that goes, as
/// !tower part 7 did before; !tower all alone brings it back to the climb. Players who went to a cleared part by
/// themselves stay where they are (as those in the town do) until they type !tower.
/// !tower rush (docs/tower-design.md section 25) fights the stream's beaten bosses one after another: !tower rush 4
/// (floor 4), !tower rush 3-1, !tower rush 3-1 4-10, !tower rush all; !tower rush stop, skip and info. !tower wait
/// asks for five more minutes before the tower goes on by itself (the streamer or a moderator holds it).
/// </summary>
public class TowerCommand : ChatBotCommandHandler<string>
{
    public TowerCommand(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(string data, GameMessage gm, GameClient client)
    {
        var tower = TowerManager.Instance;
        if (!tower)
        {
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }

        var text = (data ?? "").Trim().ToLowerInvariant();
        // !tower vote climb: the same as !tower climb
        if (text.StartsWith("vote ")) text = text.Substring(5).Trim();
        var space = text.IndexOf(' ');
        var action = space < 0 ? text : text.Substring(0, space);
        var user = gm.Sender;
        var player = PlayerManager.GetPlayer(user);
        var canForce = user.IsBroadcaster || user.IsModerator || (player && (player.IsGameAdmin || player.IsGameModerator));

        // the streamer closed the tower (settings): nobody goes in; those inside can still leave and look
        // (the streamer and moderators can still close it, which sends out anyone left inside)
        var closing = canForce && (action == "close" || action == "quit" || action == "end" || action == "stop");
        if (!SettingsApplier.TowerOpen && !closing && action != "leave" && action != "exit" && action != "info" && action != "status"
            && action != "skill" && action != "style")
        {
            var inside = player && player.towerHandler != null && player.towerHandler.InTower;
            client.SendReply(gm, inside ? Localization.MSG_TOWER_CLOSED_INSIDE : Localization.MSG_TOWER_CLOSED_HERE);
            return;
        }

        // from the plaza at the foot of the tower in the main world, a player who goes in walks in through the gate
        // first; the command runs again when they are inside (WorldTower)
        if (WorldTower.WalksInFirst(player, action, () => Handle(data, gm, client)))
        {
            client.SendReply(gm, Localization.MSG_TOWER_WALK_IN);
            return;
        }

        try
        {
            switch (action)
            {
                case "leave":
                case "exit":
                    Leave(tower, player, gm, client);
                    return;
                case "boss":
                case "challenge":
                    // !tower boss now (or start, go): the streamer or a moderator skips the countdown
                    var bossArg = space < 0 ? "" : text.Substring(space + 1).Trim().ToLowerInvariant();
                    Boss(tower, player, canForce, bossArg == "now" || bossArg == "start" || bossArg == "go", gm, client);
                    return;
                case "climb":
                case "up":
                case "continue":
                case "next":
                    Climb(tower, player, canForce, gm, client);
                    return;
                case "close":
                case "quit":
                case "end":
                case "stop":
                    Close(tower, player, canForce, gm, client);
                    return;
                case "info":
                case "status":
                    Info(tower, player, gm, client);
                    return;
                case "help":
                case "commands":
                case "?":
                    client.SendReply(gm, Localization.MSG_TOWER_HELP);
                    return;
                case "floor":
                case "part":
                case "train":
                    // !tower part 7, !tower floor 2, !tower floor 2 part 7: this player goes to a part the stream has
                    // cleared, to train there. Alone: back to the climb, as !tower
                    if (space < 0) { Join(tower, player, gm, client); return; }
                    Visit(tower, player, (action == "floor" ? "floor " : "part ") + text.Substring(space + 1).Trim(), gm, client);
                    return;
                case "all":
                case "everyone":
                case "group":
                    // !tower all part 7, !tower all 2-7: the climbing group goes there (votes but for the streamer);
                    // alone: the group back to the climb's part. Those on a part of their own stay
                    MoveAll(tower, player, space < 0 ? "" : text.Substring(space + 1).Trim(), canForce, gm, client);
                    return;
                case "map":
                    Map(tower, player, gm, client);
                    return;
                case "town":
                    // !tower town, or !tower town rimeholt
                    Town(tower, player, space < 0 ? null : RavenNest.Combat.Tower.Town(text.Substring(space + 1).Trim()), space < 0 ? null : text.Substring(space + 1).Trim(), gm, client);
                    return;
                case "rest":
                case "sleep":
                    Rest(tower, player, gm, client);
                    return;
                case "talk":
                case "speak":
                    Talk(player, space < 0 ? "" : text.Substring(space + 1).Trim(), gm, client);
                    return;
                case "auto":
                case "autojoin":
                    // !tower auto on|off|status, and !auto tower from the bot
                    Auto(tower, player, space < 0 ? "" : text.Substring(space + 1).Trim(), gm, client);
                    return;
                case "scroll":
                    Scroll(tower, player, gm, client);
                    return;
                case "skill":
                case "style":
                    // !tower skill magic, !tower skill (what it is), !tower skill clear: as !dungeon skill and !raid skill
                    TowerSkill(tower, player, space < 0 ? "" : text.Substring(space + 1).Trim(), gm, client);
                    return;
                case "record":
                case "records":
                case "best":
                case "times":
                    Records(tower, player, space < 0 ? "" : text.Substring(space + 1).Trim(), gm, client);
                    return;
                case "rush":
                case "bossrush":
                    // !tower rush, !tower rush 4, !tower rush 3-1 4-10, !tower rush stop|skip|info
                    Rush(tower, player, space < 0 ? "" : text.Substring(space + 1).Trim(), canForce, gm, client);
                    return;
                case "wait":
                case "hold":
                    // !tower wait: five more minutes; the streamer or a moderator holds it (!tower wait off lets go)
                    Wait(tower, player, space < 0 ? "" : text.Substring(space + 1).Trim(), canForce, gm, client);
                    return;
                default:
                    // !tower mossgate, !tower rimeholt: that town
                    var named = RavenNest.Combat.Tower.Town(action);
                    if (named != null)
                    {
                        Town(tower, player, named, action, gm, client);
                        return;
                    }
                    // !tower 2-7, !tower 2 7, !tower 7: a place the short way
                    if (text.Length > 0 && char.IsDigit(text[0]))
                    {
                        Visit(tower, player, text, gm, client);
                        return;
                    }
                    Join(tower, player, gm, client);
                    return;
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("TowerCommand: " + exc);
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
        }
    }

    // !tower while they are in it already, or on the way: that they are, where, and what comes next
    private static void Here(TowerManager tower, PlayerController player, GameMessage gm, GameClient client)
    {
        var area = tower.AreaOf(player);
        if (area == null)
        {
            foreach (var a in tower.Areas)
            {
                if (!a.Waits(player)) continue;
                client.SendReply(gm, Localization.MSG_TOWER_ON_THE_WAY, TowerWords.Floor(a.Step), TowerWords.Part(a.Step), a.Definition != null ? a.Definition.Name : "");
                return;
            }
            Info(tower, player, gm, client);
            return;
        }

        var def = area.Definition;
        var boss = def != null ? def.Boss.Name : "";
        var rushing = tower.Rush != null && area == tower.RushArea;
        string more;
        if (player.towerHandler.InBossFight)
            more = string.Format(Localization.MSG_TOWER_HERE_FIGHT, boss);
        else if (tower.Phase == TowerManager.TowerPhase.Countdown && tower.JoinsFight(area))
            more = string.Format(Localization.MSG_TOWER_HERE_COUNTDOWN, boss, UnityEngine.Mathf.Max(1, UnityEngine.Mathf.CeilToInt(tower.PhaseSecondsLeft)));
        else if (rushing)
            more = Localization.MSG_TOWER_HERE_RUSH;
        else
            more = string.Format(Localization.MSG_TOWER_HERE_QUESTS, tower.QuestText());
        client.SendReply(gm, Localization.MSG_TOWER_HERE, TowerWords.Floor(area.Step), TowerWords.Part(area.Step), def != null ? def.Name : "", more);
    }

    // the end of !tower info: where this player is in it, or how to get in
    private static string InfoWhere(TowerManager tower, PlayerController player)
    {
        if (player && player.towerHandler != null)
        {
            if (player.towerHandler.InTown)
                return string.Format(Localization.MSG_TOWER_INFO_YOU_TOWN, player.towerHandler.Town.Town?.Name ?? "");
            var area = tower.AreaOf(player);
            if (area != null) return string.Format(Localization.MSG_TOWER_INFO_YOU, TowerWords.Floor(area.Step), TowerWords.Part(area.Step));
            foreach (var a in tower.Areas) if (a.Waits(player)) return Localization.MSG_TOWER_INFO_YOU_WAY;
        }
        return Localization.MSG_TOWER_INFO_ENTER;
    }

    // what keeps a player out of the tower (TowerHandler.CanEnter), by name: the line that listed everything left
    // people guessing which it was
    private static string CannotJoin(PlayerController player)
    {
        if (!player) return Localization.MSG_TOWER_CANNOT_JOIN;
        if (player.InRavebridge) return Localization.MSG_TOWER_CANNOT_JOIN_RAVEBRIDGE;
        if (player.dungeonHandler.InDungeon) return Localization.MSG_TOWER_CANNOT_JOIN_DUNGEON;
        if (player.raidHandler.InRaid) return Localization.MSG_TOWER_CANNOT_JOIN_RAID;
        if (player.duelHandler.InDuel) return Localization.MSG_TOWER_CANNOT_JOIN_DUEL;
        if (player.arenaHandler.InArena) return Localization.MSG_TOWER_CANNOT_JOIN_ARENA;
        if (player.Stats.IsDead) return Localization.MSG_TOWER_CANNOT_JOIN_DEAD;
        return Localization.MSG_TOWER_CANNOT_JOIN;
    }

    private static void Join(TowerManager tower, PlayerController player, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        var floor = Tower.Get(tower.StreamFloor);
        var result = tower.Join(player);
        switch (result)
        {
            case TowerManager.JoinResult.Joined:
            case TowerManager.JoinResult.Elsewhere:
                // the part they are on now, or on their way to
                var at = tower.AreaOf(player);
                var here = at != null ? at.Step : tower.StreamFloor;
                foreach (var a in tower.Areas) if (at == null && a.Waits(player)) here = a.Step;
                var current = Tower.Get(here);
                // a character far below the floor: said, with the way out (levels are only brought down to a floor,
                // never up to it)
                var warning = Warning(player, current);
                if (result == TowerManager.JoinResult.Elsewhere)
                    // no place for the climb's part (potato mode keeps one part open; or the group trains on a
                    // cleared part while two more are open): to where the group trains
                    client.SendReply(gm, Localization.MSG_TOWER_JOINED_TRAINING + warning, TowerWords.Floor(here), TowerWords.Part(here), current != null ? current.Name : "", TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor));
                else if (tower.Phase != TowerManager.TowerPhase.Countdown && tower.Rush != null && tower.RushArea != null && here == tower.RushArea.Step)
                    // with the boss rush: the boss that is up
                    client.SendReply(gm, Localization.MSG_TOWER_RUSH_JOINED + warning, TowerWords.Floor(here), TowerWords.Part(here), current != null ? current.Boss.Name : "");
                else if (tower.Phase == TowerManager.TowerPhase.Countdown)
                    client.SendReply(gm, Localization.MSG_TOWER_JOINED_ATTEMPT + warning, TowerWords.Floor(here), TowerWords.Part(here), ((int)tower.PhaseSecondsLeft).ToString(CultureInfo.InvariantCulture));
                else
                    client.SendReply(gm, Localization.MSG_TOWER_JOINED + warning, TowerWords.Floor(here), TowerWords.Part(here), current != null ? current.Name : "", Tower.SyncLevel(here), tower.QuestText());
                return;
            case TowerManager.JoinResult.Loading:
                client.SendReply(gm, Localization.MSG_TOWER_LOADING, TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor), floor != null ? floor.Name : "");
                return;
            case TowerManager.JoinResult.ToTown:
                client.SendReply(gm, Localization.MSG_TOWER_TOWN_ARRIVED, tower.CurrentTown != null ? tower.CurrentTown.Name : "", TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor));
                return;
            case TowerManager.JoinResult.AlreadyIn:
                Here(tower, player, gm, client);
                return;
            case TowerManager.JoinResult.FightUnderWay:
                client.SendReply(gm, Localization.MSG_TOWER_FIGHT_UNDER_WAY, UnityEngine.Mathf.Max(1, UnityEngine.Mathf.CeilToInt(tower.PhaseSecondsLeft / 60f)).ToString(CultureInfo.InvariantCulture));
                return;
            case TowerManager.JoinResult.Busy:
                client.SendReply(gm, CannotJoin(player));
                return;
            default:
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
        }
    }

    // a character far below a part: said, with the way out
    private static string Warning(PlayerController player, TowerFloorDefinition part) =>
        part != null && player && player.Stats != null && player.Stats.CombatLevel < part.Level * 0.6f
            ? string.Format(Localization.MSG_TOWER_JOIN_WARNING, part.Level, player.Stats.CombatLevel) : "";

    private static void Town(TowerManager tower, PlayerController player, RavenNest.Combat.TowerTownDefinition wanted, string asked, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        if (wanted == null && !string.IsNullOrEmpty(asked))
        {
            client.SendReply(gm, Localization.MSG_TOWER_TOWN_UNKNOWN, asked, TownNames(tower));
            return;
        }

        var open = tower.CurrentTown;
        var result = tower.JoinTownByChoice(player, wanted);
        var town = wanted ?? tower.CurrentTown;
        switch (result)
        {
            case TowerManager.TownJoinResult.Locked:
                // the town of a floor further up: the floor below it has to be cleared first
                client.SendReply(gm, Localization.MSG_TOWER_TOWN_LOCKED, wanted.Name, Math.Max(1, wanted.Band - 1));
                return;
            case TowerManager.TownJoinResult.OtherOpen:
                client.SendReply(gm, Localization.MSG_TOWER_TOWN_OTHER_OPEN, open != null ? open.Name : "", wanted != null ? wanted.Name : "", wanted != null ? wanted.Key : "");
                return;
            case TowerManager.TownJoinResult.Joined:
            case TowerManager.TownJoinResult.Loading:
                client.SendReply(gm, Localization.MSG_TOWER_TOWN_JOINED, town.Name, People(town));
                return;
            case TowerManager.TownJoinResult.AlreadyIn:
                client.SendReply(gm, Localization.MSG_TOWER_TOWN_HERE, town.Name, People(town));
                return;
            case TowerManager.TownJoinResult.NoTown:
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
            default:
                client.SendReply(gm, player.towerHandler != null && player.towerHandler.InBossFight ? Localization.MSG_TOWER_TOWN_FIGHTING : CannotJoin(player));
                return;
        }
    }

    /// <summary>
    ///     !tower rest, and !rest or !onsen in the tower: to the town's resting place (into the town first from a floor),
    ///     rested as in the Onsen.
    /// </summary>
    internal static void Rest(TowerManager tower, PlayerController player, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        var handler = player.towerHandler;
        var town = tower.CurrentTown;
        if (handler != null && handler.InTown)
        {
            switch (handler.StartResting())
            {
                case TowerHandler.RestResult.Resting:
                    client.SendReply(gm, Localization.MSG_TOWER_REST, town != null ? town.Name : "");
                    return;
                case TowerHandler.RestResult.AlreadyResting:
                    client.SendReply(gm, Localization.MSG_TOWER_REST_ALREADY);
                    return;
                default:
                    client.SendReply(gm, Localization.MSG_TOWER_REST_FULL);
                    return;
            }
        }

        switch (tower.JoinTownByChoice(player))
        {
            case TowerManager.TownJoinResult.Joined:
            case TowerManager.TownJoinResult.Loading:
                if (handler != null)
                {
                    // into the town (now, or once it has loaded), then to the resting place
                    if (handler.InTown) handler.StartResting();
                    else handler.RestOnArrival = true;
                }
                client.SendReply(gm, Localization.MSG_TOWER_REST, town != null ? town.Name : "");
                return;
            case TowerManager.TownJoinResult.NoTown:
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
            default:
                client.SendReply(gm, handler != null && handler.InBossFight ? Localization.MSG_TOWER_TOWN_FIGHTING : CannotJoin(player));
                return;
        }
    }

    /// <summary>The towns the stream has reached, for chat: "Mossgate (!tower town mossgate), Rimeholt (...)".</summary>
    private static string TownNames(TowerManager tower)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach (var t in RavenNest.Combat.Tower.Towns) if (tower.TownUnlocked(t)) parts.Add(t.Name + " (!tower town " + t.Key + ")");
        return string.Join(", ", parts);
    }

    /// <summary>"Warden Elm (!tower talk elm), Bramble (!tower talk bramble), ..."</summary>
    private static string People(TowerTownDefinition town)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach (var n in town.People) parts.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_TOWN_PERSON, n.Name, n.Role, n.Key));
        return string.Join(", ", parts);
    }

    private async void Talk(PlayerController player, string who, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }
        var tower = TowerManager.Instance;
        var town = TowerTown.Loaded;
        if (!tower || player.towerHandler == null || !player.towerHandler.InTown || !town || town.Town == null)
        {
            client.SendReply(gm, Localization.MSG_TOWER_TALK_NOT_IN_TOWN, tower ? tower.CurrentTown?.Name ?? "" : "");
            return;
        }

        var definition = town.Town;
        TowerNpc npc = null;
        if (!string.IsNullOrEmpty(who))
        {
            foreach (var n in definition.People)
                if (string.Equals(n.Key, who, StringComparison.OrdinalIgnoreCase) || n.Name.IndexOf(who, StringComparison.OrdinalIgnoreCase) >= 0) { npc = n; break; }
        }
        if (npc == null)
        {
            client.SendReply(gm, Localization.MSG_TOWER_TALK_WHO, definition.Name, People(definition));
            return;
        }

        try
        {
            await QuestChat.TalkAsync(Game, player, npc, gm, client);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("TowerCommand.Talk: " + exc);
            client.SendReply(gm, Localization.MSG_QUEST_FAILED);
        }
    }

    private static void Leave(TowerManager tower, PlayerController player, GameMessage gm, GameClient client)
    {
        if (!player || player.towerHandler == null || !player.towerHandler.InTower)
        {
            // waiting to be let in (the floor loading, the opening cutscene): taken back
            if (player && tower.CancelWaiting(player)) client.SendReply(gm, Localization.MSG_TOWER_LEFT_WAITING);
            else client.SendReply(gm, Localization.MSG_TOWER_NOT_IN);
            return;
        }
        tower.Leave(player);
        tower.LeftByThemselves(player);
        client.SendReply(gm, tower.AutoJoins(player) ? Localization.MSG_TOWER_LEFT + " " + Localization.MSG_TOWER_LEFT_AUTO : Localization.MSG_TOWER_LEFT);
    }

    /// <summary>
    ///     !tower auto on|off|status (and !auto tower): the character goes into the tower by itself whenever anyone in
    ///     the stream climbs. The server keeps it with the character, for every stream. Free.
    /// </summary>
    private static async void Auto(TowerManager tower, PlayerController player, string arg, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }
        var a = (arg ?? "").Trim().ToLowerInvariant();
        bool? on = a == "" || a == "on" || a == "start" || a == "true" ? true
            : a == "off" || a == "stop" || a == "cancel" || a == "false" ? false
            : (bool?)null;
        if (on == null)
        {
            // status, or anything else: where it stands
            client.SendReply(gm, tower.AutoJoins(player) ? Localization.MSG_TOWER_AUTO_STATUS_ON : Localization.MSG_TOWER_AUTO_STATUS_OFF);
            return;
        }
        try
        {
            if (!await tower.SetAutoJoinAsync(player, on.Value))
            {
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
            }
            client.SendReply(gm, on.Value ? Localization.MSG_TOWER_AUTO_ON : Localization.MSG_TOWER_AUTO_OFF);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("TowerCommand.Auto: " + exc);
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
        }
    }

    /// <summary>!tower skill: the combat skill trained in the tower, shown, set or cleared (kept by the server).</summary>
    private static async void TowerSkill(TowerManager tower, PlayerController player, string arg, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }
        var a = (arg ?? "").Trim().ToLowerInvariant();
        if (a == "")
        {
            if (player.TowerSkill.HasValue) client.SendReply(gm, Localization.MSG_TOWER_SKILL_CURRENT, SkillWord(player.TowerSkill.Value));
            else client.SendReply(gm, Localization.MSG_TOWER_SKILL_NOT_SET);
            return;
        }
        var clear = a == "clear" || a == "reset" || a == "none" || a == "off" || a == "remove";
        var skill = clear ? RavenNest.Models.Skill.None : SkillUtilities.ParseSkill(a);
        if (!clear && !skill.IsCombatSkill())
        {
            client.SendReply(gm, Localization.MSG_TOWER_SKILL_NOT_FOUND, arg);
            return;
        }
        try
        {
            if (!await tower.SetTowerSkillAsync(player, clear ? (RavenNest.Models.Skill?)null : skill))
            {
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
            }
            if (clear) client.SendReply(gm, Localization.MSG_TOWER_SKILL_RESET);
            else client.SendReply(gm, Localization.MSG_TOWER_SKILL_SET, SkillWord(skill));
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("TowerCommand.TowerSkill: " + exc);
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
        }
    }

    // Health and Melee are "all" (attack, defense and strength), as !dungeon skill says them
    private static string SkillWord(RavenNest.Models.Skill skill) =>
        skill == RavenNest.Models.Skill.Health || skill == RavenNest.Models.Skill.Melee ? Localization.UI_SKILL_ALL : Localization.SkillName(skill);

    /// <summary>!tower scroll: a Tower Boss Scroll calls every beaten boss that is away back at once, from anywhere.</summary>
    private static async void Scroll(TowerManager tower, PlayerController player, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }
        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        try
        {
            var (result, _) = await tower.ReadScrollAsync(player);
            switch (result)
            {
                case TowerManager.ScrollResult.Called:
                    return; // announced to everyone
                case TowerManager.ScrollResult.NoScroll:
                    client.SendReply(gm, Localization.MSG_TOWER_SCROLL_NONE);
                    return;
                case TowerManager.ScrollResult.AlreadyBack:
                    client.SendReply(gm, Localization.MSG_TOWER_SCROLL_BACK);
                    return;
                case TowerManager.ScrollResult.NotBeaten:
                    client.SendReply(gm, Localization.MSG_TOWER_SCROLL_NOT_BEATEN);
                    return;
                default:
                    client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                    return;
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("TowerCommand.Scroll: " + exc);
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
        }
    }

    /// <summary>
    ///     !tower records: the stream's fastest kills, a few of its bosses; !tower records 1-10 (or the part the player
    ///     is on, !tower record here): one boss, the stream's time beside the world's.
    /// </summary>
    private async void Records(TowerManager tower, PlayerController player, string arg, GameMessage gm, GameClient client)
    {
        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        var step = 0;
        if (arg == "here" || arg == "this")
        {
            var on = player ? tower.AreaOf(player) : null;
            step = on != null ? on.Step : tower.StreamFloor;
        }
        else if (!string.IsNullOrEmpty(arg) && !TryPlace(tower, player, arg, gm, client, out step)) return;
        try
        {
            var records = await Game.RavenNest.Tower.RecordsAsync(step);
            if (records == null)
            {
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
            }
            if (step > 0)
            {
                var def = Tower.Get(step);
                var r = records.Length > 0 ? records[0] : null;
                var mine = r != null && r.StreamSeconds > 0
                    ? string.Format(Localization.MSG_TOWER_RECORD_OURS, TowerRepeat.Time(r.StreamSeconds), r.StreamPlayers)
                    : Localization.MSG_TOWER_RECORD_OURS_NONE;
                var world = r != null && r.WorldSeconds > 0
                    ? string.Format(Localization.MSG_TOWER_RECORD_THEIRS, TowerRepeat.Time(r.WorldSeconds), r.WorldBy ?? "?", r.WorldPlayers)
                    : Localization.MSG_TOWER_RECORD_THEIRS_NONE;
                client.SendReply(gm, Localization.MSG_TOWER_RECORD_ONE, def != null ? def.Boss.Name : "", Tower.Short(step), mine, world, r != null ? r.StreamKills : 0);
                return;
            }
            // the floor bosses first, then the fastest of the rest, as many as chat takes
            var timed = new System.Collections.Generic.List<RavenNest.Models.TowerRecord>();
            foreach (var r in records) if (r.StreamSeconds > 0) timed.Add(r);
            if (timed.Count == 0)
            {
                client.SendReply(gm, Localization.MSG_TOWER_RECORDS_NONE);
                return;
            }
            timed.Sort((x, y) =>
            {
                var bx = Tower.IsFloorBoss(x.Floor) ? 0 : 1;
                var by = Tower.IsFloorBoss(y.Floor) ? 0 : 1;
                return bx != by ? bx.CompareTo(by) : y.Floor.CompareTo(x.Floor);
            });
            var parts = new System.Collections.Generic.List<string>();
            foreach (var r in timed)
            {
                var def = Tower.Get(r.Floor);
                if (def == null) continue;
                parts.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_TOWER_RECORD_ENTRY, TowerManager.ShortName(def.Boss.Name), Tower.Short(r.Floor), TowerRepeat.Time(r.StreamSeconds),
                    r.WorldSeconds > 0 && r.WorldSeconds >= r.StreamSeconds ? Localization.UI_TOWER_RECORD_WORLD_MARK : ""));
                if (parts.Count >= 6) break;
            }
            client.SendReply(gm, Localization.MSG_TOWER_RECORDS, string.Join(", ", parts));
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("TowerCommand.Records: " + exc);
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
        }
    }

    /// <param name="now">
    ///     !tower boss now: the countdown is skipped. Only the streamer or a moderator; for them !tower boss typed
    ///     again while it counts does the same. A viewer's is refused, the countdown goes on.
    /// </param>
    private static void Boss(TowerManager tower, PlayerController player, bool canForce, bool now, GameMessage gm, GameClient client)
    {
        var floor = Tower.Get(tower.StreamFloor);
        if (tower.Phase == TowerManager.TowerPhase.Countdown && (now || canForce))
        {
            if (!canForce) client.SendReply(gm, Localization.MSG_TOWER_BOSS_NOW_DENIED, ((int)tower.PhaseSecondsLeft).ToString(CultureInfo.InvariantCulture));
            // the fight's start is announced; false: the guardian's intro already plays, a moment
            else if (!tower.StartBossNow()) client.SendReply(gm, Localization.MSG_TOWER_BOSS_UNDER_WAY);
            return;
        }
        // a viewer's !tower boss now with no countdown yet: their voice for the fight, as !tower boss (it was refused,
        // and what they asked for was lost); only the countdown itself is the streamer's to cut short
        if (now && !canForce) now = false;
        // the part it is fought on: the caller's when its boss is a beaten one, else the climb's
        var at = tower.BossArea(player);
        var bossStep = at != null ? at.Step : tower.StreamFloor;
        switch (tower.CallBoss(player, canForce, out var needed))
        {
            case TowerManager.BossCallResult.Started:
                // the countdown is announced; with "now" it is cut short at once
                if (now) tower.StartBossNow();
                return;
            case TowerManager.BossCallResult.Voted:
                // the first voice is announced to everyone (the vote opened); a later one gets where it stands
                if (!tower.VoteJustOpened) client.SendReply(gm, Localization.MSG_TOWER_BOSS_VOTE, TowerWords.BossKind(bossStep), TowerWords.Floor(bossStep), TowerWords.Part(bossStep), needed, tower.VoteSecondsLeft("boss"));
                return;
            case TowerManager.BossCallResult.NotBack:
                var back = tower.BossBackIn(bossStep);
                var beaten = Tower.Get(bossStep);
                if (back < 0) client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                else client.SendReply(gm, Localization.MSG_TOWER_BOSS_NOT_BACK, beaten != null ? beaten.Boss.Name : "", TowerRepeat.Wait(back));
                return;
            case TowerManager.BossCallResult.NotOpen:
                if (tower.AllCleared) client.SendReply(gm, Localization.MSG_TOWER_ALL_CLEARED);
                else client.SendReply(gm, Localization.MSG_TOWER_BOSS_LOCKED, TowerWords.BossKind(tower.StreamFloor), TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor), tower.QuestText());
                return;
            case TowerManager.BossCallResult.UnderWay:
                client.SendReply(gm, Localization.MSG_TOWER_BOSS_UNDER_WAY);
                return;
            case TowerManager.BossCallResult.Regrouping:
                client.SendReply(gm, Localization.MSG_TOWER_BOSS_REGROUPING, ((int)tower.RetrySecondsLeft).ToString(CultureInfo.InvariantCulture));
                return;
            case TowerManager.BossCallResult.NotInTower:
                client.SendReply(gm, Localization.MSG_TOWER_BOSS_ENTER_FIRST);
                return;
            case TowerManager.BossCallResult.Rushing:
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_REFUSES);
                return;
            default:
                // nobody on the climb's part: on a cleared part to train, in the town between parts, or not in the tower
                if (tower.FightingPlayers().Count > 0) client.SendReply(gm, Localization.MSG_TOWER_BOSS_ELSEWHERE, TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor));
                else if (tower.TownPlayers().Count > 0) client.SendReply(gm, Localization.MSG_TOWER_BOSS_IN_TOWN, tower.CurrentTown != null ? tower.CurrentTown.Name : "the town", TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor));
                else client.SendReply(gm, Localization.MSG_TOWER_BOSS_NOBODY, TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor), floor != null ? floor.Boss.Name : "");
                return;
        }
    }

    private static void Climb(TowerManager tower, PlayerController player, bool canForce, GameMessage gm, GameClient client)
    {
        var floor = Tower.Get(tower.StreamFloor);
        var town = tower.CurrentTown;
        switch (tower.Climb(player, canForce, out var needed))
        {
            case TowerManager.ClimbResult.Climbing:
                client.SendReply(gm, Localization.MSG_TOWER_CLIMB_STARTED, town != null ? town.Name : "", TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor), floor != null ? floor.Name : "");
                return;
            case TowerManager.ClimbResult.Voted:
                if (!tower.VoteJustOpened) client.SendReply(gm, Localization.MSG_TOWER_CLIMB_VOTE, TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor), needed, tower.VoteSecondsLeft("climb"));
                return;
            case TowerManager.ClimbResult.NotInTower:
                client.SendReply(gm, Localization.MSG_TOWER_ENTER_TO_VOTE);
                return;
            case TowerManager.ClimbResult.NobodyInTown:
                client.SendReply(gm, Localization.MSG_TOWER_CLIMB_NOBODY, TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor));
                return;
            case TowerManager.ClimbResult.FightUnderWay:
                client.SendReply(gm, Localization.MSG_TOWER_FIGHT_UNDER_WAY, UnityEngine.Mathf.Max(1, UnityEngine.Mathf.CeilToInt(tower.PhaseSecondsLeft / 60f)).ToString(CultureInfo.InvariantCulture));
                return;
            case TowerManager.ClimbResult.Rushing:
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_REFUSES);
                return;
            default:
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
        }
    }

    /// <summary>
    ///     !tower rush: the beaten bosses one after another (TowerManager.Rush). Alone it is 3-1 up to the highest beaten
    ///     part (all of them before 3-1 is beaten), and it counts for a rush vote that is open; with a rush on it takes
    ///     the player to it. stop ends it (a majority of viewers, or the streamer or a moderator), skip leaves out the
    ///     boss it is on (the streamer or a moderator), info says where it stands.
    /// </summary>
    private static void Rush(TowerManager tower, PlayerController player, string arg, bool canForce, GameMessage gm, GameClient client)
    {
        var a = (arg ?? "").Trim().ToLowerInvariant();
        switch (a)
        {
            case "stop":
            case "end":
            case "cancel":
            case "off":
            case "quit":
                switch (tower.StopRush(player, canForce, out var stopNeeded))
                {
                    case TowerManager.RushStopResult.Voted:
                        if (!tower.VoteJustOpened) client.SendReply(gm, Localization.MSG_TOWER_RUSH_STOP_VOTE, stopNeeded, tower.VoteSecondsLeft(TowerManager.RushStopVote));
                        return;
                    case TowerManager.RushStopResult.NotRushing:
                        client.SendReply(gm, Localization.MSG_TOWER_RUSH_NOT_ON);
                        return;
                    case TowerManager.RushStopResult.NotInTower:
                        client.SendReply(gm, Localization.MSG_TOWER_ENTER_TO_VOTE);
                        return;
                    default:
                        // said to everyone
                        return;
                }
            case "skip":
            case "next":
                if (!canForce) client.SendReply(gm, Localization.MSG_TOWER_RUSH_SKIP_DENIED);
                else if (!tower.SkipRushBoss(out _)) client.SendReply(gm, Localization.MSG_TOWER_RUSH_NOT_ON);
                return;
            case "info":
            case "status":
            case "time":
                RushInfo(tower, gm, client);
                return;
        }

        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        if (tower.Rush != null)
        {
            // one is on: !tower rush takes the player to it, as !tower does
            if (player && tower.AreaOf(player) != tower.RushArea && !(tower.RushArea != null && tower.RushArea.Waits(player))) Join(tower, player, gm, client);
            else client.SendReply(gm, Localization.MSG_TOWER_RUSH_ALREADY);
            return;
        }
        var highest = tower.HighestBeaten;
        if (highest < 1)
        {
            client.SendReply(gm, Localization.MSG_TOWER_RUSH_NOTHING_BEATEN);
            return;
        }
        if (!TowerRush.TryParseRange(a, highest, out var from, out var to))
        {
            client.SendReply(gm, Localization.MSG_TOWER_RUSH_BAD_RANGE, arg, TowerWords.Floor(highest), TowerWords.Part(highest));
            return;
        }
        switch (tower.StartRush(player, from, to, canForce, a.Length == 0, out var needed))
        {
            case TowerManager.RushResult.Started:
                // said to everyone
                return;
            case TowerManager.RushResult.Voted:
                if (!tower.VoteJustOpened) client.SendReply(gm, Localization.MSG_TOWER_RUSH_VOTE, needed, tower.RushVoteSecondsLeft());
                return;
            case TowerManager.RushResult.NotInTower:
                client.SendReply(gm, Localization.MSG_TOWER_ENTER_TO_VOTE);
                return;
            case TowerManager.RushResult.NothingBeaten:
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_NOTHING_BEATEN);
                return;
            case TowerManager.RushResult.NothingBack:
                var next = TowerRush.NextBack(from, to, tower.BossBackIn, out var seconds);
                var boss = Tower.Get(next);
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_NOTHING_BACK, TowerWords.Floor(from), TowerWords.Part(from), TowerWords.Floor(to), TowerWords.Part(to),
                    boss != null ? boss.Boss.Name : "-", TowerRepeat.Wait(seconds));
                return;
            case TowerManager.RushResult.UnderWay:
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_BUSY);
                return;
            case TowerManager.RushResult.Already:
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_ALREADY);
                return;
            case TowerManager.RushResult.Nobody:
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_NOBODY);
                return;
            default:
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
        }
    }

    // !tower rush info: where the rush is, or what !tower rush would fight
    private static void RushInfo(TowerManager tower, GameMessage gm, GameClient client)
    {
        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        var r = tower.Rush;
        if (r != null)
        {
            var step = r.Step > 0 && r.Stage != TowerManager.RushStage.Break ? r.Step : tower.RushNextStep();
            var def = Tower.Get(step);
            client.SendReply(gm, Localization.MSG_TOWER_RUSH_INFO, r.Index, r.Count, TowerWords.Floor(step), TowerWords.Part(step), def != null ? def.Boss.Name : "-",
                r.Wins, TowerRush.Duration(UnityEngine.Time.time - r.StartedAt), TowerManager.RushMinutes(tower.RushLeft()));
            return;
        }
        var highest = tower.HighestBeaten;
        if (highest < 1)
        {
            client.SendReply(gm, Localization.MSG_TOWER_RUSH_NOTHING_BEATEN);
            return;
        }
        var from = TowerRush.DefaultFrom(highest);
        var back = TowerRush.Back(from, highest, tower.BossBackIn);
        if (back.Count > 0)
        {
            client.SendReply(gm, Localization.MSG_TOWER_RUSH_INFO_NONE, back.Count, TowerWords.Floor(from), TowerWords.Part(from), TowerWords.Floor(highest), TowerWords.Part(highest), TowerManager.RushMinutes(back));
            return;
        }
        var next = TowerRush.NextBack(from, highest, tower.BossBackIn, out var seconds);
        var boss = Tower.Get(next);
        client.SendReply(gm, Localization.MSG_TOWER_RUSH_INFO_NONE_BACK, boss != null ? boss.Boss.Name : "-", TowerRepeat.Wait(seconds));
    }

    /// <summary>
    ///     !tower wait (or hold): five more minutes before the tower goes on by itself, once per timer; the streamer or a
    ///     moderator holds it until a boss or a climb by hand, and !tower wait off lets it go on (TowerManager.Auto).
    /// </summary>
    private static void Wait(TowerManager tower, PlayerController player, string arg, bool canForce, GameMessage gm, GameClient client)
    {
        var a = (arg ?? "").Trim().ToLowerInvariant();
        var release = a == "off" || a == "go" || a == "resume" || a == "release" || a == "stop" || a == "done";
        switch (tower.Wait(player, canForce, release, out _, out _))
        {
            case TowerManager.WaitResult.Added:
            case TowerManager.WaitResult.Held:
            case TowerManager.WaitResult.Released:
                // said to everyone
                return;
            case TowerManager.WaitResult.HeldAlready:
                client.SendReply(gm, Localization.MSG_TOWER_WAIT_HELD_ALREADY);
                return;
            case TowerManager.WaitResult.AlreadyUsed:
                client.SendReply(gm, Localization.MSG_TOWER_WAIT_USED);
                return;
            case TowerManager.WaitResult.Nothing:
                client.SendReply(gm, Localization.MSG_TOWER_WAIT_NOTHING);
                return;
            case TowerManager.WaitResult.Off:
                client.SendReply(gm, Localization.MSG_TOWER_WAIT_OFF);
                return;
            case TowerManager.WaitResult.NotInTower:
                client.SendReply(gm, Localization.MSG_TOWER_ENTER_TO_VOTE);
                return;
            case TowerManager.WaitResult.NotHeld:
                client.SendReply(gm, Localization.MSG_TOWER_WAIT_NOT_HELD);
                return;
            default:
                client.SendReply(gm, Localization.MSG_TOWER_WAIT_DENIED);
                return;
        }
    }

    private static void Close(TowerManager tower, PlayerController player, bool canForce, GameMessage gm, GameClient client)
    {
        switch (tower.Close(player, canForce, out var needed))
        {
            case TowerManager.CloseResult.Closed:
                client.SendReply(gm, Localization.MSG_TOWER_CLOSED, TowerWords.Floor(tower.StreamFloor), TowerWords.Part(tower.StreamFloor));
                return;
            case TowerManager.CloseResult.Voted:
                if (!tower.VoteJustOpened) client.SendReply(gm, Localization.MSG_TOWER_CLOSE_VOTE, needed, tower.VoteSecondsLeft("close"));
                return;
            case TowerManager.CloseResult.NotInTower:
                client.SendReply(gm, Localization.MSG_TOWER_ENTER_TO_VOTE);
                return;
            case TowerManager.CloseResult.FightUnderWay:
                client.SendReply(gm, Localization.MSG_TOWER_CLOSE_FIGHTING);
                return;
            default:
                client.SendReply(gm, Localization.MSG_TOWER_CLOSE_EMPTY);
                return;
        }
    }

    /// <summary>
    ///     A place as chat types it ("part 7", "floor 2", "floor 2 part 7", "2-7", "7") to the step of a part the stream
    ///     has reached; false after replying when it is none, does not exist or is not reached. A part alone is one of
    ///     the floor <paramref name="player"/> is on (the part or the town they are in), else of the stream's floor; a
    ///     floor alone is its latest part reached.
    /// </summary>
    private static bool TryPlace(TowerManager tower, PlayerController player, string arg, GameMessage gm, GameClient client, out int step)
    {
        step = 0;
        var streamFloor = TowerWords.Floor(tower.StreamFloor);
        var streamPart = TowerWords.Part(tower.StreamFloor);
        if (!Tower.TryParsePlace(arg, out var floorNumber, out var part))
        {
            client.SendReply(gm, Localization.MSG_TOWER_PLACE_UNKNOWN, arg);
            return false;
        }
        if (floorNumber == 0)
        {
            var on = player ? tower.AreaOf(player) : null;
            var town = player && player.towerHandler != null && player.towerHandler.InTown && TowerTown.Loaded ? TowerTown.Loaded.Town : null;
            floorNumber = on != null ? TowerWords.Floor(on.Step) : town != null ? town.Band : streamFloor;
        }
        if (Tower.FloorInfo(floorNumber) == null || part > Tower.PartsIn(floorNumber))
        {
            // further up than the tower goes for now is not said (no spoilers): it is just not reached
            var beyond = floorNumber > Tower.FloorCount;
            client.SendReply(gm, beyond ? Localization.MSG_TOWER_FLOOR_LOCKED : Localization.MSG_TOWER_PLACE_UNKNOWN,
                beyond ? new object[] { string.Format(Localization.UI_TOWER_FLOOR_ONLY, floorNumber), streamFloor, streamPart } : new object[] { arg });
            return false;
        }
        step = part == 0 ? Tower.LatestStep(floorNumber, tower.StreamFloor) : Tower.StepOf(floorNumber, part);
        if (step == 0 || step > tower.StreamFloor)
        {
            client.SendReply(gm, Localization.MSG_TOWER_FLOOR_LOCKED,
                part == 0 ? string.Format(Localization.UI_TOWER_FLOOR_ONLY, floorNumber) : string.Format(Localization.UI_TOWER_PLACE, floorNumber, part), streamFloor, streamPart);
            return false;
        }
        return true;
    }

    /// <summary>The parts that are open now, for chat: "floor 1, part 6 (the climb, !tower), floor 1, part 3 (!tower 1-3)".</summary>
    private static string OpenParts(TowerManager tower)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach (var a in tower.Areas)
        {
            if (a.Unloading || a.Closing) continue;
            parts.Add(string.Format(CultureInfo.InvariantCulture, tower.IsClimb(a) ? Localization.UI_TOWER_OPEN_CLIMB : Localization.UI_TOWER_OPEN_PART,
                TowerWords.Floor(a.Step), TowerWords.Part(a.Step), Tower.Short(a.Step)));
        }
        return string.Join(", ", parts);
    }

    /// <summary>
    ///     Only this player goes to a part the stream has cleared, to train there (the streamer's command does the same
    ///     as a viewer's). The climb's own part is !tower. When as many parts are open as fit, the reply names them and
    ///     the player stays where they are.
    /// </summary>
    private static void Visit(TowerManager tower, PlayerController player, string arg, GameMessage gm, GameClient client)
    {
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }
        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        if (!TryPlace(tower, player, arg, gm, client, out var step)) return;
        // the part the climb is on: the same as !tower
        if (step == tower.StreamFloor)
        {
            Join(tower, player, gm, client);
            return;
        }
        var def = Tower.Get(step);
        var f = TowerWords.Floor(step);
        var p = TowerWords.Part(step);
        var climbFloor = TowerWords.Floor(tower.StreamFloor);
        var climbPart = TowerWords.Part(tower.StreamFloor);
        switch (tower.Visit(player, step, out _))
        {
            case TowerManager.VisitResult.Joined:
                client.SendReply(gm, Localization.MSG_TOWER_TRIP + Warning(player, def), f, p, def.Name, Tower.SyncLevel(step), climbFloor, climbPart);
                return;
            case TowerManager.VisitResult.Loading:
                client.SendReply(gm, Localization.MSG_TOWER_TRIP_LOADING + Warning(player, def), f, p, def.Name, climbFloor, climbPart);
                return;
            case TowerManager.VisitResult.Here:
                client.SendReply(gm, Localization.MSG_TOWER_TRIP_HERE, f, p, def.Name, climbFloor, climbPart);
                return;
            case TowerManager.VisitResult.Full:
                if (tower.AreaLimit <= 1) client.SendReply(gm, Localization.MSG_TOWER_AREAS_FULL_POTATO, OpenParts(tower), Tower.Short(step));
                else client.SendReply(gm, Localization.MSG_TOWER_AREAS_FULL, tower.AreaLimit, OpenParts(tower));
                return;
            case TowerManager.VisitResult.Locked:
                client.SendReply(gm, Localization.MSG_TOWER_FLOOR_LOCKED, string.Format(Localization.UI_TOWER_PLACE, f, p), climbFloor, climbPart);
                return;
            case TowerManager.VisitResult.Busy:
                if (player.towerHandler != null && player.towerHandler.InBossFight) client.SendReply(gm, Localization.MSG_TOWER_TOWN_FIGHTING);
                else if (player.towerHandler != null && player.towerHandler.InTower) client.SendReply(gm, Localization.MSG_TOWER_FLOOR_BUSY);
                else client.SendReply(gm, CannotJoin(player));
                return;
            default:
                client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
                return;
        }
    }

    /// <summary>
    ///     !tower all part 7: the climbing group goes to a part the stream has reached (<paramref name="arg"/> as
    ///     <see cref="TryPlace"/> takes it), or with nothing back to the part the climb is on. The streamer or a
    ///     moderator at once, anyone else of the group by vote. Players who went to a cleared part by themselves stay
    ///     there (<see cref="TowerManager.OnOwnWay"/>).
    /// </summary>
    private static void MoveAll(TowerManager tower, PlayerController player, string arg, bool canForce, GameMessage gm, GameClient client)
    {
        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        var streamFloor = TowerWords.Floor(tower.StreamFloor);
        var streamPart = TowerWords.Part(tower.StreamFloor);
        var number = tower.StreamFloor;
        if (!string.IsNullOrEmpty(arg) && !TryPlace(tower, player, arg, gm, client, out number)) return;
        var def = Tower.Get(number);
        var f = TowerWords.Floor(number);
        var p = TowerWords.Part(number);
        switch (tower.RequestMove(player, number, canForce, out var needed))
        {
            case TowerManager.MoveResult.Voted:
                if (!tower.VoteJustOpened) client.SendReply(gm, Localization.MSG_TOWER_FLOOR_VOTE, f, p, def.Name, needed, tower.VoteSecondsLeft(TowerManager.PartVote(number)));
                return;
            case TowerManager.MoveResult.NotInTower:
                client.SendReply(gm, Localization.MSG_TOWER_ENTER_TO_VOTE);
                return;
            case TowerManager.MoveResult.OwnWay:
                var own = tower.AreaOf(player);
                client.SendReply(gm, Localization.MSG_TOWER_MOVE_OWN_WAY, TowerWords.Floor(own != null ? own.Step : number), TowerWords.Part(own != null ? own.Step : number));
                return;
            case TowerManager.MoveResult.Moved:
                if (number == tower.StreamFloor) client.SendReply(gm, Localization.MSG_TOWER_FLOOR_BACK, f, p, def.Name);
                else client.SendReply(gm, Localization.MSG_TOWER_FLOOR_TRAIN, f, p, def.Name, streamFloor, streamPart);
                return;
            case TowerManager.MoveResult.Same:
                client.SendReply(gm, Localization.MSG_TOWER_FLOOR_SAME, f, p, def.Name);
                return;
            case TowerManager.MoveResult.Nobody:
                client.SendReply(gm, Localization.MSG_TOWER_MOVE_NOBODY, number == tower.StreamFloor ? "" : Tower.Short(number));
                return;
            case TowerManager.MoveResult.Rushing:
                client.SendReply(gm, Localization.MSG_TOWER_RUSH_REFUSES);
                return;
            case TowerManager.MoveResult.Locked:
                client.SendReply(gm, Localization.MSG_TOWER_FLOOR_LOCKED, string.Format(Localization.UI_TOWER_PLACE, f, p), streamFloor, streamPart);
                return;
            default:
                client.SendReply(gm, Localization.MSG_TOWER_FLOOR_BUSY);
                return;
        }
    }

    /// <summary>
    ///     !tower map: the floor map (the tower panel's, which the streamer opens with its button) on screen for a
    ///     while, for viewers; at most once a minute.
    /// </summary>
    private static void Map(TowerManager tower, PlayerController player, GameMessage gm, GameClient client)
    {
        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        var wait = Shinobytes.UI.TowerHudView.MapWaitSeconds;
        if (wait > 0)
        {
            client.SendReply(gm, Localization.MSG_TOWER_MAP_WAIT, wait);
            return;
        }
        // the floor the player is on, else the stream's
        var on = player ? tower.AreaOf(player) : null;
        var floor = on != null ? TowerWords.Floor(on.Step) : TowerWords.Floor(tower.StreamFloor);
        if (!Shinobytes.UI.TowerHudView.ShowMapFor(floor, Shinobytes.UI.TowerHudView.MapChatSeconds))
        {
            // the panel is only up while someone is in the tower, and not under a raid's or a dungeon's camera
            if (Shinobytes.UI.TowerHudView.UnderEvent) client.SendReply(gm, Localization.MSG_TOWER_MAP_EVENT);
            else if (tower.FightingPlayers().Count + tower.TownPlayers().Count == 0) client.SendReply(gm, Localization.MSG_TOWER_MAP_EMPTY);
            else client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        var info = Tower.FloorInfo(floor);
        client.SendReply(gm, Localization.MSG_TOWER_MAP_SHOWN, floor, info != null ? info.Name : "", (int)Shinobytes.UI.TowerHudView.MapChatSeconds);
    }

    private static void Info(TowerManager tower, PlayerController player, GameMessage gm, GameClient client)
    {
        if (tower.State == null)
        {
            tower.RefreshState();
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        var floor = Tower.Get(tower.StreamFloor);
        if (floor == null)
        {
            client.SendReply(gm, Localization.MSG_TOWER_NOT_READY);
            return;
        }
        var kind = TowerWords.BossKind(floor.Number);
        var boss = tower.AllCleared ? Localization.MSG_TOWER_INFO_ALL_CLEARED
            : tower.State.BossOpen ? string.Format(Localization.MSG_TOWER_INFO_BOSS_OPEN, kind, floor.Boss.Name)
            : string.Format(Localization.MSG_TOWER_INFO_BOSS_LOCKED, kind, floor.Boss.Name);
        // the beaten bosses: how many are back to fight again, and the next one to come back
        var ready = 0;
        var next = int.MaxValue;
        var nextStep = 0;
        for (var s = 1; s <= Tower.TopFloor; s++)
        {
            var left = tower.BossBackIn(s);
            if (left == 0) ready++;
            else if (left > 0 && left < next) { next = left; nextStep = s; }
        }
        if (ready > 0 || nextStep > 0)
            boss += string.Format(Localization.MSG_TOWER_INFO_AGAIN, ready, nextStep > 0 ? string.Format(Localization.UI_TOWER_NEXT_BACK, Tower.Short(nextStep), TowerRepeat.Wait(next)) : "");
        // the parts players train on beside the climb, with how many are on each
        var open = new System.Collections.Generic.List<string>();
        foreach (var a in tower.Areas)
        {
            if (a.Unloading || a.Closing || tower.IsClimb(a)) continue;
            open.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_TOWER_OPEN_COUNT, TowerWords.Floor(a.Step), TowerWords.Part(a.Step), tower.CountOn(a)));
        }
        if (open.Count > 0) boss += string.Format(Localization.MSG_TOWER_INFO_OPEN, string.Join(", ", open));
        client.SendReply(gm, Localization.MSG_TOWER_INFO, floor.Floor, Tower.FloorCount, floor.Part, Tower.PartsIn(floor.Floor), floor.Name, floor.Level, Tower.SyncLevel(floor.Number), tower.QuestText(), boss, tower.AllPlayers().Count, InfoWhere(tower, player));
        Advice(floor.Number, gm, client);
    }

    /// <summary>
    ///     What the floor deals and what its monsters are weak to, with the asking player's own resistance to it: a
    ///     floor can be hard on players without it (floor 6's poison), and nothing said so (the owner, 2026-12-01).
    /// </summary>
    private static void Advice(int step, GameMessage gm, GameClient client)
    {
        var band = Tower.BandOf(step);
        if (band == null || band.Element == RavenNest.Combat.Element.Physical) return;
        var game = GameManager.Instance;
        var player = game && game.Players != null ? game.Players.GetPlayer(gm.Sender) : null;
        var sheet = player ? CombatRules.Sheet(player) : null;
        var own = sheet != null ? (int)System.Math.Round(sheet.Resistance[band.Element] * 100) : 0;
        var element = band.Element.ToString().ToLowerInvariant();
        var weak = band.WeakTo;
        if (weak != RavenNest.Combat.Element.Physical)
            client.SendReply(gm, Localization.MSG_TOWER_ADVICE, band.Number, band.Name, element, element, own, weak.ToString().ToLowerInvariant());
        else
            client.SendReply(gm, Localization.MSG_TOWER_ADVICE_PLAIN, band.Number, band.Name, element, element, own);
    }
}
