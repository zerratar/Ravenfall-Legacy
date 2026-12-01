using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shinobytes.UI
{
    /// <summary>
    /// Keeps the top status column clear of the windows that stand at the screen's sides (the player list on the left,
    /// the player details on the right, or wherever the streamer dragged them). The column is centred on the screen;
    /// a wide panel in it (the tower panel grows with its text, and wider still with the floor map open) reached under
    /// the player details window, which covered its right edge. So while such a panel shows, the column is centred in
    /// the room the windows leave instead, and the panel is told how wide it may be.
    /// </summary>
    /// <summary>
    /// Keeps the top status column short when much is going on at once. A dungeon counting down, a treasure hunt, the
    /// stream's quest and the tower's panel each stood there at full size, one under the other, and together covered
    /// the upper half of the middle of the picture (a streamer's capture of v0.9.7, 2026-12-01). With three or more
    /// panels showing (the stream's quest has since moved to the bottom left corner), or just two (a raid or dungeon
    /// beside the tower's panel), the one that matters most now stays as it is and the others fold to a line or two each (the class <see cref="CompactClass"/>;
    /// ravenfall-hud.uss says what each panel keeps). What matters most follows the camera: on the tower's side the
    /// tower's panel, anywhere else the raid or the dungeon.
    /// The streamer may choose another: a click on a folded panel makes it the full one and folds the others (the
    /// owner, 2026-12-01), and a click on it again gives the choice back to the camera. The choice lasts while the
    /// panel shows and the column is crowded; a panel's own buttons work as before, folded or not.
    /// </summary>
    public static class TopColumnCrowd
    {
        public const string CompactClass = "rf-top--compact";

        /// <summary>From this many panels showing, all but the main one fold.</summary>
        public const int CrowdedFrom = 2;

        private static readonly List<VisualElement> showing = new List<VisualElement>();

        // the panel the streamer chose to see in full (a click on it while it was folded), or null: the camera's choice
        private static VisualElement pinned;
        // the panels that take that click, and how each took clicks before (most of the column lets them through)
        private static readonly Dictionary<VisualElement, PickingMode> picking = new Dictionary<VisualElement, PickingMode>();
        private static readonly HashSet<VisualElement> listening = new HashSet<VisualElement>();
        private static readonly List<VisualElement> stale = new List<VisualElement>();

        /// <summary>The panel the streamer chose to see in full, or null (the tests read it).</summary>
        public static VisualElement Pinned => pinned;

        // A click on a folded panel makes it the full one; on the chosen one again, the camera chooses again. Not a
        // click on one of the panel's own buttons (the tower's map, meters and camera work folded too), and nothing
        // else the panel does with a click happens with this one (the island bar's click during the pirates' raid).
        private static void Clicked(UnityEngine.UIElements.ClickEvent evt)
        {
            var panel = evt.currentTarget as VisualElement;
            if (panel == null || !picking.ContainsKey(panel)) return;
            for (var e = evt.target as VisualElement; e != null && e != panel; e = e.parent)
                if (e is Button) return;
            if (panel.ClassListContains(CompactClass)) pinned = panel;
            else if (pinned == panel) pinned = null;
            else return;
            evt.StopImmediatePropagation();
            Apply(panel.parent);
        }

        // a folded large panel and the chosen one take clicks; everything else is as it was
        private static void TakeClicks(VisualElement e, bool take)
        {
            if (take)
            {
                if (!picking.ContainsKey(e)) { picking[e] = e.pickingMode; e.pickingMode = PickingMode.Position; }
                if (listening.Add(e)) e.RegisterCallback<UnityEngine.UIElements.ClickEvent>(Clicked, TrickleDown.TrickleDown);
            }
            else if (picking.TryGetValue(e, out var before))
            {
                picking.Remove(e);
                e.pickingMode = before;
            }
        }

        /// <summary>How many panels showed at the last look, and how many of them were folded (the tests read it).</summary>
        public static int Showing { get; private set; }
        public static int Folded { get; private set; }

        // What a panel is worth now: a guardian's fight or its countdown, the tower's panel while the camera is on the
        // tower's side, then a raid or a dungeon, then an event on the banana island (a treasure hunt, the regatta, the
        // pirates), then the tower's panel seen from elsewhere.
        private static int Rank(VisualElement e, bool cameraInTower)
        {
            if (e.ClassListContains("rf-raid--tower-fight")) return 12;
            if (e.ClassListContains("rf-raid--tower")) return cameraInTower ? 11 : 4;
            if (e.name == "raid-hud") return 10;
            if (e.name == "dungeon-hud") return 8;
            if (e.ClassListContains("rf-mbar")) return 6;
            return -1;
        }

        public static void Apply(VisualElement column)
        {
            if (column == null) return;
            showing.Clear();
            VisualElement main = null;
            var best = -1;
            var tower = TowerManager.Instance;
            var cameraInTower = tower && tower.CameraInTower;
            for (var i = 0; i < column.childCount; i++)
            {
                var e = column[i];
                var rank = Rank(e, cameraInTower);
                if (rank < 0) continue;
                if (e.resolvedStyle.display == DisplayStyle.None)
                {
                    if (e.ClassListContains(CompactClass)) e.RemoveFromClassList(CompactClass);
                    TakeClicks(e, false);
                    continue;
                }
                showing.Add(e);
                if (rank > best) { best = rank; main = e; }
            }
            var crowded = showing.Count >= CrowdedFrom;
            // the streamer's choice, while it shows in a crowded column
            if (pinned != null && (!crowded || !showing.Contains(pinned))) pinned = null;
            if (pinned != null) main = pinned;
            var folded = 0;
            foreach (var e in showing)
            {
                var fold = crowded && e != main;
                if (fold) folded++;
                if (e.ClassListContains(CompactClass) != fold) e.EnableInClassList(CompactClass, fold);
                TakeClicks(e, fold || e == pinned);
            }
            // panels of a tree that is gone (a change of language builds a new one)
            if (picking.Count > 16 || listening.Count > 32)
            {
                stale.Clear();
                foreach (var e in listening) if (e.panel == null) stale.Add(e);
                foreach (var e in stale) { listening.Remove(e); picking.Remove(e); }
            }
            Showing = showing.Count;
            Folded = folded;
        }
    }

    public static class TopColumnFit
    {
        /// <summary>The gap kept between the column and a window beside it.</summary>
        public const float Margin = 16f;

        /// <summary>A window wider than this share of the screen is not one to step aside for (it covers the middle anyway).</summary>
        public const float WidestWindow = 0.45f;

        private static readonly List<VisualElement> windows = new List<VisualElement>();

        /// <summary>
        /// Moves the column sideways so that it stands between the windows that reach into its height, and answers the
        /// width that is free for it there (a panel wider than that has to give).
        /// </summary>
        public static float Apply(VisualElement column)
        {
            var panel = column?.panel;
            if (panel == null) return float.MaxValue;
            var root = panel.visualTree;
            var width = root.worldBound.width;
            var band = column.worldBound;
            if (float.IsNaN(width) || width <= 0f || float.IsNaN(band.height) || band.height <= 0f) return float.MaxValue;

            var left = 0f;
            var right = width;
            windows.Clear();
            root.Query<VisualElement>(className: "rf-window").ToList(windows);
            foreach (var window in windows)
            {
                if (!Shown(window)) continue;
                var box = window.worldBound;
                if (float.IsNaN(box.width) || box.width <= 1f || box.height <= 1f) continue;
                if (box.yMin >= band.yMax || box.yMax <= band.yMin) continue;
                if (box.width > width * WidestWindow) continue;
                if (box.center.x < width * 0.5f) left = Mathf.Max(left, box.xMax);
                else right = Mathf.Min(right, box.xMin);
            }

            var free = Mathf.Max(0f, right - left - 2f * Margin);
            var half = Mathf.Min(band.width, free) * 0.5f;
            var middle = width * 0.5f;
            // as near the screen's middle as the windows allow
            var centre = Mathf.Clamp(middle, left + Margin + half, Mathf.Max(left + Margin + half, right - Margin - half));
            var shift = Mathf.Round(centre - middle);
            column.style.translate = Mathf.Abs(shift) < 1f ? new StyleTranslate(StyleKeyword.Null) : new StyleTranslate(new Translate(shift, 0f));
            return free;
        }

        /// <summary>The column back in the middle of the screen (no wide panel shows).</summary>
        public static void Reset(VisualElement column)
        {
            if (column != null) column.style.translate = new StyleTranslate(StyleKeyword.Null);
        }

        private static bool Shown(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                var style = e.resolvedStyle;
                if (style.display == DisplayStyle.None || style.visibility == Visibility.Hidden) return false;
            }
            return element.resolvedStyle.opacity > 0.01f;
        }
    }
}
