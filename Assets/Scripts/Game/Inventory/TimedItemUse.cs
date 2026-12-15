using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RavenNest.Models;
using Stacking = RavenNest.Combat.EffectStacking;

/// <summary>
/// Using a potion, food or a scroll with an effect (v0.9.8.4a): the one path for !use, !ferry boost and auto use. Timed
/// effects stack (RavenNest.Combat.EffectStacking): another use while one runs adds 75% of its time, up to a cap. The server
/// decides and keeps an item that would change nothing; a weaker item over a stronger running effect is kept too, unless the
/// player uses it again within <see cref="SwapSeconds"/> to swap to it anyway (the owner, 2026-12-13: someone going away may
/// rather have a long weaker buff than a short strong one).
/// </summary>
public static class TimedItemUse
{
    public const float SwapSeconds = 30f;

    public enum Kind
    {
        Used,
        /// <summary>A stronger effect of the kind runs; the item was kept (a second use within SwapSeconds swaps).</summary>
        Weaker,
        /// <summary>The effect is at its cap; the item was kept.</summary>
        Full,
        NotNow,
        NoEffect,
    }

    public sealed class Outcome
    {
        public Kind Kind;
        public string Message;
        public object[] Args;

        /// <summary>The lasting effects the item gave (or that held it back): what auto use waits on.</summary>
        public List<StatusEffectType> Types = new List<StatusEffectType>();
    }

    // (character, item) -> until when a second use swaps a stronger running effect for the weaker item
    private static readonly Dictionary<(Guid, Guid), DateTime> swapOffers = new Dictionary<(Guid, Guid), DateTime>();

    public static bool IsFerryScroll(Item item) =>
        item != null && item.Type == ItemType.Scroll && item.Name.Contains("ferry", StringComparison.OrdinalIgnoreCase);

    /// <summary>Effects that end on their own and can be waited on (not an instant heal, damage or a teleport).</summary>
    public static bool Lasts(StatusEffectType type) =>
        type != StatusEffectType.Heal && type != StatusEffectType.Damage && type != StatusEffectType.TeleportToIsland
        && type != StatusEffectType.None;

    /// <param name="auto">Auto use never swaps a stronger effect away.</param>
    public static async Task<Outcome> UseAsync(GameManager game, PlayerController player, GameInventoryItem inventoryItem, bool auto = false)
    {
        var item = inventoryItem.Item;
        var key = (player.Id, item.Id);
        var now = DateTime.UtcNow;
        var replace = !auto && swapOffers.TryGetValue(key, out var until) && now < until;

        // what runs now, so the answer can say "now lasts" for an extended one
        var active = new HashSet<StatusEffectType>(player.GetStatusEffects().Where(x => !x.Expired).Select(x => x.Effect.Type));
        var ferryLeft = IsFerryScroll(item) && game.Ferry.IsFerryBoostActive ? game.Ferry.GetFerryBoostDuration() : 0d;
        if (ferryLeft > 0) active.Add(StatusEffectType.IncreasedFerrySpeed);

        var arg = Stacking.UseArg(ferryLeft, replace);
        var result = arg != null
            ? await game.RavenNest.Players.UseItemAsync(player.Id, inventoryItem.InstanceId, arg)
            : await game.RavenNest.Players.UseItemAsync(player.Id, inventoryItem.InstanceId);

        if (result == null || result.InventoryItemId == Guid.Empty)
        {
            return new Outcome { Kind = Kind.NotNow, Message = Localization.MSG_USE_ITEM_NOT_NOW, Args = new object[] { item.Name } };
        }

        var cap = Utility.FormatTime(TimeSpan.FromSeconds(Stacking.MaxSeconds));
        if (result.Outcome == "weaker" || result.Outcome == "full")
        {
            var held = result.Effects?.FirstOrDefault();
            var outcome = new Outcome { Kind = result.Outcome == "weaker" ? Kind.Weaker : Kind.Full };
            if (result.Effects != null) outcome.Types.AddRange(result.Effects.Select(x => x.Type));
            var time = held != null ? Utility.FormatTime(TimeSpan.FromSeconds(Math.Max(0, held.TimeLeft))) : "";
            var name = held != null ? Utility.AddSpacesToSentence(held.Type.ToString()) : item.Name;
            var percent = held != null ? UnityEngine.Mathf.FloorToInt(held.Amount * 100).ToString() : "";
            if (outcome.Kind == Kind.Weaker)
            {
                if (!auto) swapOffers[key] = now.AddSeconds(SwapSeconds);
                outcome.Message = Localization.MSG_USE_ITEM_EFFECT_WEAKER;
                outcome.Args = new object[] { percent, name, time, item.Name, (int)SwapSeconds };
            }
            else if (held != null && held.Type == StatusEffectType.IncreasedFerrySpeed)
            {
                outcome.Message = Localization.MSG_USE_ITEM_FERRY_FULL;
                outcome.Args = new object[] { cap, game.Ferry.GetRemainingBoostTime(), item.Name };
            }
            else
            {
                outcome.Message = Localization.MSG_USE_ITEM_EFFECT_FULL;
                outcome.Args = new object[] { name, cap, time, item.Name };
            }
            return outcome;
        }

        if (result.Effects == null || result.Effects.Count == 0)
        {
            return new Outcome { Kind = Kind.NoEffect, Message = Localization.MSG_USE_ITEM_NO_EFFECT, Args = new object[] { item.Name } };
        }

        swapOffers.Remove(key);
        if (!player.Inventory.FedByServer) player.Inventory.UpdateInventoryItem(result.InventoryItemId, result.NewStackAmount); // else the server's feed carries the change (server authority)

        // depending on item type, change the term.
        var message = Localization.MSG_USE_ITEM_USED;
        var startsWithVowel = Utility.IsVocal(item.Name.ToLower()[0]);

        // special case until its been corrected into a potion
        if (item.Name.Equals("red wine", StringComparison.OrdinalIgnoreCase) || item.Type == ItemType.Potion)
        {
            message = startsWithVowel ? Localization.MSG_USE_ITEM_DRANK_AN : Localization.MSG_USE_ITEM_DRANK_A;
        }
        else if (item.Type == ItemType.Food)
        {
            message = startsWithVowel ? Localization.MSG_USE_ITEM_ATE_AN : Localization.MSG_USE_ITEM_ATE_A;
        }

        var used = new Outcome { Kind = Kind.Used };
        var args = new List<object> { item.Name };

        if (result.Teleport)
        {
            var targetIsland = game.Islands.Get(result.EffectIsland);
            player.ferryHandler.CancelSetOff();
            player.teleportHandler.Teleport(targetIsland, true);
            message += " " + Localization.MSG_USE_ITEM_TELEPORTED;
            args.Add(result.EffectIsland.ToString());
        }

        for (int i = 0; i < result.Effects.Count; i++)
        {
            CharacterStatusEffect effect = result.Effects[i];
            if (Lasts(effect.Type)) used.Types.Add(effect.Type);

            if (effect.Type == StatusEffectType.IncreasedFerrySpeed)
            {
                var extended = active.Contains(StatusEffectType.IncreasedFerrySpeed);
                game.Ferry.ApplyFerryBoost(effect);
                message += " " + Indexed(extended ? Localization.MSG_USE_ITEM_FERRY_EXTENDED : Localization.MSG_USE_ITEM_FERRY_FASTER, i);
                args.Add(game.Ferry.GetRemainingBoostTime());
                continue;
            }

            if (effect.Type == StatusEffectType.TeleportToIsland)
            {
                // this is handled above.
                continue;
            }

            if (effect.Type == StatusEffectType.Heal)
            {
                var amount = player.ApplyInstantHealEffect(effect);
                message += " " + Indexed(Localization.MSG_USE_ITEM_HEALED, i);
                args.Add(amount.ToString());
                continue;
            }

            if (effect.Type == StatusEffectType.Damage)
            {
                var amount = player.ApplyInstantDamageEffect(effect);
                message += " " + Indexed(Localization.MSG_USE_ITEM_DAMAGED, i);
                args.Add(amount.ToString());
                continue;
            }

            var timeLeft = TimeSpan.FromSeconds(effect.TimeLeft);
            var proc = UnityEngine.Mathf.FloorToInt((float)effect.Amount * 100);
            if (effect.Type == StatusEffectType.HealOverTime)
            {
                message += " " + Indexed(Localization.MSG_USE_ITEM_HEAL_OVER_TIME, i);
                args.Add(proc.ToString().Replace(",", "."));
                args.Add(((int)timeLeft.TotalSeconds).ToString());
            }
            else
            {
                message += " " + Indexed(active.Contains(effect.Type) ? Localization.MSG_USE_ITEM_EFFECT_EXTENDED : Localization.MSG_USE_ITEM_GAINED_FOR, i);
                args.Add(proc.ToString().Replace(",", "."));
                args.Add(Utility.AddSpacesToSentence(effect.Type.ToString()));
                args.Add(Utility.FormatTime(timeLeft));
            }

            player.ApplyStatusEffect(effect);
        }

        player.UpdateEquipmentEffect();
        used.Message = message.Trim();
        used.Args = args.ToArray();
        return used;
    }

    private static readonly Regex PlaceholderName = new Regex(@"\{([A-Za-z0-9]+)\}", RegexOptions.Compiled);

    // The message is built from several sentences, each effect gets its own placeholder names
    // ({healthAmount0}, {healthAmount1}) so they stay unique within the one message.
    private static string Indexed(string format, int index)
    {
        return PlaceholderName.Replace(format, m => "{" + m.Groups[1].Value + index + "}");
    }
}
