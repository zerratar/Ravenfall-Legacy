using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
///     The tower's layouts lent to gates (dungeons from v0.9.8, docs/tower-worlds-proposal.md section 16): a gate loads
///     the layout of the floor it comes from as a place of its own, away from the tower's areas, through the tower's
///     one-scene-at-a-time loading so the two never take each other's scene. The gate runs it (GateRun); the tower
///     only loads and unloads it.
/// </summary>
public sealed partial class TowerManager
{
    /// <summary>
    ///     Where gate places stand, from the spot every layout scene is built on: east of it, where the tower's areas
    ///     (west, <see cref="SlotOffsets"/>) never are. Two, so a gate can open while the last one's scene goes.
    /// </summary>
    private static readonly Vector3[] GateOffsets = { new Vector3(1500f, 0f, 0f), new Vector3(3000f, 0f, 0f) };

    /// <summary>A layout scene a gate has loaded (or is loading).</summary>
    public sealed class GatePlace
    {
        public string Layout { get; internal set; }
        public string ScenePath { get; internal set; }
        public Scene Scene { get; internal set; }
        public TowerFloor Floor { get; internal set; }
        public int Slot { get; internal set; } = -1;
        public bool Loading { get; internal set; }
        public bool Unloading { get; internal set; }
        /// <summary>The load failed (no scene, or no floor in it).</summary>
        public bool Failed { get; internal set; }
        internal UnityEngine.AI.NavMeshDataInstance Nav;
    }

    private readonly List<GatePlace> gatePlaces = new List<GatePlace>();

    private bool IsGateScene(Scene scene)
    {
        foreach (var g in gatePlaces) if (g.Scene == scene) return true;
        return false;
    }

    private int FreeGateSlot()
    {
        for (var i = 0; i < GateOffsets.Length; i++)
        {
            var taken = false;
            foreach (var g in gatePlaces) if (g.Slot == i) { taken = true; break; }
            if (!taken) return i;
        }
        return -1;
    }

    private static void PlaceAt(Scene scene, Vector3 offset)
    {
        if (offset == Vector3.zero) return;
        foreach (var root in scene.GetRootGameObjects())
        {
            var active = root.activeSelf;
            if (active) root.SetActive(false);
            root.transform.position += offset;
            if (active) root.SetActive(true);
        }
    }

    /// <summary>
    ///     Loads a layout for a gate; <paramref name="done"/> is told when it is ready (or failed: then its Floor is
    ///     null). The place is left empty: the gate fills it (TowerFloor.Apply).
    /// </summary>
    public GatePlace LoadGatePlace(string layout, Action<GatePlace> done)
    {
        var place = new GatePlace { Layout = layout, ScenePath = ScenePath(layout), Loading = true };
        gatePlaces.Add(place);
        StartCoroutine(LoadGateRoutine(place, done));
        return place;
    }

    private IEnumerator LoadGateRoutine(GatePlace place, Action<GatePlace> done)
    {
        while (sceneLoading) yield return null;
        sceneLoading = true;
        while ((place.Slot = FreeGateSlot()) < 0) yield return null;
        var offset = GateOffsets[place.Slot];
        var scene = place.ScenePath;

        var arrived = default(Scene);
        var got = false;
        UnityEngine.Events.UnityAction<Scene, LoadSceneMode> onLoaded = (s, mode) =>
        {
            if (got || !IsScene(s, scene)) return;
            got = true;
            arrived = s;
            PlaceAt(s, offset);
        };
        SceneManager.sceneLoaded += onLoaded;

        AsyncOperation op = null;
        try
        {
#if UNITY_EDITOR
            op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
#endif
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Gate: could not load " + scene + ": " + exc.Message);
        }

        if (op != null)
        {
            while (!op.isDone) yield return null;
            yield return null;
        }
        SceneManager.sceneLoaded -= onLoaded;
        if (op != null && !got)
        {
            // not told: the newest loaded scene of the layout that neither an area nor a gate has
            for (var i = SceneManager.sceneCount - 1; i >= 0 && !got; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded || !IsScene(s, scene) || IsGateScene(s)) continue;
                var taken = false;
                foreach (var a in areas) if (a.Scene == s) { taken = true; break; }
                if (taken) continue;
                got = true;
                arrived = s;
                PlaceAt(s, offset);
            }
        }
        sceneLoading = false;

        TowerFloor floor = null;
        if (got)
        {
            foreach (var root in arrived.GetRootGameObjects())
            {
                floor = root.GetComponentInChildren<TowerFloor>(true);
                if (floor) break;
            }
        }
        place.Scene = arrived;
        place.Floor = floor;
        place.Loading = false;
        place.Failed = !floor;
        if (floor) AddGateNavMesh(place, floor);

        if (place.Unloading || !floor)
        {
            if (!place.Unloading) StartCoroutine(UnloadGateRoutine(place));
            if (!floor) Shinobytes.Debug.LogError("Gate: " + scene + " has no tower floor");
        }
        try { done?.Invoke(place); }
        catch (Exception exc) { Shinobytes.Debug.LogError("Gate: " + exc); }
    }

    // as AddNavMesh for the tower's areas: a second copy of a layout in the editor has no navmesh of its own
    private void AddGateNavMesh(GatePlace place, TowerFloor floor)
    {
        var surface = floor.GetComponentInChildren<Unity.AI.Navigation.NavMeshSurface>(true);
        if (!surface) return;
        if (surface.navMeshData)
        {
            navMeshes[place.ScenePath] = surface.navMeshData;
            return;
        }
        if (navMeshes.TryGetValue(place.ScenePath, out var data) && data)
            place.Nav = UnityEngine.AI.NavMesh.AddNavMeshData(data, surface.transform.position, surface.transform.rotation);
    }

    /// <summary>A gate is done with its place: its scene goes (after a load under way finishes).</summary>
    public void UnloadGatePlace(GatePlace place)
    {
        if (place == null || place.Unloading) return;
        StartCoroutine(UnloadGateRoutine(place));
    }

    private IEnumerator UnloadGateRoutine(GatePlace place)
    {
        place.Unloading = true;
        while (place.Loading) yield return null;
        if (place.Nav.valid) place.Nav.Remove();
        if (place.Scene.IsValid() && place.Scene.isLoaded)
        {
            var op = SceneManager.UnloadSceneAsync(place.Scene);
            while (op != null && !op.isDone) yield return null;
        }
        gatePlaces.Remove(place);
        var cleanup = UnityEngine.Resources.UnloadUnusedAssets();
        while (!cleanup.isDone) yield return null;
    }
}
