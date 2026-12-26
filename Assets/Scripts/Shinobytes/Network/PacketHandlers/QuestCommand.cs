using System;
using System.Collections.Generic;
using System.Globalization;
using RavenNest.Models;
using RavenNest.SDK.Endpoints;

/// <summary>
/// !quest: a player's personal quests (phases 1 and 3 of docs/quests-design.md). With nothing after it, the quests
/// taken with their progress, today's three offers and this week's quest, then the seasonal quest and the chain under
/// way; !quest accept 2 (or weekly, or seasonal) takes one, and !quest abandon 1 gives up a taken one. The chains:
/// !quest chains, !quest begin cat, !quest deliver, !quest answer 2, !quest abandon chain. Titles and achievements:
/// !quest title (also !title) and !quest achievements (also !achievements). Progress is counted on the server; in the
/// tavern the quest giver speaks too. !quest stream is the stream quest (phase 2): what it is, and start and stop for
/// the streamer and the moderators. The streamer's story lines (phase 5): !quest village shows the step, !quest give
/// brings its items to the village, !quest vote 2 votes on its choice when the streamer lets chat decide.
/// </summary>
public class QuestCommand : ChatBotCommandHandler<string>
{
    public QuestCommand(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(string arguments, GameMessage gm, GameClient client)
    {
        _ = QuestChat.HandleAsync(Game, PlayerManager, arguments, gm, client);
    }
}

/// <summary>What !quest says and does, for the new command and for older bots' quest_info.</summary>
public static class QuestChat
{
    public static async System.Threading.Tasks.Task HandleAsync(GameManager game, PlayerManager players, string arguments, GameMessage gm, GameClient client)
    {
        var parts = (arguments ?? "").Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        var sub = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";
        var argument = parts.Length > 1 ? parts[1].ToLowerInvariant() : "";

        // the stream quest is everyone's, playing or not
        // the Ravebridge event (the bots send !ravebridge and !rb as !quest ravebridge)
        if (sub == "ravebridge" || sub == "rb")
        {
            Ravebridge(game, players, argument, gm, client);
            return;
        }

        // hero mode's chat (the bots send !hero as !quest hero)
        if (sub == "hero")
        {
            Hero(game, players, argument, gm, client);
            return;
        }

        if (sub == "stream" || sub == "s")
        {
            await StreamAsync(game, argument, parts.Length > 2 ? parts[2] : "", gm, client);
            return;
        }

        // the streamer's story is the village's: anyone may look and vote
        if (sub == "vote")
        {
            if (!StoryLog.Voting) client.SendReply(gm, Localization.MSG_STORY_NO_VOTE);
            else if (!int.TryParse(argument, out var option) || !StoryLog.Vote(gm.Sender.Id != System.Guid.Empty ? gm.Sender.Id.ToString() : gm.Sender.PlatformId, option))
                client.SendReply(gm, Localization.MSG_STORY_VOTE_USAGE);
            return;
        }

        if (sub == "village" || sub == "story" || sub == "v")
        {
            await StoryLog.RefreshAsync(game);
            var story = StoryLog.ActiveStory;
            if (story == null) client.SendReply(gm, Localization.MSG_STORY_NONE);
            else client.SendReply(gm, Localization.MSG_STORY_INFO, StoryLog.Name(story.Key), story.Step + 1, story.Steps, StoryLog.Npc(story.Key), StoryLog.Line(story.Key, story.Step), StoryLog.Task(story));
            return;
        }

        var player = players.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        try
        {
            var api = game.RavenNest.Quests;
            switch (sub)
            {
                case "accept":
                case "take":
                case "start":
                    {
                        int slot;
                        if (argument == "all" || argument == "everything") { await AcceptAllAsync(game, player, gm, client); return; }
                        if (argument == "weekly" || argument == "w" || argument == "week") slot = -1;
                        else if (argument == "seasonal" || argument == "season" || argument == "halloween" || argument == "christmas") slot = -2;
                        else if (int.TryParse(argument, out var number) && number >= 1 && number <= 3) slot = number - 1;
                        else if (!string.IsNullOrEmpty(argument)) { await BeginChainAsync(game, player, argument, gm, client); return; }
                        else { client.SendReply(gm, Localization.MSG_QUEST_USAGE); return; }

                        var result = await api.AcceptAsync(player.Id, slot);
                        if (result == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
                        if (result.Ok)
                        {
                            client.SendReply(gm, Localization.MSG_QUEST_ACCEPTED, Text(result.Quest), Reward(result.Quest));
                            Say(game, player, Localization.UI_TAVERN_QUEST_ACCEPTED);
                        }
                        else client.SendReply(gm, ErrorText(result.Error));
                        return;
                    }

                case "chains":
                case "chain":
                case "stories":
                    await ChainsAsync(game, player, argument, gm, client);
                    return;

                case "begin":
                    await BeginChainAsync(game, player, argument, gm, client);
                    return;

                case "deliver":
                case "handin":
                    await DeliverAsync(game, player, gm, client);
                    return;

                case "give":
                case "donate":
                    await GiveAsync(game, player, gm, client);
                    return;

                case "answer":
                case "say":
                    await AnswerAsync(game, player, argument, gm, client);
                    return;

                case "abandon":
                case "drop":
                case "cancel":
                    {
                        var list = await api.GetAsync(player.Id);
                        if (argument == "chain" || argument == "story" || argument == "c")
                        {
                            if (list?.Chain == null) { client.SendReply(gm, Localization.MSG_QUEST_NO_CHAIN); return; }
                            var dropped = await api.AbandonAsync(player.Id, list.Chain.Id);
                            client.SendReply(gm, dropped != null && dropped.Ok ? Localization.MSG_QUEST_ABANDONED : Localization.MSG_QUEST_FAILED, ChainName(list.Chain.Key));
                            return;
                        }

                        var active = list?.Active ?? Array.Empty<RavenNest.Models.QuestInfo>();
                        if (!int.TryParse(argument, out var number) || number < 1 || number > active.Length)
                        {
                            client.SendReply(gm, Localization.MSG_QUEST_ABANDON_USAGE);
                            return;
                        }

                        var quest = active[number - 1];
                        var result = await api.AbandonAsync(player.Id, quest.Id);
                        client.SendReply(gm, result != null && result.Ok ? Localization.MSG_QUEST_ABANDONED : Localization.MSG_QUEST_FAILED, Text(quest));
                        return;
                    }

                case "title":
                case "titles":
                    await TitleAsync(game, player, argument, gm, client);
                    return;

                case "achievements":
                case "achievement":
                case "ach":
                    await AchievementsAsync(game, player, gm, client);
                    return;

                case "list":
                case "all":
                case "offers":
                    await List(game, player, gm, client, full: true);
                    return;

                default:
                    await List(game, player, gm, client, full: false);
                    return;
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("!quest failed: " + exc);
            client.SendReply(gm, Localization.MSG_QUEST_FAILED);
        }
    }

    /// <summary>
    /// !hero (7c of docs/hero-mode-design.md): with nothing after it, joins Ravebridge to fight beside the streamer's
    /// hero; heal heals the hero (properly for healers, a bandage for anyone else), taunt pulls enemies off the hero,
    /// cheer gives the hero a little more damage for a while, revive helps a downed hero back up in a wave run; start
    /// and end are the streamer's (start opens Ravebridge if needed and makes the streamer's character the hero).
    /// </summary>
    private static void Hero(GameManager game, PlayerManager players, string action, GameMessage gm, GameClient client)
    {
        var rb = game.Ravebridge;
        if (!rb) return;
        // the streamer starts and ends hero mode from chat
        if (action == "start" || action == "end" || action == "stop")
        {
            if (!gm.Sender.IsBroadcaster) { client.SendReply(gm, Localization.MSG_HERO_STREAMER_ONLY); return; }
            if (action != "start")
            {
                if (HeroController.Active) HeroController.End();
                return;
            }
            switch (HeroStart.Begin(game, false))
            {
                case HeroStart.Result.Started: client.SendReply(gm, Localization.MSG_HERO_STARTING); break;
                case HeroStart.Result.AlreadyHero: client.SendReply(gm, Localization.MSG_HERO_ALREADY); break;
                case HeroStart.Result.NoCharacter: client.SendReply(gm, Localization.MSG_HERO_NO_CHARACTER); break;
                default: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_CLOSED, RavebridgeManager.Unlocked ? Localization.MSG_RAVEBRIDGE_HOW_UNLOCKED : Localization.MSG_RAVEBRIDGE_LOCKED); break;
            }
            return;
        }

        var player = players.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        if (action == "" || action == "join" || action == "fight")
        {
            if (!rb.Active) { client.SendReply(gm, Localization.MSG_RAVEBRIDGE_CLOSED, RavebridgeManager.Unlocked ? Localization.MSG_RAVEBRIDGE_HOW_UNLOCKED : Localization.MSG_RAVEBRIDGE_LOCKED); return; }
            var joined = rb.Contains(player) ? RavebridgeManager.JoinResult.AlreadyThere : rb.Join(player);
            if (joined == RavebridgeManager.JoinResult.Joined || joined == RavebridgeManager.JoinResult.AlreadyThere)
            {
                if (HeroController.Active) rb.SetHelp(player, player.TrainingHealing ? RavebridgeManager.Help.Heal : RavebridgeManager.Help.Follow);
                client.SendReply(gm, HeroController.Active ? Localization.MSG_HERO_JOINED : Localization.MSG_RAVEBRIDGE_JOINED);
            }
            else client.SendReply(gm, joined == RavebridgeManager.JoinResult.Busy ? Localization.MSG_RAVEBRIDGE_BUSY : joined == RavebridgeManager.JoinResult.Dead ? Localization.MSG_RAVEBRIDGE_DEAD : Localization.MSG_RAVEBRIDGE_NOT_ACTIVE);
            return;
        }

        var hero = HeroController.Active;
        if (!hero || !hero.Player) { client.SendReply(gm, Localization.MSG_HERO_NONE); return; }
        if (hero.Player == player) { client.SendReply(gm, Localization.MSG_HERO_SELF); return; }
        if (!rb.Contains(player)) { client.SendReply(gm, Localization.MSG_HERO_JOIN_FIRST); return; }

        float wait;
        switch (action)
        {
            case "heal":
                switch (hero.ChatHeal(player, out wait, out var amount))
                {
                    case HeroController.ChatResult.Done: client.SendReply(gm, Localization.MSG_HERO_HEALED, hero.Player.Name, amount); break;
                    // no reply while it waits: with a big chat spamming it, those replies held back the bot's announcements
                    case HeroController.ChatResult.Cooldown: break;
                    default: client.SendReply(gm, Localization.MSG_HERO_HEALTHY, hero.Player.Name); break;
                }
                return;

            case "taunt":
                switch (hero.Taunt(player, out wait, out var count))
                {
                    case HeroController.ChatResult.Done: client.SendReply(gm, Localization.MSG_HERO_TAUNTED, count); break;
                    case HeroController.ChatResult.Cooldown: break;
                    case HeroController.ChatResult.TooFar: client.SendReply(gm, Localization.MSG_HERO_TOO_FAR, hero.Player.Name); break;
                    default: client.SendReply(gm, Localization.MSG_HERO_NOTHING_TO_TAUNT, hero.Player.Name); break;
                }
                return;

            case "cheer":
                if (hero.Cheer(player, out wait) == HeroController.ChatResult.Done) client.SendReply(gm, Localization.MSG_HERO_CHEERED, hero.Player.Name, UnityEngine.Mathf.RoundToInt((hero.CheerBonus - 1f) * 100f));
                return;

            case "1":
            case "2":
            case "3":
                // a boon vote between waves: no reply, the wave bar shows the votes
                WaveRun.Current?.VoteBoon(player, action[0] - '0');
                return;

            case "elite":
                _ = SendElite(game, player, hero, gm, client);
                return;

            case "revive":
            case "res":
            case "up":
                var run = WaveRun.Current;
                switch (run ? run.Vote(player) : WaveRun.VoteResult.NotDown)
                {
                    case WaveRun.VoteResult.Counted: client.SendReply(gm, Localization.MSG_WAVE_VOTED, run.Hero.Name, run.Votes, run.VotesNeeded); break;
                    case WaveRun.VoteResult.Already: client.SendReply(gm, Localization.MSG_WAVE_VOTED_ALREADY, run.Votes, run.VotesNeeded); break;
                    case WaveRun.VoteResult.Revived: break;
                    default: client.SendReply(gm, Localization.MSG_WAVE_NOBODY_DOWN); break;
                }
                return;
        }
        client.SendReply(gm, Localization.MSG_HERO_USAGE);
    }

    /// <summary>
    /// !hero elite: an elite enemy sent at the hero during a wave (two a wave, one per viewer), for coins: the price is
    /// told first, and the same command again within 30 s pays. As the regatta's meddling, the coins go on hold at once,
    /// the elite comes, then the server takes them; the game's coin amount is only ever the server's.
    /// </summary>
    private static async System.Threading.Tasks.Task SendElite(GameManager game, PlayerController player, HeroController hero, GameMessage gm, GameClient client)
    {
        var run = WaveRun.Current;
        var can = run ? run.CanSendElite(player.Name) : WaveRun.EliteResult.NotFighting;
        if (can != WaveRun.EliteResult.Sent) { RefuseElite(can, gm, client); return; }
        var confirm = UnityEngine.Mathf.RoundToInt(RegattaMeddling.ConfirmSeconds);
        if (!RegattaMeddling.Confirmed(player.Id, "hero-elite"))
        {
            client.SendReply(gm, Localization.MSG_HERO_ELITE_PRICE, ElitePrice, confirm);
            return;
        }
        if (player.SpendableCoins < ElitePrice) { client.SendReply(gm, Localization.MSG_HERO_ELITE_NO_COINS, ElitePrice); return; }
        var sent = run.SendElite(player.Name);
        if (sent != WaveRun.EliteResult.Sent) { RefuseElite(sent, gm, client); return; }
        // on hold until the server answers, so a second command cannot spend the same coins; the amount itself is the server's
        player.CoinsOnHold += ElitePrice;
        var taken = false;
        try
        {
            var left = await game.RavenNest.Quests.HeroSpendAsync(player.Id, ElitePrice);
            taken = left >= 0;
            if (taken && player) player.Resources.Coins = left;
        }
        catch (System.Exception exc)
        {
            Shinobytes.Debug.LogWarning("Hero mode could not take " + player.Name + "'s " + ElitePrice + " coins: " + exc.Message);
        }
        finally
        {
            if (player) player.CoinsOnHold = System.Math.Max(0, player.CoinsOnHold - ElitePrice);
        }
        if (!taken)
        {
            client.SendReply(gm, Localization.MSG_HERO_ELITE_FREE, hero && hero.Player ? hero.Player.Name : "?");
            return;
        }
        client.SendReply(gm, Localization.MSG_HERO_ELITE_SENT, hero && hero.Player ? hero.Player.Name : "?", ElitePrice);
    }

    private const long ElitePrice = 1500;

    private static void RefuseElite(WaveRun.EliteResult result, GameMessage gm, GameClient client)
    {
        switch (result)
        {
            case WaveRun.EliteResult.Enough: client.SendReply(gm, Localization.MSG_HERO_ELITE_ENOUGH); break;
            case WaveRun.EliteResult.Already: client.SendReply(gm, Localization.MSG_HERO_ELITE_ALREADY); break;
            default: client.SendReply(gm, Localization.MSG_HERO_ELITE_NOT_NOW); break;
        }
    }

    /// <summary>
    /// !ravebridge (phase 6b of docs/ravebridge-design.md): with nothing after it, joins the event if it is open, or
    /// says how it opens; leave goes back; start and end for the streamer and the moderators; follow and heal help
    /// the streamer's hero, stop goes back to the own training; revive gets a downed hero back up in a wave run;
    /// status says who is there.
    /// </summary>
    private static void Ravebridge(GameManager game, PlayerManager players, string action, GameMessage gm, GameClient client)
    {
        var rb = game.Ravebridge;
        if (!rb) return;
        var user = gm.Sender;
        var allowed = user.IsBroadcaster || user.IsModerator || user.IsGameModerator || user.IsGameAdministrator;
        switch (action)
        {
            case "start":
            case "open":
                if (!allowed) { client.SendReply(gm, Localization.MSG_RAVEBRIDGE_NO_PERMISSION); return; }
                switch (rb.Begin(false))
                {
                    case RavebridgeManager.StartResult.Locked: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_LOCKED); break;
                    case RavebridgeManager.StartResult.Busy: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_EVENT_BUSY); break;
                    case RavebridgeManager.StartResult.AlreadyActive: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_STATUS, rb.PlayerCount); break;
                }
                return;

            case "end":
            case "close":
                if (!allowed) { client.SendReply(gm, Localization.MSG_RAVEBRIDGE_NO_PERMISSION); return; }
                if (!rb.Active) { client.SendReply(gm, Localization.MSG_RAVEBRIDGE_NOT_ACTIVE); return; }
                rb.End();
                return;

            case "status":
            case "info":
                if (rb.Active) client.SendReply(gm, Localization.MSG_RAVEBRIDGE_STATUS, rb.PlayerCount);
                else client.SendReply(gm, Localization.MSG_RAVEBRIDGE_CLOSED, RavebridgeManager.Unlocked ? Localization.MSG_RAVEBRIDGE_HOW_UNLOCKED : Localization.MSG_RAVEBRIDGE_LOCKED);
                return;
        }

        var player = players.GetPlayer(user);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        switch (action)
        {
            case "leave":
            case "back":
                if (!rb.Contains(player)) { client.SendReply(gm, Localization.MSG_RAVEBRIDGE_NOT_THERE); return; }
                rb.Leave(player);
                client.SendReply(gm, Localization.MSG_RAVEBRIDGE_LEFT);
                return;

            case "revive":
            case "res":
            case "up":
                if (!rb.Contains(player)) { client.SendReply(gm, Localization.MSG_RAVEBRIDGE_NOT_THERE); return; }
                var run = WaveRun.Current;
                switch (run ? run.Vote(player) : WaveRun.VoteResult.NotDown)
                {
                    case WaveRun.VoteResult.Counted: client.SendReply(gm, Localization.MSG_WAVE_VOTED, run.Hero.Name, run.Votes, run.VotesNeeded); break;
                    case WaveRun.VoteResult.Already: client.SendReply(gm, Localization.MSG_WAVE_VOTED_ALREADY, run.Votes, run.VotesNeeded); break;
                    case WaveRun.VoteResult.Revived: break; // the game announces it
                    default: client.SendReply(gm, Localization.MSG_WAVE_NOBODY_DOWN); break;
                }
                return;

            case "follow":
            case "fight":
            case "heal":
            case "stop":
                if (!rb.Contains(player)) { client.SendReply(gm, Localization.MSG_RAVEBRIDGE_NOT_THERE); return; }
                var help = action == "heal" ? RavebridgeManager.Help.Heal : action == "stop" ? RavebridgeManager.Help.None : RavebridgeManager.Help.Follow;
                rb.SetHelp(player, help);
                client.SendReply(gm, help == RavebridgeManager.Help.Heal ? Localization.MSG_RAVEBRIDGE_HEAL : help == RavebridgeManager.Help.Follow ? Localization.MSG_RAVEBRIDGE_FOLLOW : Localization.MSG_RAVEBRIDGE_STOP);
                return;
        }

        // !ravebridge alone (or join): go along
        if (!rb.Active)
        {
            client.SendReply(gm, Localization.MSG_RAVEBRIDGE_CLOSED, RavebridgeManager.Unlocked ? Localization.MSG_RAVEBRIDGE_HOW_UNLOCKED : Localization.MSG_RAVEBRIDGE_LOCKED);
            return;
        }
        // the streamer's own character goes as the hero, played: never left on the island unplayed
        if (RavebridgeManager.IsStreamers(player))
        {
            client.SendReply(gm, RavebridgePlay.Begin(player) ? Localization.MSG_RAVEBRIDGE_JOINED : Localization.MSG_RAVEBRIDGE_BUSY);
            return;
        }
        switch (rb.Join(player))
        {
            case RavebridgeManager.JoinResult.Joined: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_JOINED); break;
            case RavebridgeManager.JoinResult.AlreadyThere: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_ALREADY); break;
            case RavebridgeManager.JoinResult.Busy: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_BUSY); break;
            case RavebridgeManager.JoinResult.Dead: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_DEAD); break;
            default: client.SendReply(gm, Localization.MSG_RAVEBRIDGE_NOT_ACTIVE); break;
        }
    }

    /// <summary>
    /// !quest stream: how the stream quest goes, or today's offers; !quest stream start 2 and !quest stream stop for
    /// the streamer and the moderators (the quest window does the same, see StreamQuestView).
    /// </summary>
    private static async System.Threading.Tasks.Task StreamAsync(GameManager game, string action, string argument, GameMessage gm, GameClient client)
    {
        try
        {
            var user = gm.Sender;
            var allowed = user.IsBroadcaster || user.IsModerator || user.IsGameModerator || user.IsGameAdministrator;
            switch (action)
            {
                case "start":
                case "begin":
                    {
                        if (!allowed) { client.SendReply(gm, Localization.MSG_STREAM_QUEST_NOT_ALLOWED); return; }
                        if (!int.TryParse(argument, out var number) || number < 1 || number > 3) { client.SendReply(gm, Localization.MSG_STREAM_QUEST_USAGE); return; }
                        var result = await StreamQuests.StartAsync(game, number - 1);
                        if (result == null) client.SendReply(gm, Localization.MSG_QUEST_FAILED);
                        else if (!result.Ok && result.Error == "running") client.SendReply(gm, Localization.MSG_STREAM_QUEST_RUNNING, StreamQuests.Text(result.Quest));
                        else if (!result.Ok && result.Error == "goal") client.SendReply(gm, Localization.UI_STREAM_QUEST_GOAL_RUNNING);
                        else if (!result.Ok) client.SendReply(gm, Localization.MSG_QUEST_FAILED);
                        // started: StreamQuests tells the whole chat
                        return;
                    }

                case "stop":
                case "end":
                    {
                        if (!allowed) { client.SendReply(gm, Localization.MSG_STREAM_QUEST_NOT_ALLOWED); return; }
                        var result = await StreamQuests.StopAsync(game);
                        if (result == null || (!result.Ok && result.Error != "none")) client.SendReply(gm, Localization.MSG_QUEST_FAILED);
                        else if (!result.Ok) client.SendReply(gm, Localization.MSG_STREAM_QUEST_NONE);
                        // stopped: the server's StreamQuestEnded tells the whole chat
                        return;
                    }

                case "":
                case "info":
                    break;

                default:
                    client.SendReply(gm, Localization.MSG_STREAM_QUEST_USAGE);
                    return;
            }

            await StreamQuests.RefreshAsync(game);
            var state = StreamQuests.Latest;
            if (state == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }

            var q = StreamQuests.Active;
            if (q == null)
            {
                // the streamer's own goal takes the stream quest's place
                await StreamerQuests.RefreshAsync(game);
                var goal = StreamerQuests.RunningGoal;
                if (goal != null)
                {
                    client.SendReply(gm, Localization.MSG_STREAMER_GOAL_INFO, StreamerQuests.Title(goal), StreamerQuests.Text(goal), Number(goal.Progress), Number(goal.Amount),
                        StreamQuests.MinutesLeft(new StreamQuestInfo { Ends = goal.Ends }), StreamerQuests.Reward(goal));
                    return;
                }
            }

            if (q != null)
            {
                client.SendReply(gm, Localization.MSG_STREAM_QUEST_INFO, StreamQuests.Text(q), Number(q.Progress), Number(q.Amount),
                    StreamQuests.MinutesLeft(q), q.Helpers, StreamQuests.Reward(q));
                return;
            }

            var offers = new List<string>();
            foreach (var o in state.Offers ?? Array.Empty<StreamQuestInfo>())
            {
                offers.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_STREAM_QUEST_OFFER_ENTRY, o.Slot + 1, StreamQuests.Text(o), o.Minutes));
            }
            client.SendReply(gm, Localization.MSG_STREAM_QUEST_OFFERS, offers.Count > 0 ? string.Join(", ", offers) : Localization.UI_QUEST_NO_OFFERS);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("!quest stream failed: " + exc);
            client.SendReply(gm, Localization.MSG_QUEST_FAILED);
        }
    }

    /// <summary>
    /// The quests taken, today's offers and the weekly quest, in one message; then the seasonal quest and the chain.
    /// A plain !quest on a chain is the chain's step alone: it is what a player says it for, and the whole list came
    /// with it as three more replies, its first saying "Your quests: none" (the user, 2026-11-04). !quest list has it all.
    /// </summary>
    private static async System.Threading.Tasks.Task List(GameManager game, PlayerController player, GameMessage gm, GameClient client, bool full)
    {
        var list = await game.RavenNest.Quests.GetAsync(player.Id);
        if (list == null)
        {
            client.SendReply(gm, Localization.MSG_QUEST_FAILED);
            return;
        }

        if (!full && list.Chain != null)
        {
            client.SendReply(gm, Localization.MSG_QUEST_CHAIN_STEP_MORE, ChainName(list.Chain.Key), list.Chain.Step + 1, list.Chain.Steps, Story(list.Chain.Key, list.Chain.Step), Task(list.Chain));
            Say(game, player, Story(list.Chain.Key, list.Chain.Step));
            return;
        }

        var active = new List<string>();
        if (list.Chain != null)
            active.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_ACTIVE_CHAIN_ENTRY, ChainName(list.Chain.Key), list.Chain.Step + 1, list.Chain.Steps));
        for (var i = 0; i < (list.Active?.Length ?? 0); ++i)
        {
            var q = list.Active[i];
            active.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_ACTIVE_ENTRY, i + 1, Text(q), Number(q.Progress), Number(q.Amount)));
        }

        var offers = new List<string>();
        foreach (var q in list.Offers ?? Array.Empty<RavenNest.Models.QuestInfo>())
        {
            offers.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_OFFER_ENTRY, q.Slot + 1, Text(q), Number(q.RewardCoins)));
        }

        var weekly = list.Weekly == null ? Localization.UI_QUEST_NONE
            : list.Weekly.State == 0 ? string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_WEEKLY_OFFER, Text(list.Weekly), Number(list.Weekly.RewardCoins))
            : list.Weekly.State == 1 ? string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_WEEKLY_ACTIVE, Text(list.Weekly), Number(list.Weekly.Progress), Number(list.Weekly.Amount))
            : list.Weekly.State == 2 ? Localization.UI_QUEST_WEEKLY_DONE
            : Localization.UI_QUEST_NONE;

        client.SendReply(gm, Localization.MSG_QUEST_LIST,
            active.Count > 0 ? string.Join(", ", active) : Localization.UI_QUEST_NONE,
            offers.Count > 0 ? string.Join(", ", offers) : Localization.UI_QUEST_NO_OFFERS,
            weekly,
            list.Streak);

        var seasonal = list.Seasonal;
        if (seasonal != null && seasonal.State == 0)
            client.SendReply(gm, Localization.MSG_QUEST_SEASONAL_OFFER, SeasonOf(seasonal), Text(seasonal), Reward(seasonal));
        else if (seasonal != null && seasonal.State == 1)
            client.SendReply(gm, Localization.MSG_QUEST_SEASONAL_ACTIVE, SeasonOf(seasonal), Text(seasonal), Number(seasonal.Progress), Number(seasonal.Amount));

        await StreamerQuestsAsync(game, player, gm, client);

        if (list.Chain != null)
        {
            client.SendReply(gm, Localization.MSG_QUEST_CHAIN_STEP, ChainName(list.Chain.Key), list.Chain.Step + 1, list.Chain.Steps, Story(list.Chain.Key, list.Chain.Step), Task(list.Chain));
            Say(game, player, Story(list.Chain.Key, list.Chain.Step));
            return;
        }

        Say(game, player, offers.Count > 0 ? Localization.UI_TAVERN_QUEST_OFFERS : Localization.UI_TAVERN_QUEST_REPLY);
    }

    /// <summary>The streamer's running quests, with this player's own progress on the bounties.</summary>
    private static async System.Threading.Tasks.Task StreamerQuestsAsync(GameManager game, PlayerController player, GameMessage gm, GameClient client)
    {
        StreamerQuestInfo[] quests;
        try { quests = await game.RavenNest.Quests.GetStreamerForAsync(player.Id); }
        catch { return; } // an older server
        if (quests == null || quests.Length == 0) return;

        var entries = new List<string>();
        foreach (var q in quests)
        {
            if (q.Kind == StreamerQuests.Goal)
                entries.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_STREAMER_QUEST_GOAL_ENTRY, StreamerQuests.Title(q), StreamerQuests.Text(q), Number(q.Progress), Number(q.Amount)));
            else if (q.YouClaimed)
                entries.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_STREAMER_QUEST_BOUNTY_DONE_ENTRY, StreamerQuests.Title(q)));
            else
                entries.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_STREAMER_QUEST_BOUNTY_ENTRY, StreamerQuests.Title(q), StreamerQuests.Text(q),
                    Number(q.YourProgress), Number(q.Amount), q.Winners - q.Claimed, q.Winners, StreamerQuests.Reward(q)));
        }
        client.SendReply(gm, Localization.MSG_QUEST_STREAMER, string.Join(" | ", entries));
    }

    // ---- Chains ----------------------------------------------------------------------------------------------

    /// <summary>How many chains one !quest chains message names: with more, the reply no longer fits a chat message.</summary>
    private const int ChainsPerPage = 8;

    /// <summary>
    /// !quest chains: the chain under way and the ones that can be begun now, eight to a message (!quest chains 2 has
    /// the next eight). The rest are counted, not listed: the finished ones, the tower towns' own (their people give
    /// them), the sequels still locked (state 6) and a seasonal one out of season. Every chain in one reply was three
    /// chat messages long once there were 27 of them (2026-11-20).
    /// </summary>
    private static async System.Threading.Tasks.Task ChainsAsync(GameManager game, PlayerController player, string argument, GameMessage gm, GameClient client)
    {
        var list = await game.RavenNest.Quests.GetAsync(player.Id);
        if (list?.Chains == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }

        var entries = new List<string>();
        int done = 0, town = 0, locked = 0, front = 0;
        foreach (var c in list.Chains)
        {
            if (c.State == 2) { done++; continue; }
            if (c.State == 1)
            {
                var step = string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAIN_ACTIVE, c.Step + 1, c.Steps);
                entries.Insert(0, string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAIN_ENTRY, c.Key, ChainName(c.Key), step));
                front++;
                continue;
            }
            if (c.State == 6) { locked++; continue; }
            if (c.State == 5) continue;
            if (!string.IsNullOrEmpty(c.Town)) { town++; continue; }
            var entry = string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAIN_ENTRY_SHORT, c.Key, ChainName(c.Key));
            // a festival's chain (only listed while its festival runs) comes first, after the one under way
            if (!string.IsNullOrEmpty(c.Event)) entries.Insert(front++, entry);
            else entries.Add(entry);
        }

        var pages = Math.Max(1, (entries.Count + ChainsPerPage - 1) / ChainsPerPage);
        var page = int.TryParse(argument, out var number) ? Math.Min(Math.Max(number, 1), pages) : 1;
        var first = (page - 1) * ChainsPerPage;
        var shown = entries.Count == 0 ? Localization.UI_QUEST_CHAINS_NONE
            : string.Join(", ", entries.GetRange(first, Math.Min(ChainsPerPage, entries.Count - first)));

        var also = new List<string>();
        if (page < pages) also.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAINS_NEXT, page + 1));
        if (done > 0) also.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAINS_DONE, done));
        if (town > 0) also.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAINS_TOWN, town));
        if (locked > 0) also.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAINS_LOCKED, locked));
        var more = also.Count > 0 ? string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_CHAINS_ALSO, string.Join(", ", also)) : string.Empty;
        client.SendReply(gm, Localization.MSG_QUEST_CHAINS_LIST, shown, more);
    }

    private static async System.Threading.Tasks.Task BeginChainAsync(GameManager game, PlayerController player, string argument, GameMessage gm, GameClient client)
    {
        var api = game.RavenNest.Quests;
        var list = await api.GetAsync(player.Id);
        // the list not loading is not the chain being unknown
        if (list?.Chains == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
        var key = FindChain(list.Chains, argument);
        if (key == null) { client.SendReply(gm, Localization.MSG_QUEST_CHAIN_UNKNOWN); return; }

        // a tower town's chain is given by its person, in the town
        var townChain = Array.Find(list.Chains, c => c.Key == key)?.Town;
        if (!string.IsNullOrEmpty(townChain) && (player.towerHandler == null || !player.towerHandler.InTown))
        {
            var giver = GiverOf(key);
            client.SendReply(gm, Localization.MSG_QUEST_CHAIN_IN_TOWN, ChainName(key), giver?.Name ?? "", RavenNest.Combat.Tower.Town(townChain)?.Name ?? townChain, giver?.Key ?? "");
            return;
        }

        var result = await api.BeginChainAsync(player.Id, key);
        if (result == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
        if (result.Ok)
        {
            var q = result.Quest;
            client.SendReply(gm, Localization.MSG_QUEST_CHAIN_BEGUN, ChainName(key), Story(key, 0), Task(q));
            Say(game, player, Story(key, 0), key);
            return;
        }

        switch (result.Error)
        {
            case "busy": client.SendReply(gm, Localization.MSG_QUEST_CHAIN_BUSY, ChainName(result.Quest?.Key)); break;
            case "taken":
                client.SendReply(gm, Localization.MSG_QUEST_CHAIN_STEP, ChainName(key), result.Quest.Step + 1, result.Quest.Steps, Story(key, result.Quest.Step), Task(result.Quest));
                // the spirit of the spring comes back up for a player who asks where they were
                SpringSpirit.StepBegan(player, key, result.Quest.Step);
                break;
            case "notyet": client.SendReply(gm, Localization.MSG_QUEST_CHAIN_NOTYET, ChainName(key)); break;
            case "done": client.SendReply(gm, Localization.MSG_QUEST_CHAIN_FINISHED, ChainName(key)); break;
            // a sequel: the server names the chain that comes first
            case "locked": client.SendReply(gm, Localization.MSG_QUEST_CHAIN_LOCKED, ChainName(key), ChainName(result.Quest?.Key)); break;
            case "notnow":
                {
                    var ev = list?.Chains != null ? Array.Find(list.Chains, c => c.Key == key)?.Event : null;
                    client.SendReply(gm, Localization.MSG_QUEST_CHAIN_NOTNOW, ChainName(key), Localization.DecorEvent(ev));
                    break;
                }
            default: client.SendReply(gm, Localization.MSG_QUEST_FAILED); break;
        }
    }

    private static async System.Threading.Tasks.Task DeliverAsync(GameManager game, PlayerController player, GameMessage gm, GameClient client)
    {
        var result = await game.RavenNest.Quests.DeliverAsync(player.Id);
        if (result == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
        var q = result.Quest;
        if (result.Ok)
        {
            // a finished step is told by the QuestCompleted event, with the next one
            if (q.Progress < q.Amount) client.SendReply(gm, Localization.MSG_QUEST_DELIVERED, Number(result.Delivered), q.Target, Number(q.Progress), Number(q.Amount));
            return;
        }

        switch (result.Error)
        {
            case "unknown" when q == null: client.SendReply(gm, Localization.MSG_QUEST_NO_CHAIN); break;
            case "nothing": client.SendReply(gm, Localization.MSG_QUEST_DELIVER_NOTHING, q.Target, Task(q)); break;
            case "notstep": client.SendReply(gm, Localization.MSG_QUEST_NOT_DELIVER, Task(q)); break;
            default: client.SendReply(gm, Localization.MSG_QUEST_FAILED); break;
        }
    }

    private static async System.Threading.Tasks.Task AnswerAsync(GameManager game, PlayerController player, string argument, GameMessage gm, GameClient client)
    {
        // a number, or a plain yes (1) or no (2) where the choices are those (the spirit of the spring's questions)
        if (!int.TryParse(argument, out var answer))
        {
            if (argument == "yes" || argument == "y") answer = 1;
            else if (argument == "no" || argument == "n") answer = 2;
            else { client.SendReply(gm, Localization.MSG_QUEST_ANSWER_USAGE); return; }
        }
        var result = await game.RavenNest.Quests.AnswerAsync(player.Id, answer);
        if (result == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
        if (result.Ok) return; // the QuestCompleted event tells the next step

        var q = result.Quest;
        switch (result.Error)
        {
            case "wrong":
                client.SendReply(gm, Localization.MSG_QUEST_WRONG, Lookup("UI_CHAIN_" + q.Key + "_WRONG", Localization.UI_QUEST_WRONG_DEFAULT));
                // the snowman means it (docs/easter-eggs.md)
                if (q.Key == "sleigh") SnowballFlight.FromAside(player);
                break;
            // a wrong answer that ended the chain (the spirit of the spring takes a lie badly): it can be begun again tomorrow
            case "failed":
                {
                    var line = Lookup("UI_CHAIN_" + q.Key + "_WRONG", Localization.UI_QUEST_WRONG_DEFAULT);
                    client.SendReply(gm, Localization.MSG_QUEST_CHAIN_LOST, line, ChainName(q.Key));
                    Say(game, player, line, q.Key);
                    if (q.Key == SpringSpirit.Chain) SpringSpirit.Lied(player);
                    break;
                }
            case "notstep": client.SendReply(gm, Localization.MSG_QUEST_NOT_ANSWER, Task(q)); break;
            case "unknown" when q == null: client.SendReply(gm, Localization.MSG_QUEST_NO_CHAIN); break;
            default: client.SendReply(gm, Localization.MSG_QUEST_ANSWER_USAGE); break;
        }
    }

    /// <summary>!quest give: the items the streamer's story asks for, from this player's inventory to the village.</summary>
    private static async System.Threading.Tasks.Task GiveAsync(GameManager game, PlayerController player, GameMessage gm, GameClient client)
    {
        var result = await game.RavenNest.Quests.GiveStoryAsync(player.Id);
        if (result == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
        var s = result.Story;
        if (result.Ok)
        {
            client.SendReply(gm, Localization.MSG_STORY_GIVEN, Number(result.Given), s.Target, Number(s.Progress), Number(s.Amount));
            StoryLog.RefreshSoon();
            return;
        }

        switch (result.Error)
        {
            case "nothing": client.SendReply(gm, Localization.MSG_STORY_GIVE_NOTHING, s.Target, StoryLog.Task(s)); break;
            case "notstep": client.SendReply(gm, Localization.MSG_STORY_GIVE_NOTSTEP, StoryLog.Task(s)); break;
            case "none": client.SendReply(gm, Localization.MSG_STORY_NONE); break;
            default: client.SendReply(gm, Localization.MSG_QUEST_FAILED); break;
        }
    }

    // ---- Tower towns ------------------------------------------------------------------------------------------

    private static readonly System.Collections.Generic.Dictionary<Guid, string> lastTalked = new System.Collections.Generic.Dictionary<Guid, string>();

    /// <summary>The town person who gives a chain, or null.</summary>
    public static RavenNest.Combat.TowerNpc GiverOf(string chainKey)
    {
        foreach (var t in RavenNest.Combat.Tower.Towns)
            foreach (var n in t.People)
                if (n.Chain == chainKey) return n;
        return null;
    }

    public static (RavenNest.Combat.TowerTownDefinition town, RavenNest.Combat.TowerNpc npc) TownPerson(string key)
    {
        foreach (var t in RavenNest.Combat.Tower.Towns)
            foreach (var n in t.People)
                if (string.Equals(n.Key, key, StringComparison.OrdinalIgnoreCase)) return (t, n);
        return (null, null);
    }

    /// <summary>"Moss Goblins": a tower monster's name by its kind, plural when more than one.</summary>
    public static string TowerMonsterName(string kind, long amount)
    {
        foreach (var f in RavenNest.Combat.Tower.Floors)
            foreach (var e in f.Enemies)
                if (e.Id == kind) return amount == 1 ? e.Name : Plural(e.Name);
        return kind;
    }

    private static string Plural(string name)
    {
        if (name.EndsWith("y") && !name.EndsWith("ey")) return name.Substring(0, name.Length - 1) + "ies";
        if (name.EndsWith("s")) return name;
        return name + "s";
    }

    /// <summary>
    ///     !tower talk elm, in a tower town: the person finishes the player's talk step when it names them, gives their
    ///     chain when the player has none under way, tells the step when it is theirs, thanks them when it is done, or
    ///     says one of their lines. The person says it in a speech bubble too.
    /// </summary>
    public static async System.Threading.Tasks.Task TalkAsync(GameManager game, PlayerController player, RavenNest.Combat.TowerNpc npc, GameMessage gm, GameClient client)
    {
        lastTalked[player.Id] = npc.Key;
        var person = TowerTown.Loaded ? TowerTown.Loaded.Person(npc.Key) : null;
        var api = game.RavenNest.Quests;
        var list = await api.GetAsync(player.Id);
        if (list?.Chains == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }

        // the step that sends the player to them
        if (list.Chain != null && list.Chain.Objective == "talk" && string.Equals(list.Chain.Target, npc.Key, StringComparison.OrdinalIgnoreCase))
        {
            var result = await api.TalkAsync(player.Id, npc.Key);
            if (result == null || !result.Ok) client.SendReply(gm, Localization.MSG_QUEST_FAILED);
            return; // the QuestCompleted event tells the next step or the ending
        }

        if (string.IsNullOrEmpty(npc.Chain))
        {
            var line = Rumour(npc);
            client.SendReply(gm, Localization.MSG_TOWER_TALK_LINE, npc.Name, line);
            if (person) person.Say(line);
            return;
        }

        var chain = Array.Find(list.Chains, c => c.Key == npc.Chain);
        if (chain == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
        if (chain.State == 2)
        {
            var thanks = Lookup("UI_CHAIN_" + npc.Chain + "_THANKS", Ending(npc.Chain));
            client.SendReply(gm, Localization.MSG_TOWER_TALK_LINE, npc.Name, thanks);
            if (person) person.Say(thanks);
            return;
        }
        if (list.Chain != null && list.Chain.Key == npc.Chain)
        {
            client.SendReply(gm, Localization.MSG_QUEST_CHAIN_STEP, ChainName(npc.Chain), list.Chain.Step + 1, list.Chain.Steps, Story(npc.Chain, list.Chain.Step), Task(list.Chain));
            if (person) person.Say(Story(npc.Chain, list.Chain.Step));
            return;
        }
        if (list.Chain != null)
        {
            client.SendReply(gm, Localization.MSG_TOWER_TALK_BUSY, npc.Name, ChainName(list.Chain.Key));
            return;
        }
        await BeginChainAsync(game, player, npc.Chain, gm, client);
    }

    /// <summary>
    ///     What a person without a chain says: the innkeeper tells a rumour of the part the stream is on (its number
    ///     on the floor, its name and its guardian, no spoilers past it), or one of their own lines.
    /// </summary>
    private static string Rumour(RavenNest.Combat.TowerNpc npc)
    {
        var tower = TowerManager.Instance;
        var floor = tower ? RavenNest.Combat.Tower.Get(tower.StreamFloor) : null;
        var lines = new System.Collections.Generic.List<string>();
        for (var i = 1; i <= 6; ++i)
        {
            var line = Lookup("UI_TOWN_" + npc.Key + "_" + i, null);
            if (line != null) lines.Add(line);
        }
        if (floor != null && (lines.Count == 0 || UnityEngine.Random.value < 0.4f))
            return string.Format(Localization.UI_TOWN_RUMOUR, floor.Part, floor.Name, floor.Boss.Name);
        return lines.Count > 0 ? lines[UnityEngine.Random.Range(0, lines.Count)] : "...";
    }

    /// <summary>A chain by its key, the start of its key or name, or its number in !quest chains.</summary>
    private static string FindChain(QuestChainInfo[] chains, string argument)
    {
        if (chains == null || string.IsNullOrEmpty(argument)) return null;
        if (int.TryParse(argument, out var number)) return number >= 1 && number <= chains.Length ? chains[number - 1].Key : null;
        foreach (var c in chains) if (c.Key == argument) return c.Key;
        foreach (var c in chains)
        {
            if (c.Key.StartsWith(argument, StringComparison.OrdinalIgnoreCase)) return c.Key;
            if (ChainName(c.Key).IndexOf(argument, StringComparison.OrdinalIgnoreCase) >= 0) return c.Key;
        }
        return null;
    }

    // ---- Titles and achievements ---------------------------------------------------------------------------

    private static async System.Threading.Tasks.Task TitleAsync(GameManager game, PlayerController player, string argument, GameMessage gm, GameClient client)
    {
        var api = game.RavenNest.Quests;
        var list = await api.GetAchievementsAsync(player.Id);
        if (list == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }
        var titles = list.Titles ?? Array.Empty<string>();

        if (argument == "off" || argument == "none" || argument == "remove")
        {
            var removed = await api.SetTitleAsync(player.Id, "none");
            if (removed != null && removed.Ok) QuestTitles.Set(player.Id, null);
            client.SendReply(gm, removed != null && removed.Ok ? Localization.MSG_TITLE_REMOVED : Localization.MSG_QUEST_FAILED);
            return;
        }

        if (int.TryParse(argument, out var number))
        {
            if (number < 1 || number > titles.Length) { client.SendReply(gm, titles.Length == 0 ? Localization.MSG_TITLE_NONE : Localization.MSG_TITLE_USAGE); return; }
            var title = titles[number - 1];
            var result = await api.SetTitleAsync(player.Id, title);
            if (result != null && result.Ok) QuestTitles.Set(player.Id, title);
            client.SendReply(gm, result != null && result.Ok ? Localization.MSG_TITLE_SET : Localization.MSG_QUEST_FAILED, TitleText(title));
            return;
        }

        if (titles.Length == 0) { client.SendReply(gm, Localization.MSG_TITLE_NONE); return; }
        var entries = new List<string>();
        for (var i = 0; i < titles.Length; ++i)
        {
            entries.Add(string.Format(CultureInfo.InvariantCulture, titles[i] == list.Title ? Localization.UI_TITLE_ENTRY_WORN : Localization.UI_TITLE_ENTRY, i + 1, TitleText(titles[i])));
        }
        client.SendReply(gm, Localization.MSG_TITLE_LIST, string.Join(", ", entries));
    }

    private static async System.Threading.Tasks.Task AchievementsAsync(GameManager game, PlayerController player, GameMessage gm, GameClient client)
    {
        var list = await game.RavenNest.Quests.GetAchievementsAsync(player.Id);
        if (list?.Achievements == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }

        var reached = new List<string>();
        var next = new List<(double share, string text)>();
        foreach (var a in list.Achievements)
        {
            if (a.Tier > 0) reached.Add(string.Format(CultureInfo.InvariantCulture, Localization.UI_ACHIEVEMENT_REACHED_ENTRY, AchievementName(a.Key), Medal(a.Tier)));
            if (a.Targets != null && a.Tier < a.Targets.Length && a.Progress > 0)
            {
                var target = a.Targets[a.Tier];
                next.Add(((double)a.Progress / target, string.Format(CultureInfo.InvariantCulture, Localization.UI_ACHIEVEMENT_NEXT_ENTRY, AchievementName(a.Key), Number(a.Progress), Number(target))));
            }
        }

        next.Sort((x, y) => y.share.CompareTo(x.share));
        var closest = new List<string>();
        for (var i = 0; i < next.Count && i < 3; ++i) closest.Add(next[i].text);
        client.SendReply(gm, Localization.MSG_ACHIEVEMENTS,
            reached.Count > 0 ? string.Join(", ", reached) : Localization.UI_QUEST_NONE,
            closest.Count > 0 ? string.Join(", ", closest) : Localization.UI_QUEST_NONE);
    }

    // ---- Words -------------------------------------------------------------------------------------------------

    /// <summary>"Chop 120 wood", from the quest's objective, skill and amount; a chain step's own kinds too.</summary>
    public static string Text(RavenNest.Models.QuestInfo q)
    {
        if (q == null) return string.Empty;
        var amount = Number(q.Amount);
        if (q.Kind == 2)
        {
            var seasonal = Lookup("UI_QUEST_" + q.Key, null);
            if (seasonal != null) return string.Format(seasonal, amount);
        }

        switch (q.Objective)
        {
            case "gather":
                switch ((Skill)q.Skill)
                {
                    case Skill.Woodcutting: return string.Format(Localization.UI_QUEST_GATHER_WOOD, amount);
                    case Skill.Mining: return string.Format(Localization.UI_QUEST_GATHER_ORE, amount);
                    case Skill.Fishing: return string.Format(Localization.UI_QUEST_GATHER_FISH, amount);
                    case Skill.Farming: return string.Format(Localization.UI_QUEST_GATHER_WHEAT, amount);
                    default: return string.Format(Localization.UI_QUEST_GATHER_HERBS, amount);
                }
            case "exp": return string.Format(Localization.UI_QUEST_EXP, amount, Localization.SkillName((Skill)q.Skill));
            case "craft": return string.Format(Localization.UI_QUEST_CRAFT, amount);
            case "cook": return string.Format(Localization.UI_QUEST_COOK, amount);
            case "brew": return string.Format(Localization.UI_QUEST_BREW, amount);
            case "kill": return string.Format(Localization.UI_QUEST_KILL, amount);
            case "raid": return string.Format(q.Amount == 1 ? Localization.UI_QUEST_RAID_ONE : Localization.UI_QUEST_RAID, amount);
            case "dungeon": return string.Format(q.Amount == 1 ? Localization.UI_QUEST_DUNGEON_ONE : Localization.UI_QUEST_DUNGEON, amount);
            case "deliver": return string.Format(Localization.UI_QUEST_DELIVER, amount, q.Target);
            case "visit": return string.Format(Localization.UI_QUEST_VISIT, q.Target);
            case "answer": return string.Format(Localization.UI_QUEST_ANSWER, q.Options);
            case "tower_kill":
                return string.IsNullOrEmpty(q.Target)
                    ? string.Format(Localization.UI_QUEST_TOWER_KILL, amount)
                    : string.Format(Localization.UI_QUEST_TOWER_KILL_KIND, amount, TowerMonsterName(q.Target, q.Amount));
            case "tower_clear": return string.Format(q.Amount == 1 ? Localization.UI_QUEST_TOWER_CLEAR_ONE : Localization.UI_QUEST_TOWER_CLEAR, amount);
            case "tame": return string.Format(q.Amount == 1 ? Localization.UI_QUEST_TAME_ONE : Localization.UI_QUEST_TAME, amount);
            case "talk":
                {
                    var giver = TownPerson(q.Target);
                    return string.Format(Localization.UI_QUEST_TALK, giver.npc?.Name ?? q.Target, giver.town?.Name ?? "", q.Target);
                }
            default: return q.Key;
        }
    }

    /// <summary>A chain step's task with its progress when it counts: "Bring 10 Raw Sprat (4/10)".</summary>
    public static string Task(RavenNest.Models.QuestInfo q)
    {
        if (q == null) return string.Empty;
        var text = Text(q);
        return q.Amount > 1 && q.Progress > 0 ? text + " (" + Number(q.Progress) + "/" + Number(q.Amount) + ")" : text;
    }

    /// <summary>
    /// "1,200 coins and 3,400 Woodcutting exp". Without experience (the reward skill is at the top level and the
    /// server gives experience books for it, named with the items): "1,200 coins and a Small Gathering Book".
    /// </summary>
    public static string Reward(RavenNest.Models.QuestInfo q) =>
        (q.RewardExp > 0
            ? string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_REWARD, Number(q.RewardCoins), Number((long)q.RewardExp), Localization.SkillName((Skill)q.RewardSkill))
            : string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_REWARD_COINS, Number(q.RewardCoins)))
        + (string.IsNullOrEmpty(q.RewardItem) ? "" : string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_REWARD_ITEM, q.RewardItem));

    /// <summary>
    /// The category of the experience books a quest gives in place of experience, or null when it gives experience:
    /// the server sends no experience then, and names the books with the reward's items.
    /// </summary>
    public static ExperienceBooks.Category BooksOf(RavenNest.Models.QuestInfo q) =>
        q != null && q.RewardExp <= 0 && !string.IsNullOrEmpty(q.RewardItem) && q.RewardItem.IndexOf(ExperienceBooks.ItemWord, StringComparison.OrdinalIgnoreCase) >= 0
            ? ExperienceBooks.CategoryOf((Skill)q.RewardSkill)
            : null;

    /// <summary>A finished quest's reward, with how to read the book when the experience came as one.</summary>
    public static string RewardGiven(RavenNest.Models.QuestInfo q)
    {
        var books = BooksOf(q);
        if (books == null) return Reward(q);
        var skill = (Skill)q.RewardSkill;
        return Reward(q) + string.Format(CultureInfo.InvariantCulture, Localization.UI_QUEST_BOOK_HINT, Localization.SkillName(skill), books.Key, ExperienceBooks.SkillNames(books, skill));
    }

    public static string ChainName(string key) => Lookup("UI_CHAIN_" + key, key);

    /// <summary>A chain step's story line (from 0), as the quest giver tells it.</summary>
    public static string Story(string key, int step) => Lookup("UI_CHAIN_" + key + "_" + (step + 1), string.Empty);

    public static string Ending(string key) => Lookup("UI_CHAIN_" + key + "_END", string.Empty);

    /// <summary>"the Lumberjack": a title's words from its key ("woodcutter_2", "cat").</summary>
    public static string TitleText(string key) => string.IsNullOrEmpty(key) ? string.Empty : Lookup("UI_TITLE_" + key, key);

    public static string AchievementName(string key) => Lookup("UI_ACHIEVEMENT_" + key, key);

    public static string Medal(int tier) => tier == 3 ? Localization.UI_MEDAL_GOLD : tier == 2 ? Localization.UI_MEDAL_SILVER : Localization.UI_MEDAL_BRONZE;

    /// <summary>The event a seasonal quest belongs to, from its key ("halloween_kill").</summary>
    public static string SeasonOf(RavenNest.Models.QuestInfo q)
    {
        var key = q?.Key ?? string.Empty;
        var cut = key.IndexOf('_');
        return Localization.DecorEvent(cut > 0 ? key.Substring(0, cut) : key);
    }

    /// <summary>A string of the current language by its name in Localization, in capitals.</summary>
    private static string Lookup(string name, string fallback)
    {
        var field = typeof(Localization).GetField(name.ToUpperInvariant(), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        return field?.GetValue(null) as string ?? fallback;
    }

    private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>
    ///     !quest accept all: today's offers, the weekly and the seasonal quest that are still open, with one answer
    ///     (Admiral_Ner on Discord, 2026-12-21).
    /// </summary>
    private static async System.Threading.Tasks.Task AcceptAllAsync(GameManager game, PlayerController player, GameMessage gm, GameClient client)
    {
        var api = game.RavenNest.Quests;
        var list = await api.GetAsync(player.Id);
        if (list == null) { client.SendReply(gm, Localization.MSG_QUEST_FAILED); return; }

        var slots = new List<int>();
        foreach (var q in list.Offers ?? Array.Empty<RavenNest.Models.QuestInfo>()) if (q.State == 0) slots.Add(q.Slot);
        if (list.Weekly != null && list.Weekly.State == 0) slots.Add(-1);
        if (list.Seasonal != null && list.Seasonal.State == 0) slots.Add(-2);
        if (slots.Count == 0) { client.SendReply(gm, Localization.MSG_QUEST_ACCEPT_ALL_NONE); return; }

        var taken = new List<string>();
        string error = null;
        foreach (var slot in slots)
        {
            // (three dailies at most: the weekly and the seasonal quest may still go when those are full)
            var result = await api.AcceptAsync(player.Id, slot);
            if (result != null && result.Ok) taken.Add(Text(result.Quest));
            else if (error == null) error = result?.Error ?? "";
        }

        if (taken.Count == 0) { client.SendReply(gm, ErrorText(error)); return; }
        client.SendReply(gm, Localization.MSG_QUEST_ACCEPTED_ALL, taken.Count, string.Join(", ", taken));
        if (error == "full") client.SendReply(gm, Localization.MSG_QUEST_FULL);
        Say(game, player, Localization.UI_TAVERN_QUEST_ACCEPTED);
    }

    private static string ErrorText(string error)
    {
        switch (error)
        {
            case "full": return Localization.MSG_QUEST_FULL;
            case "taken": return Localization.MSG_QUEST_TAKEN;
            case "done": return Localization.MSG_QUEST_DONE;
            case "expired": return Localization.MSG_QUEST_EXPIRED;
            case "notnow": return Localization.MSG_QUEST_NO_SEASON;
            default: return Localization.MSG_QUEST_FAILED;
        }
    }

    /// <summary>
    ///     In the tavern, the quest giver (or the barkeep) says it to the player as well; in a tower town, the person who
    ///     gives the chain (or the one the player last talked to).
    /// </summary>
    public static void Say(GameManager game, PlayerController player, string line, string chainKey = null)
    {
        if (string.IsNullOrEmpty(line)) return;
        if (player && player.towerHandler != null && player.towerHandler.InTown && TowerTown.Loaded)
        {
            var giver = chainKey != null ? GiverOf(chainKey) : null;
            var key = giver?.Key ?? (lastTalked.TryGetValue(player.Id, out var last) ? last : null);
            var person = key != null ? TowerTown.Loaded.Person(key) : null;
            if (person) person.Say(string.Format(line, player.PlayerName));
            return;
        }
        if (!game.Tavern || !game.Tavern.IsActivated) return;
        var npc = TavernNpc.Find(TavernNpc.NpcRole.QuestGiver)
            ?? TavernNpc.Find(TavernNpc.NpcRole.Barkeep)
            ?? TavernNpc.Find(TavernNpc.NpcRole.GhostBarkeep);
        if (npc) npc.Say(string.Format(line, player.PlayerName));
    }
}
