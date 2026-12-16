using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RavenNest.Models;
using UnityEngine;

/// <summary>
/// !auto use (v0.9.8.4a; players with hundreds of scrolls, the owner 2026-12-09 and 2026-12-13): one item at a time, again
/// and again. A raid or dungeon scroll starts its event whenever nothing else runs (after the usual gap between events, so
/// a scroll used by hand always goes first, and players take turns); a potion, food or ferry scroll is used again when its
/// effect runs out. Every use goes through the server like a typed one (ScrollEventStarter, TimedItemUse); the game only
/// keeps what each player asked for (states/auto-use.json), never items.
/// </summary>
public static class AutoUseManager
{
    /// <summary>The most one queue entry uses ("all" means this many).</summary>
    public const int MaxCount = 50;

    private const float TickSeconds = 2f;
    private const float SaveEvery = 30f;

    /// <summary>A player who left is forgotten after this (a restart brings them back first).</summary>
    private static readonly TimeSpan GoneFor = TimeSpan.FromMinutes(10);

    public enum Kind { Raid, Dungeon, Item }

    public sealed class Entry
    {
        public Guid CharacterId;
        public Kind Kind;
        public Guid ItemId;
        public string ItemName;
        public ItemCategory Category;
        public int Limit;
        public int Used;
        public int Errors;

        /// <summary>The lasting effects the item gave last time: it is used again once none of them runs.</summary>
        public List<StatusEffectType> Types = new List<StatusEffectType>();
        public DateTime NextTryUtc;
        public DateTime LastSeenUtc = DateTime.UtcNow;
    }

    private sealed class State
    {
        public List<Entry> Entries = new List<Entry>();
    }

    private static JsonStore<State> store;
    private static State state;
    private static float nextTick;
    private static float nextSave;
    private static bool dirty;
    private static bool busy;

    // the website shows what is on: the server gets the whole list on a change, and again now and then (it only remembers it a while)
    private const float ReportCheckEvery = 10f;
    private const float ReportAgainAfter = 300f;
    private static float nextReportCheck;
    private static float lastReport;
    private static string reported = "";
    private static bool reporting;

    public static IReadOnlyList<Entry> EntriesOf(Guid characterId)
    {
        Load();
        return state.Entries.Where(x => x.CharacterId == characterId).ToList();
    }

    public static void Update(GameManager game)
    {
        if (Time.unscaledTime < nextTick) return;
        nextTick = Time.unscaledTime + TickSeconds;
        Load();
        if (dirty && Time.unscaledTime >= nextSave) Save();
        Report(game);
        if (busy || state.Entries.Count == 0 || !game || game.RavenNest == null) return;
        if (PlayerSettings.Instance.DisableAutoUse.GetValueOrDefault()) return; // queued ones wait until it is on again

        var now = DateTime.UtcNow;
        foreach (var entry in state.Entries.ToList())
        {
            var player = game.Players.GetPlayerById(entry.CharacterId);
            if (!player)
            {
                if (now - entry.LastSeenUtc > GoneFor) Remove(entry);
                continue;
            }

            entry.LastSeenUtc = now;
            if (now < entry.NextTryUtc) continue;

            if (entry.Kind == Kind.Item)
            {
                if (!Due(game, player, entry)) continue;
                busy = true;
                _ = UseItemAsync(game, player, entry);
                return;
            }

            var can = entry.Kind == Kind.Raid ? ScrollEventStarter.CanStartRaid(game, true) : ScrollEventStarter.CanStartDungeon(game, true);
            if (can != ScrollStartResult.Ok) continue;
            busy = true;
            _ = StartScrollAsync(game, player, entry);
            return;
        }
    }

    private static async void Report(GameManager game)
    {
        if (reporting || Time.unscaledTime < nextReportCheck) return;
        nextReportCheck = Time.unscaledTime + ReportCheckEvery;
        if (!game || game.RavenNest == null || !game.RavenNest.SessionStarted) return;

        // switched off by the streamer: nothing is used, so nothing is shown
        var entries = PlayerSettings.Instance.DisableAutoUse.GetValueOrDefault()
            ? new List<Entry>()
            : state.Entries.Where(x => game.Players.GetPlayerById(x.CharacterId)).ToList();
        var list = string.Join(";", entries.Select(x => x.CharacterId + "," + (int)x.Kind + "," + x.ItemId + "," + x.Used + "," + x.Limit));
        if (list == reported && (list.Length == 0 || Time.unscaledTime - lastReport < ReportAgainAfter)) return;

        reporting = true;
        try
        {
            var ok = await game.RavenNest.Players.ReportAutoUseAsync(new RavenNest.SDK.Endpoints.AutoUseReport
            {
                Entries = entries.Select(x => new RavenNest.SDK.Endpoints.AutoUseReportEntry
                {
                    CharacterId = x.CharacterId,
                    Kind = (int)x.Kind,
                    ItemId = x.ItemId,
                    Used = x.Used,
                    Limit = x.Limit
                }).ToArray()
            });
            if (ok)
            {
                reported = list;
                lastReport = Time.unscaledTime;
            }
            else nextReportCheck = Time.unscaledTime + 60f;
        }
        catch (Exception exc)
        {
            // only the website misses it: try again in a while
            nextReportCheck = Time.unscaledTime + 60f;
            Shinobytes.Debug.LogWarning("Auto use could not be reported: " + exc.Message);
        }
        finally
        {
            reporting = false;
        }
    }

    /// <summary>Whether an item entry's effect has run out.</summary>
    private static bool Due(GameManager game, PlayerController player, Entry entry)
    {
        if (entry.Types.Contains(StatusEffectType.IncreasedFerrySpeed)) return !game.Ferry.IsFerryBoostActive;
        // resting trains nothing, so exp food and potions ran out unused (Discord 2026-12-13): wait until it ends
        if (player.onsenHandler && player.onsenHandler.InOnsen) return false;
        if (entry.Types.Count == 0) return entry.Used == 0; // never used yet: now; nothing lasting: never again (stopped on use)
        var running = player.GetStatusEffects().Where(x => !x.Expired).Select(x => x.Effect.Type);
        return !running.Any(entry.Types.Contains);
    }

    private static async Task UseItemAsync(GameManager game, PlayerController player, Entry entry)
    {
        try
        {
            var item = player.Inventory.GetInventoryItemsOfCategory(entry.Category).FirstOrDefault(x => x.Item.Id == entry.ItemId);
            if (item == null)
            {
                Finish(game, player, entry, Localization.MSG_AUTO_USE_OUT, entry.ItemName, entry.Used);
                return;
            }

            var outcome = await TimedItemUse.UseAsync(game, player, item, auto: true);
            switch (outcome.Kind)
            {
                case TimedItemUse.Kind.Used:
                    entry.Errors = 0;
                    entry.Used++;
                    entry.Types = outcome.Types.Where(TimedItemUse.Lasts).ToList();
                    if (entry.Types.Count == 0) { Finish(game, player, entry, Localization.MSG_AUTO_USE_NO_EFFECT, entry.ItemName); return; }
                    if (entry.Used >= entry.Limit) { Finish(game, player, entry, Localization.MSG_AUTO_USE_DONE, entry.Used, entry.ItemName); return; }
                    entry.NextTryUtc = DateTime.UtcNow.AddSeconds(5);
                    break;

                // a stronger effect of the kind runs (from something else), or it is full: wait and look again
                case TimedItemUse.Kind.Weaker:
                case TimedItemUse.Kind.Full:
                    if (outcome.Types.Count > 0) entry.Types = outcome.Types.Where(TimedItemUse.Lasts).ToList();
                    entry.NextTryUtc = DateTime.UtcNow.AddSeconds(60);
                    break;

                case TimedItemUse.Kind.NoEffect:
                    Finish(game, player, entry, Localization.MSG_AUTO_USE_NO_EFFECT, entry.ItemName);
                    return;

                default:
                    Failed(game, player, entry);
                    break;
            }
            dirty = true;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Auto use of " + entry.ItemName + " failed: " + exc);
            Failed(game, player, entry);
        }
        finally
        {
            busy = false;
        }
    }

    private static async Task StartScrollAsync(GameManager game, PlayerController player, Entry entry)
    {
        try
        {
            var number = entry.Used + 1;
            void Started(bool joined) => game.RavenBot?.SendReply(player, Localization.MSG_AUTO_USE_SCROLL_USED, entry.ItemName, number, entry.Limit);
            var result = entry.Kind == Kind.Raid
                ? await ScrollEventStarter.StartRaidAsync(game, player, true, Started)
                : await ScrollEventStarter.StartDungeonAsync(game, player, true, Started);

            switch (result)
            {
                case ScrollStartResult.Ok:
                    entry.Errors = 0;
                    entry.Used++;
                    // to the back of the line, so one player's hundred scrolls do not shut the others out
                    state.Entries.Remove(entry);
                    state.Entries.Add(entry);
                    if (entry.Used >= entry.Limit) Finish(game, player, entry, Localization.MSG_AUTO_USE_DONE, entry.Used, entry.ItemName);
                    break;

                case ScrollStartResult.NoScrolls:
                    Finish(game, player, entry, Localization.MSG_AUTO_USE_OUT, entry.ItemName, entry.Used);
                    break;

                case ScrollStartResult.ServerError:
                    Failed(game, player, entry);
                    break;

                // given back, or something else started first: the next tick looks again
                default:
                    entry.NextTryUtc = DateTime.UtcNow.AddSeconds(30);
                    break;
            }
            dirty = true;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Auto use of " + entry.ItemName + " failed: " + exc);
            Failed(game, player, entry);
        }
        finally
        {
            busy = false;
        }
    }

    private static void Failed(GameManager game, PlayerController player, Entry entry)
    {
        entry.Errors++;
        entry.NextTryUtc = DateTime.UtcNow.AddSeconds(30);
        if (entry.Errors >= 3) Finish(game, player, entry, Localization.MSG_AUTO_USE_FAILED, entry.ItemName, entry.Used);
        dirty = true;
    }

    private static void Finish(GameManager game, PlayerController player, Entry entry, string format, params object[] args)
    {
        Remove(entry);
        if (player) game.RavenBot?.SendReply(player, format, args);
    }

    private static void Remove(Entry entry)
    {
        state.Entries.Remove(entry);
        dirty = true;
    }

    // ------------------------------------------------------------------ the chat command

    /// <summary>
    /// !auto use raid scroll 50, !auto use great strength potion all, !auto use stop, !auto use raid stop, !auto use status,
    /// !auto use clear (the streamer and moderators: everyone's). Also !raid start 50 and !dungeon start 50 through the bot.
    /// </summary>
    public static void Command(GameManager game, PlayerController player, string query, GameMessage gm, GameClient client)
    {
        Load();
        var words = (query ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList();
        if (words.Count == 0 || (words.Count == 1 && words[0].Equals("status", StringComparison.OrdinalIgnoreCase)))
        {
            Status(player, gm, client);
            return;
        }

        var first = words[0].ToLowerInvariant();
        var last = words[words.Count - 1].ToLowerInvariant();
        if (first == "clear" && words.Count == 1 && (gm.Sender.IsBroadcaster || gm.Sender.IsModerator || gm.Sender.IsGameAdministrator || gm.Sender.IsGameModerator))
        {
            var count = state.Entries.Count;
            state.Entries.Clear();
            dirty = true;
            Save();
            client.SendReply(gm, Localization.MSG_AUTO_USE_CLEARED, player.PlayerName, count);
            return;
        }

        if (IsStop(first) || IsStop(last))
        {
            var what = string.Join(" ", words.Where(x => !IsStop(x.ToLowerInvariant())));
            var mine = state.Entries.Where(x => x.CharacterId == player.Id && (what.Length == 0 || Matches(x, what))).ToList();
            if (mine.Count == 0)
            {
                client.SendReply(gm, Localization.MSG_AUTO_USE_NONE);
                return;
            }
            foreach (var e in mine) state.Entries.Remove(e);
            dirty = true;
            Save();
            client.SendReply(gm, Localization.MSG_AUTO_USE_STOPPED, List(mine));
            return;
        }

        if (PlayerSettings.Instance.DisableAutoUse.GetValueOrDefault())
        {
            client.SendReply(gm, Localization.MSG_AUTO_USE_DISABLED);
            return;
        }

        // the count: a number or all/max at the end, none means as many as allowed
        var limit = MaxCount;
        if (last == "all" || last == "max") words.RemoveAt(words.Count - 1);
        else if (int.TryParse(last, out var n)) { limit = Mathf.Clamp(n, 1, MaxCount); words.RemoveAt(words.Count - 1); }
        var name = string.Join(" ", words);
        var lower = name.ToLowerInvariant();

        Entry entry;
        if (lower.Contains("raid"))
        {
            entry = new Entry { Kind = Kind.Raid, ItemName = "Raid Scroll", Category = ItemCategory.Scroll };
        }
        else if (lower.Contains("dungeon"))
        {
            entry = new Entry { Kind = Kind.Dungeon, ItemName = "Dungeon Scroll", Category = ItemCategory.Scroll };
        }
        else
        {
            var resolver = game.gameObject.GetComponent<IoCContainer>().Resolve<IItemResolver>();
            var found = resolver.ResolveTradeQuery(name, parsePrice: false, parseUsername: false, parseAmount: false, playerToSearch: player);
            if (found.SuggestedItemNames != null && found.SuggestedItemNames.Length > 0)
            {
                client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND_SUGGEST, name, string.Join(", ", found.SuggestedItemNames));
                return;
            }
            if (found.Item == null)
            {
                client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND, name);
                return;
            }
            if (found.InventoryItem == null)
            {
                client.SendReply(gm, Localization.MSG_ITEM_NOT_OWNED, found.Item.Name);
                return;
            }

            var item = found.Item;
            var usable = item.Type == ItemType.Potion || item.Type == ItemType.Food || TimedItemUse.IsFerryScroll(item);
            if (!usable || item.Name.Contains("tome", StringComparison.OrdinalIgnoreCase))
            {
                client.SendReply(gm, Localization.MSG_AUTO_USE_CANNOT, item.Name);
                return;
            }
            entry = new Entry { Kind = Kind.Item, ItemId = item.Id, ItemName = item.Name, Category = item.Category };
            if (TimedItemUse.IsFerryScroll(item)) entry.Types.Add(StatusEffectType.IncreasedFerrySpeed);
        }

        entry.CharacterId = player.Id;
        entry.Limit = limit;
        state.Entries.RemoveAll(x => x.CharacterId == player.Id && x.Kind == entry.Kind && x.ItemId == entry.ItemId);
        state.Entries.Add(entry);
        dirty = true;
        Save();
        client.SendReply(gm, entry.Kind == Kind.Item ? Localization.MSG_AUTO_USE_ON_ITEM : Localization.MSG_AUTO_USE_ON_SCROLL, limit, entry.ItemName);
    }

    public static void Stop(PlayerController player, GameMessage gm, GameClient client)
    {
        Load();
        var mine = state.Entries.Where(x => x.CharacterId == player.Id).ToList();
        if (mine.Count == 0)
        {
            client.SendReply(gm, Localization.MSG_AUTO_USE_NONE);
            return;
        }
        foreach (var e in mine) state.Entries.Remove(e);
        dirty = true;
        Save();
        client.SendReply(gm, Localization.MSG_AUTO_USE_STOPPED, List(mine));
    }

    public static void Status(PlayerController player, GameMessage gm, GameClient client)
    {
        var mine = EntriesOf(player.Id);
        if (mine.Count == 0) client.SendReply(gm, Localization.MSG_AUTO_USE_NONE);
        else client.SendReply(gm, Localization.MSG_AUTO_USE_STATUS, List(mine));
    }

    private static bool IsStop(string word) => word == "stop" || word == "off" || word == "end" || word == "cancel";

    private static bool Matches(Entry entry, string what)
    {
        var w = what.ToLowerInvariant();
        if (entry.Kind == Kind.Raid) return w.Contains("raid");
        if (entry.Kind == Kind.Dungeon) return w.Contains("dungeon");
        return entry.ItemName.IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0 || what.IndexOf(entry.ItemName, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string List(IEnumerable<Entry> entries) =>
        string.Join(", ", entries.Select(e => Localization.MSG_AUTO_USE_ENTRY
            .Replace("{itemName}", e.ItemName).Replace("{used}", e.Used.ToString()).Replace("{total}", e.Limit.ToString())));

    // ------------------------------------------------------------------ keeping it over a restart

    private static void Load()
    {
        if (state != null) return;
        try
        {
            store = JsonStore<State>.Create("auto-use");
            state = store.Get() ?? new State();
            state.Entries ??= new List<Entry>();
            var now = DateTime.UtcNow;
            foreach (var e in state.Entries) e.LastSeenUtc = now; // the players come back after the restart
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("Auto use could not be loaded: " + exc.Message);
            state = new State();
        }
    }

    public static void Save()
    {
        nextSave = Time.unscaledTime + SaveEvery;
        if (state == null || store == null) return;
        try
        {
            store.Save(state);
            dirty = false;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("Auto use could not be saved: " + exc.Message);
        }
    }
}
