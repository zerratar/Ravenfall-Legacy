using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// What each player away in the tower or a dungeon trained outside, kept in states/away-tasks.json for a restart. The
/// server saves what they do at the moment, which is their !tower or !dungeon skill there, so a restart in the middle of a
/// climb gave them that as their training (Lenszel on Discord, 2026-12-23: Farming was All again every day).
/// </summary>
public static class AwayTaskLog
{
    public sealed class Entry
    {
        public TaskType Task;
        public string Argument;
        public DateTime Saved;
    }

    private static Dictionary<Guid, Entry> entries;

    private static string FilePath => Path.Combine(Shinobytes.IO.Path.GameFolder, "states", "away-tasks.json");

    private static Dictionary<Guid, Entry> All()
    {
        if (entries != null) return entries;
        try
        {
            entries = File.Exists(FilePath) ? JsonConvert.DeserializeObject<Dictionary<Guid, Entry>>(File.ReadAllText(FilePath)) : null;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("The training of players in the tower could not be read: " + exc.Message);
        }
        entries ??= new Dictionary<Guid, Entry>();
        return entries;
    }

    public static void Set(PlayerController player, TaskType task, string argument)
    {
        if (!player || player.IsBot || task == TaskType.None) return;
        if (All().TryGetValue(player.Id, out var had) && had.Task == task && had.Argument == argument && (DateTime.UtcNow - had.Saved).TotalHours < 1) return;
        entries[player.Id] = new Entry { Task = task, Argument = argument, Saved = DateTime.UtcNow };
        Write();
    }

    /// <summary>The training from before the restart, once: it is the server's again after that.</summary>
    public static bool Take(Guid characterId, out Entry entry)
    {
        if (!All().TryGetValue(characterId, out entry)) return false;
        Remove(characterId);
        // older than a day: they have most likely played elsewhere since
        return (DateTime.UtcNow - entry.Saved).TotalHours < 24;
    }

    public static void Remove(Guid characterId)
    {
        if (All().Remove(characterId)) Write();
    }

    private static void Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(entries, Formatting.Indented));
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("The training of players in the tower could not be saved: " + exc.Message);
        }
    }
}
