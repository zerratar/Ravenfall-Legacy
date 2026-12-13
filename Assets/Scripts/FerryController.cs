using Assets.Scripts;
using System;
using Shinobytes.Linq;
using UnityEngine;
using RavenNest.Models;

public enum FerryState
{
    Docked,
    Moving,
}

public enum WaypointType
{
    Dock,
    Normal
}

public class FerryController : MonoBehaviour
{
    [SerializeField] private GameObject movementEffect;
    [SerializeField] private float boyance = 0.0333f;
    [SerializeField] private float wave = 0.333f;
    [SerializeField] private float bobEffect = 0.33f;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private Transform[] playerPositions;
    [SerializeField] private PathSelector pathSelector;
    [SerializeField] private FerryUI ui;

    public FerryState state = FerryState.Moving;

    private IslandController island;

    private Vector3 destination;
    private ParticleSystem movementParticleSystem;
    private ParticleSystem.EmissionModule emission;
    private ParticleSystem.MinMaxCurve rateOverTime;
    private float posY;
    // the hull's length and width, and which of its own axes they lie along, for riding the waves (Ocean.Float)
    private Vector3 hullAlong = Vector3.forward, hullAcross = Vector3.right;
    private float hullLength = 30f, hullWidth = 10f;

    private bool isVisible = true;
    private StreamLabel ferryStateLabel;

    public IslandController Island => island;
    public int PathIndex => pathSelector.PathIndex;
    public float CaptainSpeedAdjustment { get; private set; }

    public PlayerController Captain { get; private set; }


    private RaycastHit[] raycastHits = new RaycastHit[16];


    // Use this for initialization

    void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
        movementParticleSystem = movementEffect.GetComponent<ParticleSystem>();
        pathSelector = gameObject.GetComponent<PathSelector>();
        emission = movementParticleSystem.emission;
        rateOverTime = emission.rateOverTime;
        posY = transform.position.y;
        var hull = GetComponent<MeshFilter>();
        if (hull && hull.sharedMesh)
        {
            var size = Vector3.Scale(hull.sharedMesh.bounds.size, transform.lossyScale);
            var alongZ = size.z >= size.x;
            hullAlong = alongZ ? Vector3.forward : Vector3.right;
            hullAcross = alongZ ? Vector3.right : Vector3.forward;
            hullLength = alongZ ? size.z : size.x;
            hullWidth = alongZ ? size.x : size.z;
        }

        RegisterStreamLabels();
    }

    public string GetDestination()
    {
        if (PathIndex == 0) return "Away";
        if (PathIndex == 1) return "Ironhill";
        if (PathIndex == 2) return "Kyo";
        if (PathIndex == 3) return "Heim";
        if (PathIndex == 4) return "Atria";
        if (PathIndex == 5) return "Eldara";
        if (PathIndex == 6) return "Home";
        if (PathIndex == PathSelector.ToMangrovePath) return "Mangrove";
        if (PathIndex == PathSelector.FromMangrovePath) return "Home";
        if (PathIndex == PathSelector.ExtraToPath) return pathSelector.ExtraStopName;
        if (PathIndex == PathSelector.ExtraFromPath) return pathSelector.ExtraNextName;
        return null;
    }

    private void RegisterStreamLabels()
    {
        this.ferryStateLabel = gameManager.StreamLabels.RegisterText("ferry-state", () =>
        {
            if (state == FerryState.Docked)
            {
                return "Currently docked at " + this.Island?.Identifier;
            }

            var destination = GetDestination();

            if (string.IsNullOrEmpty(destination))
            {
                return "Currently sailing";
            }

            return "Currently sailing towards " + destination;
        });
    }

    public bool Docked => state == FerryState.Docked;

    public bool IsFerryBoostActive { get; internal set; }

    private double ferryBoostDuration;
    private float ferryBoostEffect;

    private void OnBecameVisible()
    {
        this.isVisible = true;
    }

    private void OnBecameInvisible()
    {
        this.isVisible = false;
    }
    // Update is called once per frame
    private void LateUpdate()
    {
        if (GameCache.IsAwaitingGameRestore || !isVisible) return;
        UpdateAnimation();
    }

    private void UpdateAnimation()
    {
        var pos = transform.position;
        var euler = transform.rotation.eulerAngles;

        // riding the sea's own waves, a big ship lifting and leaning less than the water under it does
        var yaw = Quaternion.Euler(0f, euler.y, 0f);
        if (Ocean.Float(pos, yaw * hullAlong, yaw * hullAcross, hullLength, hullWidth, out var heave, out var up))
        {
            transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, up, 0.7f)) * yaw;
            transform.position = new Vector3(pos.x, posY + heave * 0.7f, pos.z);
            movementEffect.SetActive(state == FerryState.Moving);
            return;
        }

        var z = Mathf.Sin(Time.time) * (wave * 2f) - wave;
        var y = Mathf.Sin(Time.time) * (boyance * 2f) - boyance;
        var x = Mathf.Sin(Time.time) * (bobEffect * 2f) - bobEffect;

        transform.rotation = Quaternion.Euler(x, euler.y, z);
        transform.position = new Vector3(pos.x, posY + y, pos.z);
        movementEffect.SetActive(state == FerryState.Moving);
    }

    public void IslandEnter(IslandController island)
    {
        this.island = island;
    }

    public void IslandExit()
    {
        island = null;
    }

    public bool IsCaptainPosition(Transform transform)
    {
        return transform && (transform == playerPositions[0] || transform.position == playerPositions[0].position);
    }

    public int GetPlayerCount()
    {
        return playerPositions.Sum(x => x.childCount);
    }

    public Transform GetNextPlayerPoint(bool includeCaptainPosition = true)
    {
        if (includeCaptainPosition)
        {
            var captainPosition = playerPositions[0];
            if (captainPosition.childCount == 0) return captainPosition;
        }

        return playerPositions
            .Skip(1)
            .OrderBy(x => x.transform.childCount + UnityEngine.Random.value)
            //.ThenBy(x => UnityEngine.Random.value)
            .FirstOrDefault();
    }

    internal void SetState(FerryState newState)
    {
        this.state = newState;

        if (state == FerryState.Docked)
        {
            var newIsland = gameManager.Islands.FindIsland(this.transform.position);
            if (newIsland)
            {
                IslandEnter(newIsland);
            }
        }
        else
        {
            IslandExit();
        }

        if (ferryStateLabel != null)
        {
            ferryStateLabel.Update();
        }
    }

    private void Update()
    {
        if (!boostLoaded) LoadFerryBoost();
        if (IsFerryBoostActive)
        {
            ferryBoostDuration -= GameTime.deltaTime;
            if (ferryBoostDuration <= 0)
            {
                IsFerryBoostActive = false;
                SaveFerryBoost();
            }
            else if (UnityEngine.Time.unscaledTime >= nextBoostSave)
            {
                SaveFerryBoost();
            }
        }

        if (!isVisible) return;

        if ((!Captain && CaptainSpeedAdjustment > 0) ||
            Captain && playerPositions[0].childCount == 0)
        {
            SetCaptain(null);
        }

        // don't use it right now.

        //try
        //{
        //    if (!gameManager || gameManager == null || ui == null || !ui)
        //    {
        //        return;
        //    }

        //    if (gameManager && (gameManager.RavenNest == null || !gameManager.RavenNest.Authenticated))
        //    {
        //        return;
        //    }

        //    if (Input.GetMouseButtonUp(0))
        //    {
        //        var activeCamera = Camera.main;
        //        if (!activeCamera || activeCamera == null)
        //        {
        //            return;
        //        }

        //        var ray = activeCamera.ScreenPointToRay(Input.mousePosition);
        //        var hitCount = Physics.RaycastNonAlloc(ray, raycastHits);
        //        for (var i = 0; i < hitCount; ++i)
        //        {
        //            var hit = raycastHits[i];

        //            if (hit.collider.CompareTag("Ferry"))
        //            {
        //                ui.ShowDialog();
        //                return;
        //            }
        //        }
        //    }
        //}
        //catch (System.Exception exc)
        //{
        //    Shinobytes.Debug.LogError(exc.ToString());
        //}
    }

    public void SetMovementEffect(float v)
    {
        emission.rateOverTime = rateOverTime.constant * v;
    }

    public void AssignBestCaptain()
    {
        var players = GetComponentsInChildren<PlayerController>();
        if (players.Length == 0) return;

        if (Captain != null)
        {
            DemoteToSailor(Captain);
        }

        var nextCaptain = players
            .OrderByDescending(x => x.Stats.Sailing.MaxLevel)
            .FirstOrDefault();

        if (nextCaptain != null)
        {
            PromoteToCaptain(nextCaptain);
        }
    }

    private void DemoteToSailor(PlayerController captain)
    {
        // make sure first to check if this player is still on the ferry.
        if (!captain.ferryHandler.OnFerry)
        {
            return;
        }

        captain.ferryHandler.MoveToSailorPosition();
    }

    private void PromoteToCaptain(PlayerController nextCaptain)
    {
        if (nextCaptain != null)
        {
            var t = nextCaptain.transform;
            t.SetParent(playerPositions[0]);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
        }

        SetCaptain(nextCaptain);
    }

    internal void SetCaptain(PlayerController newCaptain)
    {
        var prevSpeedAdjustment = CaptainSpeedAdjustment;
        if (newCaptain != null)
        {
            CaptainSpeedAdjustment = newCaptain.Stats.Sailing.MaxLevel;
        }
        else
        {
            CaptainSpeedAdjustment = 0;
        }

        this.Captain = newCaptain;

        if (prevSpeedAdjustment != CaptainSpeedAdjustment)
        {
            pathSelector.UpdateFerrySpeed();
        }
    }

    internal void ApplyFerryBoost(CharacterStatusEffect effect)
    {
        // time left: what stacking made of it (RavenNest.Combat.EffectStacking); an old server only sends the duration
        ApplyFerryBoost(effect.TimeLeft > 0 ? effect.TimeLeft : effect.Duration, effect.Amount);
    }

    private void ApplyFerryBoost(double seconds, float amount)
    {
        this.IsFerryBoostActive = seconds > 0;
        ferryBoostDuration = seconds;
        ferryBoostEffect = amount;
        if (pathSelector) pathSelector.UpdateFerrySpeed();
        SaveFerryBoost();
    }

    // The boost is the stream's, so the game keeps it (states/ferry-boost.json), not the server: it outlasts a restart, and
    // the time the game was closed counts as passed.
    private sealed class FerryBoostState
    {
        public double Seconds;
        public float Amount;
        public DateTime SavedUtc = DateTime.UtcNow;
    }

    private const float BoostSaveEvery = 30f;
    private JsonStore<FerryBoostState> boostStore;
    private bool boostLoaded;
    private float nextBoostSave;

    private void LoadFerryBoost()
    {
        boostLoaded = true;
        try
        {
            boostStore = JsonStore<FerryBoostState>.Create("ferry-boost");
            var saved = boostStore.Get();
            var left = saved != null ? saved.Seconds - (DateTime.UtcNow - saved.SavedUtc).TotalSeconds : 0;
            if (left > 1 && !IsFerryBoostActive) ApplyFerryBoost(Math.Min(left, RavenNest.Combat.EffectStacking.MaxSeconds), saved.Amount);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("The ferry boost could not be loaded: " + exc.Message);
        }
    }

    private void SaveFerryBoost()
    {
        nextBoostSave = UnityEngine.Time.unscaledTime + BoostSaveEvery;
        if (!boostLoaded || boostStore == null) return;
        try
        {
            boostStore.Save(new FerryBoostState { Seconds = IsFerryBoostActive ? Math.Max(0, ferryBoostDuration) : 0, Amount = ferryBoostEffect, SavedUtc = DateTime.UtcNow });
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("The ferry boost could not be saved: " + exc.Message);
        }
    }

    internal float GetFerryBoostEffect()
    {
        return ferryBoostEffect;
    }

    internal double GetFerryBoostDuration()
    {
        return ferryBoostDuration;
    }

    internal string GetRemainingBoostTime()
    {
        return Utility.FormatTime(TimeSpan.FromSeconds(ferryBoostDuration));
    }
}
