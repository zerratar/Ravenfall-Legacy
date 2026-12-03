using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// A board with the thank-you list on it (<see cref="PatronThanks"/>): the Thank You board in the tavern, names
/// grouped by the highest tier each had, and the Founders' Wall on Home's town hall plaza, the names carved in rows.
/// Made by tools/easter-eggs/world-gags.cs into the World Gags prefab, outside the silly scenes: a thank-you shows
/// whatever the Silly surprises setting says. While the server has given no list, the board keeps its thank-you line.
/// </summary>
public sealed class PatronBoard : MonoBehaviour
{
    public enum Kind { Tavern, Wall }

    public Kind Style;
    public TMPro.TextMeshPro Title;
    public TMPro.TextMeshPro Names;
    [Tooltip("How many names fit on a page; a longer list turns through its pages, so everyone is shown in turn.")]
    public int MaxNames = 60;
    [Tooltip("Seconds a page stays up.")]
    public float PageSeconds = 15f;

    [Header("Following the town hall (the Founders' Wall)")]
    [Tooltip("Stand where the town hall's plaza is, moved and turned with it, at this offset from the hall in its own turn.")]
    public bool FollowTownHall;
    public Vector3 HallOffset;
    public float HallYaw;

    private int shownVersion = -1;
    private int page;
    private float nextPage;
    private float nextLook;
    private TownHallManager hall;
    private Vector3 hallAt;
    private float hallTurn = float.NaN;

    private void OnEnable()
    {
        shownVersion = -1;
        nextLook = 0f;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + 2f;
        PatronThanks.Tick();
        if (shownVersion != PatronThanks.Version) { page = 0; nextPage = Time.unscaledTime + PageSeconds; Write(); }
        else if (Time.unscaledTime >= nextPage && PatronThanks.List.Count > MaxNames)
        {
            nextPage = Time.unscaledTime + PageSeconds;
            page++;
            Write();
        }
        if (FollowTownHall) Follow();
    }

    /// <summary>The list onto the board in the game's language.</summary>
    public void Write()
    {
        shownVersion = PatronThanks.Version;
        var list = PatronThanks.List;
        if (Title) Title.text = Style == Kind.Wall ? Localization.UI_THANKS_WALL_TITLE : Localization.UI_THANKS_BOARD_TITLE;
        if (!Names) return;
        if (list.Count == 0)
        {
            Names.text = Localization.UI_THANKS_BOARD_EMPTY;
            return;
        }
        var named = new List<RavenNest.Models.PatreonThanks>();
        foreach (var t in list) if (t != null && !string.IsNullOrEmpty(t.Name)) named.Add(t);
        var pages = Mathf.Max(1, (named.Count + MaxNames - 1) / MaxNames);
        page %= pages;
        var wall = Style == Kind.Wall;
        var sb = new StringBuilder();
        var tier = -1;
        var row = new List<string>();
        void EndRow()
        {
            if (row.Count == 0) return;
            sb.Append(string.Join(wall ? "   " : "  ·  ", row)).Append('\n');
            row.Clear();
        }
        for (var i = page * MaxNames; i < named.Count && i < (page + 1) * MaxNames; ++i)
        {
            var t = named[i];
            if (t.Tier != tier)
            {
                EndRow();
                tier = t.Tier;
                var title = tier > 0 && !string.IsNullOrEmpty(t.TierName) ? t.TierName : Localization.UI_THANKS_SUPPORTERS;
                var colored = "<color=#" + ColorUtility.ToHtmlStringRGB(PatronThanks.TierColor(tier)) + ">" + title + "</color>";
                // the wall gives each tier a line of its own; the tavern's smaller board puts it in front of the names
                if (wall) sb.Append("<size=125%>").Append(colored).Append("</size>\n");
                else sb.Append(colored).Append(":  ");
            }
            var name = Escape(t.Name);
            if (t.Active) name += " <color=#ff7a8a>♥</color>";
            if (!wall && t.Since > 0) name += " <size=72%><color=#b9a98a>" + string.Format(Localization.UI_THANKS_SINCE, t.Since) + "</color></size>";
            // a name and its year never part at a line's end
            row.Add("<nobr>" + name + "</nobr>");
            if (wall && row.Count >= 4) EndRow();
        }
        EndRow();
        // a longer list turns through its pages (Update)
        if (pages > 1) sb.Append("<size=70%><color=#b9a98a>").Append(string.Format(Localization.UI_THANKS_PAGE, page + 1, pages)).Append("</color></size>");
        Names.text = sb.ToString().TrimEnd('\n');
    }

    private static string Escape(string name) => name.Replace("<", "").Replace(">", "");

    /// <summary>Stands by the town hall where it is now (a streamer can move it), on the ground there.</summary>
    private void Follow()
    {
        if (!hall) hall = FindAnyObjectByType<TownHallManager>();
        if (!hall) return;
        var at = hall.HallPosition;
        var turn = hall.HallRotation;
        if ((at - hallAt).sqrMagnitude < 0.01f && Mathf.Approximately(turn, hallTurn)) return;
        hallAt = at;
        hallTurn = turn;
        var rot = Quaternion.Euler(0f, turn, 0f);
        var spot = at + rot * HallOffset;
        if (Physics.Raycast(spot + Vector3.up * 6f, Vector3.down, out var hit, 14f, ~0, QueryTriggerInteraction.Ignore)) spot.y = hit.point.y;
        transform.SetPositionAndRotation(spot, rot * Quaternion.Euler(0f, HallYaw, 0f));
    }
}
