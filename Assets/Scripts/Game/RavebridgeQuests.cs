using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using RavenNest.Models;
using UnityEngine;

/// <summary>
/// Ravebridge's island quests (phase 6e of docs/ravebridge-design.md): RuneScape tributes (the cook's big day, the
/// restless ghost, goblin diplomacy) and quests of its own (the windmill that won't, mending the old bridge), for the
/// character the streamer plays by hand. They run in the game from StreamingAssets/Ravebridge/quests.json: steps in
/// order, each one talking to an NPC, collecting quest items from what the character does on the island (a skill's
/// action, or a kill), bringing them back, or defending Ravebridge: holding it for a number of waves in hero mode
/// (WaveRun, started by talking to the NPC; once the quest is done the NPC offers runs for the best score). Quest items and progress belong to the character: in the Ravebridge
/// character's file, or for the streamer's own characters in states/ravebridge/quests-(character id).json. Finishing
/// a quest gives experience (and coins and items to the Ravebridge character); finishing all of them makes Duke
/// Ravacio give the streamer the title "of Ravebridge" (api/quests/village/ravebridge-done).
/// Bounties are quests that ask for loot from the Ravebridge bag (a "loot" step: ten goblin ears, a soul shard) and
/// pay in Ravebridge coins, loot and experience; they come round again after a cooldown, and do not count toward the
/// Duke's title.
/// </summary>
public static class RavebridgeQuests
{
    // ---- The data -----------------------------------------------------------------------------------------

    public class Text : Dictionary<string, string>
    {
        public string Get() => TryGetValue(Languages.Current, out var t) && !string.IsNullOrEmpty(t) ? t : TryGetValue("en", out var en) ? en : string.Empty;
    }

    public class TextList : Dictionary<string, List<string>>
    {
        public IReadOnlyList<string> Get() => TryGetValue(Languages.Current, out var t) && t != null && t.Count > 0 ? t : TryGetValue("en", out var en) ? en : (IReadOnlyList<string>)Array.Empty<string>();
    }

    public class Npc { public Text name; public TextList lines; }

    public class Step
    {
        public string type, npc, item, kill, skill, requires;
        public int amount = 1;
        public float chance = 1f;
        public Dictionary<string, int> items, gives, uses;
        /// <summary>A loot step's: what it wants from the Ravebridge bag (RavebridgeLoot keys) and how many.</summary>
        public Dictionary<string, int> loot;
        public Text say, hint, blocked;
    }

    /// <summary>
    /// What finishing gives: experience; coins and items (the Ravebridge character's own); and into the Ravebridge bag,
    /// for any character, Ravebridge coins and loot.
    /// </summary>
    public class Reward
    {
        public Dictionary<string, double> exp;
        public long coins;
        public Dictionary<string, int> items;
        public long ravebridgeCoins;
        public Dictionary<string, int> loot;
    }

    /// <summary>A quest; a bounty comes round again <see cref="cooldown"/> minutes after it is done.</summary>
    public class Quest { public string key; public Text name; public List<Step> steps; public Reward reward; public bool bounty; public float cooldown; }
    public class DukeText { public Text progress, done; }

    /// <summary>
    /// A choice the streamer can say to an NPC besides the quests (StreamingAssets/Ravebridge/chats.json): its words, the
    /// answer, choices after it, a quest that must be done first, gone once picked, and Ravebridge coins it gives (once).
    /// </summary>
    public class Chat { public string key; public Text ask, say; public List<Chat> next; public string requires; public bool once; public long coins; }
    public class ChatBook { public Dictionary<string, List<Chat>> npcs; }
    public class Book { public Dictionary<string, Npc> npcs; public Dictionary<string, Text> items; public List<Quest> quests; public DukeText duke; }

    /// <summary>
    /// One character's Ravebridge: the step each quest is on (-1 when done), its quest items, its quest points, and its
    /// Ravebridge bag (the island's coins and the loot hero mode's enemies dropped, RavebridgeLoot).
    /// </summary>
    [Serializable]
    public class State
    {
        public Dictionary<string, int> Steps = new Dictionary<string, int>();
        public Dictionary<string, int> Items = new Dictionary<string, int>();
        public int Points;
        public bool Titled;
        public long Coins;
        public Dictionary<string, long> Loot = new Dictionary<string, long>();

        /// <summary>Hero mode upgrades bought from the shopkeeper, by shop entry, and their levels (RavebridgeShop).</summary>
        public Dictionary<string, int> Upgrades = new Dictionary<string, int>();

        /// <summary>Chats picked that are said only once (npc.key), and those that gave coins.</summary>
        public Dictionary<string, int> Chats = new Dictionary<string, int>();

        /// <summary>Bounties: how often each was done, and when it comes round again (UTC).</summary>
        public Dictionary<string, int> Bounties = new Dictionary<string, int>();
        public Dictionary<string, DateTime> BountyReadyAt = new Dictionary<string, DateTime>();

        /// <summary>Hero gear: every piece the character has, the worn ones marked (RavebridgeGear).</summary>
        public List<RavebridgeGear.Piece> Gear = new List<RavebridgeGear.Piece>();
    }

    private static Book book;
    private static readonly Dictionary<Guid, State> ownStates = new Dictionary<Guid, State>();
    private static readonly Dictionary<Skill, double> lastExperience = new Dictionary<Skill, double>();
    private static PlayerController tracked;
    private static EnemyController lastEnemy;

    /// <summary>Something found or a quest done: a short line for the Ravebridge bar.</summary>
    public static event Action<string> Notice;

    public static Book Data
    {
        get
        {
            if (book != null) return book;
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "Ravebridge", "quests.json");
                book = JsonConvert.DeserializeObject<Book>(File.ReadAllText(path));
            }
            catch (Exception exc)
            {
                Shinobytes.Debug.LogError("The Ravebridge quests could not be read: " + exc.Message);
                book = new Book { npcs = new Dictionary<string, Npc>(), items = new Dictionary<string, Text>(), quests = new List<Quest>(), duke = new DukeText() };
            }
            IslandNpc.LinesFor = key => book.npcs != null && book.npcs.TryGetValue(key, out var n) && n.lines != null ? n.lines.Get() : null;
            return book;
        }
    }

    private static ChatBook chats;

    /// <summary>What the streamer can say to each NPC besides the quests (chats.json).</summary>
    public static ChatBook Chats
    {
        get
        {
            if (chats != null) return chats;
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "Ravebridge", "chats.json");
                chats = File.Exists(path) ? JsonConvert.DeserializeObject<ChatBook>(File.ReadAllText(path)) : new ChatBook();
            }
            catch (Exception exc)
            {
                Shinobytes.Debug.LogError("The Ravebridge chats could not be read: " + exc.Message);
                chats = new ChatBook();
            }
            chats.npcs ??= new Dictionary<string, List<Chat>>();
            return chats;
        }
    }

    public static string NpcName(string key) => Data.npcs != null && Data.npcs.TryGetValue(key, out var n) && n.name != null ? n.name.Get() : key;
    public static string ItemName(string key) => Data.items != null && Data.items.TryGetValue(key, out var t) ? t.Get() : key;
    /// <summary>The story quests (the Duke's title is for all of them); bounties are not counted.</summary>
    public static int QuestCount => Data.quests?.Count(q => !q.bounty) ?? 0;

    // ---- A character's progress -------------------------------------------------------------------------

    private static string Folder => Path.Combine(Shinobytes.IO.Path.GameFolder, "states", "ravebridge");

    public static State StateOf(PlayerController player)
    {
        if (!player) return new State();
        if (player.IsLocal)
        {
            var data = RavebridgeCharacter.Current;
            if (data == null) return new State();
            return data.Quest ??= new State();
        }
        if (ownStates.TryGetValue(player.Id, out var state)) return state;
        try
        {
            var path = Path.Combine(Folder, "quests-" + player.Id.ToString("N") + ".json");
            state = File.Exists(path) ? JsonConvert.DeserializeObject<State>(File.ReadAllText(path)) : null;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("Ravebridge quests of " + player.Name + " could not be read: " + exc.Message);
        }
        state ??= new State();
        state.Steps ??= new Dictionary<string, int>();
        state.Items ??= new Dictionary<string, int>();
        state.Loot ??= new Dictionary<string, long>();
        state.Upgrades ??= new Dictionary<string, int>();
        state.Bounties ??= new Dictionary<string, int>();
        state.BountyReadyAt ??= new Dictionary<string, DateTime>();
        state.Gear ??= new List<RavebridgeGear.Piece>();
        ownStates[player.Id] = state;
        return state;
    }

    public static void Save(PlayerController player)
    {
        if (!player) return;
        if (player.IsLocal) { RavebridgeCharacter.Save(); return; }
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "quests-" + player.Id.ToString("N") + ".json"), JsonConvert.SerializeObject(StateOf(player), Formatting.Indented));
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("Ravebridge quests of " + player.Name + " could not be saved: " + exc.Message);
        }
    }

    public static int StepOf(State state, string quest) => state.Steps.TryGetValue(quest, out var step) ? step : 0;
    public static bool IsDone(State state, string quest) => StepOf(state, quest) < 0;
    private static int Count(State state, string item) => state.Items.TryGetValue(item, out var n) ? n : 0;
    private static bool Has(State state, Dictionary<string, int> items) => items == null || items.All(i => Count(state, i.Key) >= i.Value);

    private static void Use(State state, Dictionary<string, int> items)
    {
        if (items == null) return;
        foreach (var i in items) state.Items[i.Key] = Math.Max(0, Count(state, i.Key) - i.Value);
    }

    private static void Add(State state, Dictionary<string, int> items)
    {
        if (items == null) return;
        foreach (var i in items) state.Items[i.Key] = Count(state, i.Key) + i.Value;
    }

    // ---- Talking ------------------------------------------------------------------------------------------

    public struct Option
    {
        public string Label;
        public Action Pick;

        /// <summary>The talk ends once it is picked (it opened something else: the shop).</summary>
        public bool Closes;

        /// <summary>What the NPC answers to it (a chat, "what is in it for me?"), shown instead of talking afresh.</summary>
        public Func<Reply> Then;

        /// <summary>Goodbye, or another way of ending the talk.</summary>
        public bool Leaves => Pick == null && Then == null;
    }

    public class Reply
    {
        public string Npc;
        public string Line;
        public readonly List<Option> Options = new List<Option>();
    }

    /// <summary>
    /// What an NPC says to the character, and what it can answer: the quest's choices, then what the streamer can say
    /// besides (chats.json), and Goodbye last.
    /// </summary>
    public static Reply Talk(PlayerController player, string npc)
    {
        var reply = TalkQuests(player, npc);
        var leave = reply.Options.FindIndex(o => o.Leaves);
        var bye = leave >= 0 ? reply.Options[leave] : new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE };
        if (leave >= 0) reply.Options.RemoveAt(leave);
        reply.Options.AddRange(ChatOptions(player, npc, Chats.npcs.TryGetValue(npc, out var list) ? list : null));
        reply.Options.Add(bye);
        return reply;
    }

    /// <summary>The chats the character can pick now: done quests they wait for, not the once-only ones already said.</summary>
    private static IEnumerable<Option> ChatOptions(PlayerController player, string npc, List<Chat> list)
    {
        if (list == null) yield break;
        var state = StateOf(player);
        foreach (var chat in list)
        {
            if (chat?.ask == null || chat.say == null) continue;
            if (chat.requires != null && !IsDone(state, chat.requires)) continue;
            if (chat.once && state.Chats.ContainsKey(npc + "." + chat.key)) continue;
            var c = chat;
            yield return new Option { Label = c.ask.Get(), Then = () => ChatReply(player, npc, c) };
        }
    }

    /// <summary>A chat picked: the NPC answers (out loud too), coins once if it gives any, and the choices after it.</summary>
    private static Reply ChatReply(PlayerController player, string npc, Chat chat)
    {
        var state = StateOf(player);
        var id = npc + "." + chat.key;
        if ((chat.once || chat.coins > 0) && !state.Chats.ContainsKey(id))
        {
            state.Chats[id] = 1;
            if (chat.coins > 0)
            {
                state.Coins += chat.coins;
                Notice?.Invoke(string.Format(System.Globalization.CultureInfo.InvariantCulture, Localization.UI_RBQ_RB_COINS, chat.coins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)));
            }
            Save(player);
        }
        var reply = new Reply { Npc = NpcName(npc), Line = chat.say.Get() };
        reply.Options.AddRange(ChatOptions(player, npc, chat.next));
        // back to what the NPC had to say, an empty Pick talks afresh
        reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_MORE, Pick = () => { } });
        reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE });
        return reply;
    }

    private static Reply TalkQuests(PlayerController player, string npc)
    {
        var state = StateOf(player);
        var reply = new Reply { Npc = NpcName(npc) };
        if (npc == "duke") return Duke(player, state, reply);

        // collect steps whose items are already in hand are behind us
        foreach (var quest in Data.quests)
        {
            var at = StepOf(state, quest.key);
            if (at <= 0 || at >= quest.steps.Count || quest.steps[at].type != "collect") continue;
            if (Count(state, quest.steps[at].item) >= quest.steps[at].amount) Advance(player, quest);
        }

        Quest waiting = null;
        foreach (var quest in Data.quests)
        {
            var at = StepOf(state, quest.key);
            if (at < 0 || at >= quest.steps.Count) continue;
            var step = quest.steps[at];
            if (step.npc != npc) continue;

            // a bounty not offered yet: not before the quest it follows, and not again before its cooldown is over
            if (quest.bounty && at == 0)
            {
                if (step.requires != null && !IsDone(state, step.requires)) continue;
                if (BountyWait(state, quest) > 0f) { waiting ??= quest; continue; }
            }

            if (step.type == "loot")
            {
                var q = quest;
                if (HasLoot(player, step.loot))
                {
                    reply.Line = string.Format(Localization.UI_RAVEBRIDGE_Q_HAVE, LootList(step.loot));
                    reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_GIVE, Pick = () => { TakeLoot(player, step.loot); Say(npc, step.say?.Get()); Advance(player, q); } });
                }
                else reply.Line = string.Format(Localization.UI_RAVEBRIDGE_Q_STILL_NEED, LootList(step.loot, player));
                reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
                return reply;
            }

            if (step.type == "talk")
            {
                if (step.requires != null && !IsDone(state, step.requires))
                {
                    reply.Line = step.blocked?.Get() ?? Localization.UI_RAVEBRIDGE_Q_NOT_YET;
                    return reply;
                }
                if (!Has(state, step.uses))
                {
                    reply.Line = string.Format(Localization.UI_RAVEBRIDGE_Q_NEED, Items(step.uses));
                    return reply;
                }
                reply.Line = step.say?.Get();
                var q = quest;
                var accept = new Option
                {
                    Label = at == 0 ? string.Format(quest.bounty ? Localization.UI_RAVEBRIDGE_Q_BOUNTY_ACCEPT : Localization.UI_RAVEBRIDGE_Q_ACCEPT, quest.name.Get()) : Localization.UI_RAVEBRIDGE_Q_CONTINUE,
                    Pick = () => { Use(state, step.uses); Add(state, step.gives); Advance(player, q); },
                };
                reply.Options.Add(accept);
                if (at == 0)
                {
                    // a quest offered: what is in it, before saying yes; and a polite no
                    var npcName = reply.Npc;
                    var rewards = RewardText(quest, player.Stats, player.IsLocal);
                    if (!string.IsNullOrEmpty(rewards))
                    {
                        reply.Options.Add(new Option
                        {
                            Label = Localization.UI_RAVEBRIDGE_Q_WHATS_IN_IT,
                            Then = () =>
                            {
                                var r = new Reply { Npc = npcName, Line = string.Format(Localization.UI_RAVEBRIDGE_Q_REWARD_LINE, rewards) };
                                r.Options.Add(accept);
                                r.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_NOT_NOW });
                                return r;
                            },
                        });
                    }
                    reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_NOT_NOW, Pick = null });
                }
                else reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
                return reply;
            }

            if (step.type == "defend")
            {
                if (WaveRun.Current)
                {
                    reply.Line = Localization.UI_WAVE_RUNNING;
                    reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
                    return reply;
                }
                reply.Line = step.say?.Get();
                var q = quest;
                var goal = step.amount;
                reply.Options.Add(new Option
                {
                    Label = string.Format(Localization.UI_WAVE_START, goal),
                    Pick = () => Defend(player, goal, run =>
                    {
                        var now = StateOf(player);
                        if (!run.Abandoned && run.Cleared >= goal && StepOf(now, q.key) < q.steps.Count && StepOf(now, q.key) >= 0 && q.steps[StepOf(now, q.key)].type == "defend") Advance(player, q);
                        else if (!run.Abandoned) Notice?.Invoke(string.Format(Localization.UI_WAVE_SHORT, run.Cleared, goal));
                    }),
                });
                reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
                return reply;
            }

            if (step.type == "bring")
            {
                if (Has(state, step.items))
                {
                    reply.Line = string.Format(Localization.UI_RAVEBRIDGE_Q_HAVE, Items(step.items));
                    var q = quest;
                    reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_GIVE, Pick = () => { Use(state, step.items); Say(npc, step.say?.Get()); Advance(player, q); } });
                }
                else reply.Line = string.Format(Localization.UI_RAVEBRIDGE_Q_STILL_NEED, Items(step.items, state));
                reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
                return reply;
            }
        }

        // collecting something for this NPC: a reminder of what
        foreach (var quest in Data.quests)
        {
            var at = StepOf(state, quest.key);
            if (at <= 0 || at >= quest.steps.Count || quest.steps[at].type != "collect") continue;
            var giver = quest.steps.Take(at).LastOrDefault(s => s.npc != null)?.npc;
            if (giver != npc) continue;
            var step = quest.steps[at];
            reply.Line = string.Format(Localization.UI_RAVEBRIDGE_Q_REMIND, step.hint?.Get(), Count(state, step.item), step.amount);
            reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
            return reply;
        }

        // a bounty done not long ago: when there will be more
        if (waiting != null && !(npc == "captain" && IsDone(state, "defend")))
        {
            reply.Line = string.Format(Localization.UI_RAVEBRIDGE_Q_BOUNTY_WAIT, Mathf.CeilToInt(BountyWait(state, waiting)));
            reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
            return reply;
        }

        // the captain, once the line has held: runs for the best score
        if (npc == "captain" && IsDone(state, "defend") && !WaveRun.Current)
        {
            reply.Line = string.Format(Localization.UI_WAVE_AGAIN, WaveRun.BestOf(player));
            var board = WaveRun.Board?.Entries;
            if (board != null && board.Length > 0)
            {
                reply.Line += "\n\n" + Localization.UI_WAVE_LEADERBOARD;
                for (var i = 0; i < board.Length && i < 3; i++) reply.Line += "\n" + string.Format(Localization.UI_WAVE_LEADERBOARD_ROW, i + 1, board[i].Streamer, board[i].Waves);
            }
            // and the day's challenge: the same waves and twists for every streamer today
            var daily = WaveRun.Today();
            reply.Line += "\n\n" + string.Format(Localization.UI_WAVE_DAILY_INTRO, WaveRun.TwistName(daily.Twists[0]), WaveRun.TwistText(daily.Twists[0]), WaveRun.TwistName(daily.Twists[1]), WaveRun.TwistText(daily.Twists[1]));
            var dailyBest = WaveRun.DailyBestOf(player);
            if (dailyBest > 0) reply.Line += " " + string.Format(Localization.UI_WAVE_DAILY_BEST, dailyBest);
            var dailyBoard = WaveRun.DailyBoard?.Day == daily.Day ? WaveRun.DailyBoard.Entries : null;
            if (dailyBoard != null && dailyBoard.Length > 0)
            {
                reply.Line += "\n" + Localization.UI_WAVE_DAILY_LEADERBOARD;
                for (var i = 0; i < dailyBoard.Length && i < 3; i++) reply.Line += "\n" + string.Format(Localization.UI_WAVE_LEADERBOARD_ROW, i + 1, dailyBoard[i].Streamer, dailyBoard[i].Waves);
            }
            reply.Options.Add(new Option { Label = Localization.UI_WAVE_ENDLESS, Pick = () => Defend(player, 0, null) });
            reply.Options.Add(new Option { Label = string.Format(Localization.UI_WAVE_DAILY_OFFER, WaveRun.TwistNames(daily)), Pick = () => Defend(player, 0, null, daily) });
            reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
            return reply;
        }

        // the shopkeeper: the cart finally came
        if (npc == "shopkeeper")
        {
            var said = Data.npcs.TryGetValue(npc, out var keeper) && keeper.lines != null ? keeper.lines.Get() : null;
            reply.Line = said != null && said.Count > 0 ? said[UnityEngine.Random.Range(0, said.Count)] : "...";
            reply.Options.Add(new Option { Label = Localization.UI_RBSHOP_OPEN, Pick = () => RavebridgeShop.Open(player), Closes = true });
            reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
            return reply;
        }

        // the miller grinds wheat once the mill turns, for anyone
        if (npc == "miller" && IsDone(state, "windmill") && Count(state, "wheat") > 0)
        {
            reply.Line = Localization.UI_RAVEBRIDGE_Q_GRIND;
            reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_CONTINUE, Pick = () => { state.Items["wheat"]--; state.Items["flour"] = Count(state, "flour") + 1; Save(player); } });
            reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
            return reply;
        }

        var lines = Data.npcs.TryGetValue(npc, out var n) && n.lines != null ? n.lines.Get() : null;
        reply.Line = lines != null && lines.Count > 0 ? lines[UnityEngine.Random.Range(0, lines.Count)] : "...";
        reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
        return reply;
    }

    /// <summary>A wave run for the character played by hand, in hero mode (started if it is not on yet).</summary>
    private static void Defend(PlayerController player, int goal, Action<WaveRun> finished, WaveRun.Challenge daily = null)
    {
        if (!player || !player.Controlled) return;
        if (!HeroController.Active || HeroController.Active.Player != player)
        {
            if (!HeroController.Begin(player)) return;
        }
        if (!WaveRun.Begin(player, goal, finished, daily)) Notice?.Invoke(Localization.UI_WAVE_CANT);
    }

    private static Reply Duke(PlayerController player, State state, Reply reply)
    {
        var done = Data.quests.Count(q => !q.bounty && IsDone(state, q.key));
        if (done >= QuestCount && QuestCount > 0)
        {
            reply.Line = Data.duke?.done?.Get();
            if (!state.Titled)
            {
                state.Titled = true;
                Save(player);
                _ = GiveTitleAsync(player);
            }
        }
        else reply.Line = string.Format(Data.duke?.progress?.Get() ?? "{0}/{1}", done, QuestCount);
        reply.Options.Add(new Option { Label = Localization.UI_RAVEBRIDGE_Q_BYE, Pick = null });
        return reply;
    }

    private static async System.Threading.Tasks.Task GiveTitleAsync(PlayerController player)
    {
        var game = GameManager.Instance;
        if (!game || game.RavenNest == null || !game.RavenNest.SessionStarted) return;
        try
        {
            var result = await game.RavenNest.Quests.RavebridgeDoneAsync();
            if (result != null && result.Ok) game.RavenBot?.Announce(Localization.MSG_RAVEBRIDGE_TITLE, player.Name);
            if (result != null && !string.IsNullOrEmpty(result.Decor)) VillageDecorUnlocks.Announce(game, result.Decor);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("The Ravebridge title could not be given: " + exc.Message);
        }
    }

    private static string Items(Dictionary<string, int> items, State have = null)
    {
        if (items == null) return string.Empty;
        return string.Join(", ", items.Select(i => have == null
            ? (i.Value > 1 ? i.Value + " x " : string.Empty) + ItemName(i.Key)
            : ItemName(i.Key) + " (" + Math.Min(Count(have, i.Key), i.Value) + "/" + i.Value + ")"));
    }

    // ---- The quest window's Ravebridge tab ----------------------------------------------------------------

    /// <summary>
    /// What a quest under way asks now, for the quest window: the step's hint, or whom to talk to or bring things to;
    /// have and need count it where there is something to count (both 0 otherwise). Loot is only counted with a
    /// player, as it is in the character's bag.
    /// </summary>
    public static string Objective(PlayerController player, State state, Quest quest, out long have, out long need)
    {
        have = 0;
        need = 0;
        var at = StepOf(state, quest.key);
        if (at < 0 || at >= quest.steps.Count) return string.Empty;
        var step = quest.steps[at];
        switch (step.type)
        {
            case "collect":
                have = Math.Min(Count(state, step.item), step.amount);
                need = step.amount;
                return step.hint?.Get() ?? ItemName(step.item);
            case "bring":
                if (step.items != null)
                {
                    have = step.items.Sum(i => Math.Min(Count(state, i.Key), i.Value));
                    need = step.items.Sum(i => i.Value);
                }
                return string.Format(Localization.UI_RBQ_BRING, Items(step.items), NpcName(step.npc));
            case "loot":
                if (step.loot != null && player)
                {
                    have = step.loot.Sum(l => Math.Min(RavebridgeLoot.Count(player, l.Key), (long)l.Value));
                    need = step.loot.Sum(l => l.Value);
                }
                return step.hint?.Get() ?? LootList(step.loot);
            case "defend":
                return step.hint?.Get() ?? string.Format(Localization.UI_WAVE_START, step.amount);
            default:
                if (step.requires != null && !IsDone(state, step.requires)) return step.blocked?.Get() ?? Localization.UI_RAVEBRIDGE_Q_NOT_YET;
                if (!Has(state, step.uses)) return string.Format(Localization.UI_RAVEBRIDGE_Q_NEED, Items(step.uses));
                return string.Format(Localization.UI_STORY_TALK, NpcName(step.npc));
        }
    }

    /// <summary>Who a quest is with now: its step's NPC, or for a collect step the one who asked for it.</summary>
    public static string NpcOf(State state, Quest quest)
    {
        var at = StepOf(state, quest.key);
        if (at < 0 || at >= quest.steps.Count) at = quest.steps.Count;
        if (at < quest.steps.Count && quest.steps[at].npc != null) return quest.steps[at].npc;
        return quest.steps.Take(at).LastOrDefault(s => s.npc != null)?.npc ?? quest.steps.FirstOrDefault()?.npc;
    }

    /// <summary>A quest not begun that its NPC would offer now: what it follows is done, a bounty is off its cooldown.</summary>
    public static bool CanBegin(State state, Quest quest)
    {
        var first = quest.steps.FirstOrDefault();
        if (first == null || StepOf(state, quest.key) != 0) return false;
        if (first.requires != null && !IsDone(state, first.requires)) return false;
        return !quest.bounty || BountyWait(state, quest) <= 0f;
    }

    /// <summary>Minutes until a bounty done not long ago is offered again.</summary>
    public static float BountyMinutes(State state, Quest quest) => BountyWait(state, quest);

    /// <summary>
    /// "35,000 Cooking exp, 1,000 coins, 2 x Cake": what finishing gives the character with these skills (scaled, see
    /// <see cref="ScaledExp"/>; the fixed numbers when there are none). Items go to the Ravebridge character only (the
    /// streamer's own characters have the server's inventory), so they are left out for the others.
    /// </summary>
    public static string RewardText(Quest quest, Skills skills, bool ravebridgeCharacter = true)
    {
        var r = quest.reward;
        if (r == null) return string.Empty;
        var parts = new List<string>();
        foreach (var e in ScaledExp(quest, skills)) parts.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N0} {1} exp", e.Value, e.Key));
        var coins = ScaledCoins(quest, skills);
        if (coins > 0) parts.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, Localization.UI_STREAMER_QUEST_COINS, coins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)));
        if (r.ravebridgeCoins > 0) parts.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, Localization.UI_RBQ_RB_COINS, r.ravebridgeCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)));
        if (ravebridgeCharacter && r.items != null) parts.Add(Items(r.items));
        if (r.loot != null) parts.Add(LootList(r.loot));
        return string.Join(", ", parts.Where(s => !string.IsNullOrEmpty(s)));
    }

    // the scaling, as the server pays it (RavenNest's RavebridgeQuestRewards): each skill a share of its next level, the
    // quest's biggest amount counting in full and the others by their size; a bounty a hundredth per ten minutes of its
    // cooldown. Decided by the user after the 2026-11-02 playtest (the fixed amounts were nothing to a high character).
    private const double StoryShare = 0.15;
    private const double BountyShare = 0.01;

    /// <summary>The experience finishing gives a character with these skills, per skill; the fixed amounts without skills.</summary>
    public static List<KeyValuePair<Skill, double>> ScaledExp(Quest quest, Skills skills)
    {
        var result = new List<KeyValuePair<Skill, double>>();
        var exp = quest?.reward?.exp;
        if (exp == null || exp.Count == 0) return result;
        var biggest = exp.Values.Max();
        var share = quest.bounty ? BountyShare * quest.cooldown / 10.0 : StoryShare;
        foreach (var e in exp)
        {
            if (!Enum.TryParse<Skill>(e.Key, out var skill)) continue;
            if (skills == null || biggest <= 0) { result.Add(new KeyValuePair<Skill, double>(skill, e.Value)); continue; }
            var level = skills.GetSkill(skill)?.Level ?? 1;
            var amount = Math.Round(GameMath.ExperienceForLevel(Math.Min(level + 1, GameMath.MaxLevel)) * share * e.Value / biggest);
            if (amount > 0) result.Add(new KeyValuePair<Skill, double>(skill, amount));
        }
        return result;
    }

    /// <summary>The coins: as a daily's (300 and 15 per average level), times the quest's own over 300.</summary>
    public static long ScaledCoins(Quest quest, Skills skills)
    {
        var coins = quest?.reward?.coins ?? 0;
        if (coins <= 0 || skills == null) return coins;
        var average = skills.SkillList.Average(s => s.Level);
        return (long)Math.Round((300 + average * 15) * (coins / 300.0) / 10) * 10;
    }

    /// <summary>
    /// A real character's reward: the server pays it (once per quest, a bounty again after its cooldown) and says what
    /// experience to add, as for a daily; the game's skills are what get saved.
    /// </summary>
    private static async void ClaimAsync(PlayerController player, Quest quest)
    {
        var game = GameManager.Instance;
        if (!game || game.RavenNest == null) return;
        try
        {
            var result = await game.RavenNest.Quests.RavebridgeQuestAsync(player.Id, quest.key);
            if (!player || result == null) return;
            if (!result.Ok)
            {
                Shinobytes.Debug.LogWarning("Ravebridge quest " + quest.key + " not paid for " + player.Name + ": " + result.Error);
                return;
            }
            // the coins: the server's coin update (ResourceUpdate) brings the new amount; changing it here too raced that update
            if (result.Exp != null)
                foreach (var e in result.Exp) player.Stats.GetSkill((Skill)e.Key)?.AddExp(e.Value, out _);
            // a story quest now and then comes with a pet egg (the island's training dummies); the inventory feed brings it
            if (!string.IsNullOrEmpty(result.Egg)) game.RavenBot?.Announce(Localization.MSG_PET_EGG_FOUND, player.PlayerName, result.Egg);
            // skills at the top level gain nothing: the server gave experience books for their share (the inventory feed brings them)
            if (!string.IsNullOrEmpty(result.Books)) game.RavenBot?.SendReply(player, Localization.MSG_QUEST_BOOK_RAVEBRIDGE, result.Books);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Ravebridge quest " + quest.key + " could not be claimed for " + player.Name + ": " + exc.Message);
        }
    }

    // ---- Loot steps (bounties) --------------------------------------------------------------------------------

    /// <summary>Minutes before a bounty comes round again, 0 when it is ready.</summary>
    // the marks over the NPCs' heads ask from the start, not only once someone has opened the quest book
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void HookMarks() => IslandNpc.MarkFor = key => MarkFor(RavebridgePlay.Playing, key);

    /// <summary>
    /// What hangs over an NPC's head for the character playing (IslandNpc, docs/mockups/quest-markers.jpg): a "?" when
    /// something can be handed in or the story goes on there, a "!" for a quest to take (blue for a bounty that comes
    /// round again), a grey "?" while one is under way, a speech bubble for the duke and the shopkeeper. The most
    /// useful one wins.
    /// </summary>
    public static IslandNpc.Mark MarkFor(PlayerController player, string npc)
    {
        if (!player || Data?.quests == null || string.IsNullOrEmpty(npc)) return IslandNpc.Mark.None;
        var state = StateOf(player);
        var best = npc == "duke" || npc == "shopkeeper" ? IslandNpc.Mark.Talk : IslandNpc.Mark.None;
        void Up(IslandNpc.Mark m) { if (m > best) best = m; }
        foreach (var quest in Data.quests)
        {
            var at = StepOf(state, quest.key);
            if (at < 0 || at >= quest.steps.Count) continue;
            var step = quest.steps[at];
            if (step.type == "collect")
            {
                // still gathering for this NPC: they wait; with everything in hand it is time to go back
                var giver = quest.steps.Take(at).LastOrDefault(s => s.npc != null)?.npc;
                if (giver == npc) Up(Count(state, step.item) >= step.amount ? IslandNpc.Mark.Ready : IslandNpc.Mark.Waiting);
                continue;
            }
            if (step.npc != npc) continue;
            if (at == 0)
            {
                if (step.requires != null && !IsDone(state, step.requires)) continue;
                if (quest.bounty && BountyWait(state, quest) > 0f) continue;
                Up(quest.bounty ? IslandNpc.Mark.Repeatable : IslandNpc.Mark.Available);
                continue;
            }
            switch (step.type)
            {
                case "talk": Up((step.requires != null && !IsDone(state, step.requires)) || !Has(state, step.uses) ? IslandNpc.Mark.Waiting : IslandNpc.Mark.Ready); break;
                case "bring": Up(Has(state, step.items) ? IslandNpc.Mark.Ready : IslandNpc.Mark.Waiting); break;
                case "loot": Up(HasLoot(player, step.loot) ? IslandNpc.Mark.Ready : IslandNpc.Mark.Waiting); break;
                case "defend": Up(IslandNpc.Mark.Ready); break;
            }
        }
        return best;
    }

    private static float BountyWait(State state, Quest quest)
    {
        if (state.BountyReadyAt == null || !state.BountyReadyAt.TryGetValue(quest.key, out var ready)) return 0f;
        return Mathf.Max(0f, (float)(ready - DateTime.UtcNow).TotalMinutes);
    }

    private static bool HasLoot(PlayerController player, Dictionary<string, int> loot)
        => loot == null || loot.All(l => RavebridgeLoot.Count(player, l.Key) >= l.Value);

    private static void TakeLoot(PlayerController player, Dictionary<string, int> loot)
    {
        if (loot == null) return;
        foreach (var l in loot) RavebridgeLoot.Remove(player, RavebridgeLoot.Find(l.Key), l.Value);
    }

    private static string LootName(string key) => RavebridgeLoot.Find(key)?.Name ?? key;

    private static string LootList(Dictionary<string, int> loot, PlayerController have = null)
    {
        if (loot == null) return string.Empty;
        return string.Join(", ", loot.Select(l => have == null
            ? (l.Value > 1 ? l.Value + " x " : string.Empty) + LootName(l.Key)
            : LootName(l.Key) + " (" + Math.Min(RavebridgeLoot.Count(have, l.Key), l.Value) + "/" + l.Value + ")"));
    }

    /// <summary>The loot steps under way, for the hero HUD's tracker: the quest, who to bring it to, and each thing's count.</summary>
    public static List<(string Quest, string Npc, List<(RavebridgeLoot.Item Item, long Have, int Need)> Loot)> LootSteps(PlayerController player)
    {
        var list = new List<(string, string, List<(RavebridgeLoot.Item, long, int)>)>();
        if (!player) return list;
        var state = StateOf(player);
        foreach (var quest in Data.quests)
        {
            var at = StepOf(state, quest.key);
            if (at <= 0 || at >= quest.steps.Count || quest.steps[at].type != "loot" || quest.steps[at].loot == null) continue;
            var step = quest.steps[at];
            var rows = new List<(RavebridgeLoot.Item, long, int)>();
            foreach (var l in step.loot)
            {
                var item = RavebridgeLoot.Find(l.Key);
                if (item != null) rows.Add((item, RavebridgeLoot.Count(player, l.Key), l.Value));
            }
            list.Add((quest.name.Get(), NpcName(step.npc), rows));
        }
        return list;
    }

    /// <summary>
    /// Loot came into the bag: a loot step that now has all it wants says so, once (the bar's notice), pointing back
    /// to the one who asked.
    /// </summary>
    public static void LootAdded(PlayerController player, string key, long before)
    {
        if (!player || key == null) return;
        var state = StateOf(player);
        foreach (var quest in Data.quests)
        {
            var at = StepOf(state, quest.key);
            if (at <= 0 || at >= quest.steps.Count || quest.steps[at].type != "loot") continue;
            var step = quest.steps[at];
            if (step.loot == null || !step.loot.TryGetValue(key, out var need) || before >= need) continue;
            if (HasLoot(player, step.loot)) Notice?.Invoke(string.Format(Localization.UI_RAVEBRIDGE_Q_LOOT_READY, quest.name.Get(), NpcName(step.npc)));
        }
    }

    private static void Say(string npc, string line)
    {
        var who = IslandNpc.Find(npc);
        if (who) who.Say(line);
    }

    /// <summary>The next step, skipping collect steps whose items the character already has; the end of the quest.</summary>
    private static void Advance(PlayerController player, Quest quest)
    {
        var state = StateOf(player);
        var at = StepOf(state, quest.key) + 1;
        while (at < quest.steps.Count && quest.steps[at].type == "collect" && Count(state, quest.steps[at].item) >= quest.steps[at].amount) at++;
        if (at >= quest.steps.Count) { Complete(player, quest); return; }
        state.Steps[quest.key] = at;
        if (at == 1) Notice?.Invoke(string.Format(quest.bounty ? Localization.UI_RAVEBRIDGE_Q_BOUNTY_STARTED : Localization.UI_RAVEBRIDGE_Q_STARTED, quest.name.Get()));
        Save(player);
    }

    private static void Complete(PlayerController player, Quest quest)
    {
        var state = StateOf(player);
        var reward = quest.reward;
        if (quest.bounty)
        {
            state.Steps[quest.key] = 0;
            state.Bounties[quest.key] = (state.Bounties.TryGetValue(quest.key, out var done) ? done : 0) + 1;
            state.BountyReadyAt[quest.key] = DateTime.UtcNow.AddMinutes(quest.cooldown);
        }
        else
        {
            state.Steps[quest.key] = -1;
            state.Points++;
        }
        // the Ravebridge character's reward is its own, never the server's (scaled the same way); a real character's the
        // server pays
        if (player.IsLocal && reward != null)
        {
            foreach (var e in ScaledExp(quest, player.Stats)) player.Stats.GetSkill(e.Key)?.AddExp(e.Value, out _);
            player.Resources.Coins += ScaledCoins(quest, player.Stats);
            if (reward.items != null) foreach (var i in reward.items) RavebridgeCharacter.Give(player, i.Key, i.Value);
        }
        else if (reward != null && (reward.exp != null || reward.coins > 0)) ClaimAsync(player, quest);
        // the Ravebridge bag's, for anyone
        if (reward != null)
        {
            if (reward.ravebridgeCoins > 0) RavebridgeLoot.Pick(player, null, reward.ravebridgeCoins);
            if (reward.loot != null) foreach (var l in reward.loot) RavebridgeLoot.Pick(player, RavebridgeLoot.Find(l.Key), l.Value);
        }
        Save(player);
        if (quest.bounty)
        {
            Notice?.Invoke(string.Format(Localization.UI_RAVEBRIDGE_Q_BOUNTY_DONE, quest.name.Get(), reward?.ravebridgeCoins ?? 0));
            return;
        }
        var line = string.Format(Localization.UI_RAVEBRIDGE_Q_DONE, quest.name.Get(), state.Points, QuestCount);
        Notice?.Invoke(line);
        GameManager.Instance?.RavenBot?.Announce(Localization.MSG_RAVEBRIDGE_QUEST_DONE, player.Name, quest.name.Get(), state.Points, QuestCount);
    }

    // ---- Collecting -------------------------------------------------------------------------------------

    /// <summary>Every frame from RavebridgeManager: what the character played by hand does feeds its collect steps.</summary>
    public static void Tick()
    {
        var player = RavebridgePlay.Playing;
        if (player != tracked)
        {
            tracked = player;
            lastExperience.Clear();
            lastEnemy = null;
        }
        if (!player || !player.InRavebridge) return;

        foreach (var skill in CollectSkills)
        {
            var stat = player.Stats[skill];
            if (stat == null) continue;
            var exp = stat.Experience;
            if (lastExperience.TryGetValue(skill, out var before) && exp > before) Collect(player, skill.ToString(), null);
            lastExperience[skill] = exp;
        }

        var enemy = player.taskTarget as EnemyController;
        if (enemy) lastEnemy = enemy;
        if (lastEnemy && lastEnemy.Stats.IsDead)
        {
            Collect(player, null, lastEnemy.name.ToLowerInvariant());
            lastEnemy = null;
        }
    }

    /// <summary>
    ///     A kill by the hero (HeroController, the way Ravebridge is played since hero mode): the quests' collect
    ///     steps count it. <see cref="Tick"/> sees a kill only through the task's own target, which the hero's blows
    ///     never set, so nothing a quest asks from the goblins or the cows ever came: no cogs, no goblin armour, no
    ///     spice, no milk, no cowbells (a player on Discord, 2026-12-01: "don't seem to be dropping").
    /// </summary>
    public static void Killed(PlayerController player, EnemyController enemy)
    {
        if (enemy) Killed(player, enemy.name);
    }

    /// <summary>The same by the enemy's name (the tests call this).</summary>
    public static void Killed(PlayerController player, string enemyName)
    {
        if (!player || !player.InRavebridge || string.IsNullOrEmpty(enemyName) || Data == null || Data.quests == null) return;
        Collect(player, null, enemyName.ToLowerInvariant());
    }

    private static readonly Skill[] CollectSkills = { Skill.Woodcutting, Skill.Mining, Skill.Fishing, Skill.Farming, Skill.Gathering };

    private static void Collect(PlayerController player, string skill, string killed)
    {
        var state = StateOf(player);
        foreach (var quest in Data.quests)
        {
            var at = StepOf(state, quest.key);
            if (at <= 0 || at >= quest.steps.Count) continue;
            var step = quest.steps[at];
            if (step.type != "collect") continue;
            var matches = skill != null ? step.skill == skill : step.kill != null && killed != null && killed.Contains(step.kill);
            if (!matches || UnityEngine.Random.value > step.chance) continue;

            state.Items[step.item] = Count(state, step.item) + 1;
            Notice?.Invoke(string.Format(Localization.UI_RAVEBRIDGE_Q_FOUND, ItemName(step.item), Math.Min(Count(state, step.item), step.amount), step.amount));
            if (Count(state, step.item) >= step.amount) Advance(player, quest);
            else Save(player);
        }
    }
}
