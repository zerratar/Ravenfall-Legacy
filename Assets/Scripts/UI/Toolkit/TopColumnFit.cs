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
    /// panels showing, or two large ones (a raid or dungeon beside the tower's panel), the one that matters most now
    /// stays as it is and the others fold to a line or two each (the class <see cref="CompactClass"/>;
    /// ravenfall-hud.uss says what each panel keeps). What matters most follows the camera: on the tower's side the
    /// tower's panel, anywhere else the raid or the dungeon.
    /// </summary>
    public static class TopColumnCrowd
    {
        public const string CompactClass = "rf-top--compact";

        /// <summary>From this many panels showing, all but the main one fold; from two when both are large ones.</summary>
        public const int CrowdedFrom = 3;

        private static readonly List<VisualElement> showing = new List<VisualElement>();

        /// <summary>How many panels showed at the last look, and how many of them were folded (the tests read it).</summary>
        public static int Showing { get; private set; }
        public static int Folded { get; private set; }

        // What a panel is worth now: a guardian's fight or its countdown, then a raid or a dungeon, then an event on
        // the banana island (a treasure hunt, the regatta, the pirates), then the tower's panel, then the stream's quest.
        private static int Rank(VisualElement e, bool cameraInTower)
        {
            if (e.ClassListContains("rf-raid--tower-fight")) return 12;
            if (e.ClassListContains("rf-raid--tower")) return cameraInTower ? 11 : 4;
            if (e.name == "raid-hud") return 10;
            if (e.name == "dungeon-hud") return 8;
            if (e.ClassListContains("rf-mbar")) return 6;
            if (e.ClassListContains("rf-squest-bar")) return e.ClassListContains("rf-squest-bar--idle") ? 0 : 2;
            return -1;
        }

        // a large panel (several rows): two of them are a crowd already; the quest's pill is a small one
        private static bool Large(VisualElement e) => !e.ClassListContains("rf-squest-bar");

        public static void Apply(VisualElement column)
        {
            if (column == null) return;
            showing.Clear();
            VisualElement main = null;
            var best = -1;
            var large = 0;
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
                    continue;
                }
                // the quest's small pill with no quest running takes no room worth counting
                if (rank == 0) { if (e.ClassListContains(CompactClass)) e.RemoveFromClassList(CompactClass); continue; }
                showing.Add(e);
                if (Large(e)) large++;
                if (rank > best) { best = rank; main = e; }
            }
            var crowded = showing.Count >= CrowdedFrom || large >= 2;
            var folded = 0;
            foreach (var e in showing)
            {
                var fold = crowded && e != main;
                if (fold) folded++;
                if (e.ClassListContains(CompactClass) != fold) e.EnableInClassList(CompactClass, fold);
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
