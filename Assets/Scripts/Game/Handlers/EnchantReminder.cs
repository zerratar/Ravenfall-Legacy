using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Tells players in chat when they can enchant again (asked for on Discord, Admiral_Ner, 2026-12-22). The streamer turns it
/// off under Messages in the settings. Known from their own !enchant here, kept in states/enchant-ready.json for a restart,
/// and asked of the server once before it is said: they may have enchanted in another stream or paid to clear it. Several
/// ready at about the same time share a line.
/// </summary>
public static class EnchantReminder
{
    public const string Setting = "EnchantReady";

    /// <summary>Cooldowns shorter than this are not worth a line.</summary>
    private const double MinSeconds = 60;
    /// <summary>The first one ready waits this long for others.</summary>
    private const double GatherSeconds = 10;
    /// <summary>Somebody away this long after it was ready is not told anymore.</summary>
    private const double ForgetMinutes = 30;
    private const int NamesPerLine = 10;
    private const float CheckEvery = 2f;

    private static Dictionary<Guid, DateTime> ready;
    private static float nextCheck;
    private static bool busy;

    private static string FilePath => Path.Combine(Shinobytes.IO.Path.GameFolder, "states", "enchant-ready.json");

    /// <summary>The cooldown as the server just said it; null or past for none.</summary>
    public static void Set(PlayerController player, DateTime? until)
    {
        if (!player || player.IsBot) return;
        if (until == null || (until.Value - DateTime.UtcNow).TotalSeconds < MinSeconds) { Forget(player.Id); return; }
        All()[player.Id] = until.Value;
        Write();
    }

    /// <summary>No cooldown anymore: cleared for coins.</summary>
    public static void Forget(Guid characterId)
    {
        if (All().Remove(characterId)) Write();
    }

    /// <summary>Called every frame; looks every couple of seconds.</summary>
    public static void Update(GameManager game)
    {
        if (busy || Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + CheckEvery;
        if (All().Count == 0 || !game || game.Players == null || game.RavenBot == null || !game.RavenBot.IsConnected) return;
        var now = DateTime.UtcNow;
        var old = ready.Where(x => (now - x.Value).TotalMinutes > ForgetMinutes).Select(x => x.Key).ToList();
        foreach (var id in old) ready.Remove(id);
        if (old.Count > 0) Write();

        // those in the game: somebody who left hears it when they are back
        var due = ready.Where(x => x.Value <= now).Select(x => (Player: game.Players.GetPlayerById(x.Key), At: x.Value)).Where(x => x.Player).ToList();
        if (due.Count == 0 || due.All(x => (now - x.At).TotalSeconds < GatherSeconds)) return;
        Tell(game, due.Select(x => x.Player).ToList());
    }

    private static async void Tell(GameManager game, List<PlayerController> players)
    {
        busy = true;
        try
        {
            var told = new List<PlayerController>();
            var on = SettingsApplier.BotMessageEnabled(Setting);
            foreach (var player in players)
            {
                if (!player) continue;
                var id = player.Id;
                var was = All().TryGetValue(id, out var at) ? at : default;
                var result = on ? await game.RavenNest.Players.GetEnchantmentCooldownAsync(id) : null;
                // enchanted again while the server answered: that cooldown is a new one
                if (!All().TryGetValue(id, out var now) || now != was) continue;
                if (on && result == null)
                {
                    nextCheck = Time.unscaledTime + 30f; // no answer from the server: once more in a while
                    continue;
                }
                if (result?.Cooldown != null && (result.Cooldown.Value - DateTime.UtcNow).TotalSeconds > 5)
                {
                    ready[id] = result.Cooldown.Value; // enchanted in another stream since: then
                    continue;
                }
                ready.Remove(id);
                if (on && player && player.clanHandler && player.clanHandler.InClan) told.Add(player);
            }
            Write();

            if (told.Count == 1) game.RavenBot.SendReply(told[0], Localization.MSG_ENCHANT_READY);
            else
                for (var i = 0; i < told.Count; i += NamesPerLine)
                    game.RavenBot.Announce(Localization.MSG_ENCHANT_READY_MANY, string.Join(", ", told.Skip(i).Take(NamesPerLine).Where(p => p).Select(p => "@" + p.PlayerName)));
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("EnchantReminder: " + exc);
        }
        finally
        {
            busy = false;
        }
    }

    private static Dictionary<Guid, DateTime> All()
    {
        if (ready != null) return ready;
        try
        {
            ready = File.Exists(FilePath) ? JsonConvert.DeserializeObject<Dictionary<Guid, DateTime>>(File.ReadAllText(FilePath)) : null;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("The enchanting cooldowns could not be read: " + exc.Message);
        }
        ready ??= new Dictionary<Guid, DateTime>();
        return ready;
    }

    private static void Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(ready, Formatting.Indented));
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("The enchanting cooldowns could not be saved: " + exc.Message);
        }
    }
}
