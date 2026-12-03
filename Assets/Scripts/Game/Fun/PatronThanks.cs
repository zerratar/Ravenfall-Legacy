using System;
using System.Collections.Generic;
using RavenNest.Models;
using UnityEngine;

/// <summary>
/// The thank-you list (the owner, 2026-12-03: "I do want to give back to all my patreons one way or another"): everyone
/// who supports or has supported Ravenfall on Patreon, as the server gives it (api/patreon/thanks), by the Twitch name
/// of their Ravenfall account. Never an amount and never a Patreon name; a patron can take their name off on the
/// website. It feeds the tavern's Thank You board and the Founders' Wall on Home (<see cref="PatronBoard"/>), and the
/// barkeep's toast when a patron's character joins (<see cref="Joined"/>, once a session for each).
/// </summary>
public static class PatronThanks
{
    /// <summary>How often the list is asked for again.</summary>
    public const float AskEverySeconds = 3f * 60f * 60f;

    private static PatreonThanks[] list = Array.Empty<PatreonThanks>();
    private static readonly HashSet<Guid> toasted = new HashSet<Guid>();
    // joined before the first list came (it is asked for 20 s into the session): toasted when it comes
    private static readonly List<PlayerController> early = new List<PlayerController>();
    private static float due = 20f;
    private static bool asking;

    /// <summary>The list as the server last gave it: highest tier first, then the most support within it.</summary>
    public static IReadOnlyList<PatreonThanks> List => list;

    /// <summary>Counts up each time a new list arrives, for the boards to see they should write it again.</summary>
    public static int Version { get; private set; }

    /// <summary>The colour of a tier's name on the boards.</summary>
    public static Color TierColor(int tier)
    {
        switch (tier)
        {
            case 5: return new Color(0.86f, 0.82f, 1f);    // Phantom
            case 4: return new Color(0.86f, 0.58f, 1f);    // Abraxas
            case 3: return new Color(1f, 0.46f, 0.38f);    // Dragon
            case 2: return new Color(0.44f, 0.86f, 0.95f); // Rune
            case 1: return new Color(0.70f, 0.80f, 0.92f); // Mithril
            default: return new Color(0.97f, 0.91f, 0.74f);
        }
    }

    /// <summary>Asked by the boards now and then: asks the server when it is time.</summary>
    public static void Tick()
    {
        if (asking || Time.unscaledTime < due) return;
        var game = GameManager.Instance;
        if (!game || game.RavenNest == null || !game.RavenNest.SessionStarted) return;
        Ask(game);
    }

    private static async void Ask(GameManager game)
    {
        asking = true;
        due = Time.unscaledTime + AskEverySeconds;
        try
        {
            var got = await game.RavenNest.Patreon.ThanksAsync();
            if (got != null)
            {
                list = got;
                Version++;
                var waiting = early.ToArray();
                early.Clear();
                foreach (var p in waiting) Joined(p);
            }
        }
        catch (Exception exc)
        {
            // an older server has no such list: the boards keep their thank-you line
            Shinobytes.Debug.Log("PatronThanks: no list from the server (" + exc.Message + ")");
            due = Time.unscaledTime + 10f * 60f;
        }
        finally
        {
            asking = false;
        }
    }

    /// <summary>The name on the list for a user, or null.</summary>
    public static PatreonThanks Find(Guid userId)
    {
        if (userId == Guid.Empty) return null;
        foreach (var t in list) if (t != null && t.UserId == userId) return t;
        return null;
    }

    /// <summary>
    /// A character joined (not a restore at the start, not a bot): a patron, now or before, gets a toast from the
    /// barkeep while the tavern is open, and a "Cheers!" over their head. Once a session for each account.
    /// </summary>
    public static void Joined(PlayerController player)
    {
        if (!player || player.IsBot) return;
        if (Version == 0) { if (!early.Contains(player)) early.Add(player); return; }
        var thanks = Find(player.UserId);
        if (thanks == null || !toasted.Add(player.UserId)) return;
        var barkeep = TavernNpc.Find(TavernNpc.NpcRole.Barkeep);
        if (barkeep && barkeep.isActiveAndEnabled)
            barkeep.Say(string.Format(thanks.Active ? Localization.UI_THANKS_TOAST : Localization.UI_THANKS_TOAST_FORMER, thanks.Name), 8f);
        SillySurprises.Say(player.transform, Localization.UI_THANKS_CHEERS, SillySurprises.FindColor, 1.8f, always: true);
    }
}
