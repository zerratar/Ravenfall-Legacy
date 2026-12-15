using System;
using UnityEngine;

public class TavernHandler : MonoBehaviour
{
    [SerializeField] private FadeInOut fadeToBlack;
    [SerializeField] private GameCamera gameCamera;
    [SerializeField] private SphereCollider enterCollider;
    [SerializeField] private SphereCollider exitCollider;
    [SerializeField] private Transform exitPoint;
    [SerializeField] private Transform enterPoint;

    [SerializeField] private GameObject tavern;

    [SerializeField] private GameObject defaultTheme;
    [SerializeField] private GameObject halloweenTheme;
    [SerializeField] private GameObject christmasTheme;
    [SerializeField] private GameObject birthdayTheme;

    [SerializeField] private TicTacToe ticTacToeGame;
    [SerializeField] private PetRacingGame petRacingGame;

    [SerializeField] private ITavernGame[] games;

    [SerializeField] private bool maintenanceMode = true;

    private bool insideTavern;
    private GameObject activeTheme;
    private ITavernGame activeGame;

    private float leaveTimer;

    // ---- !show tavern / shop / shelves -----------------------------------------------------------------------------
    // Viewers could not see the token shop or the streamer's shelves unless the streamer flew the camera in (Admiral_Ner,
    // Discord 2026-12-15). A visit takes the camera in for a while, then back to whoever it was watching.
    public const float ShowSeconds = 20f;
    public const float ShowCooldownSeconds = 60f;
    private bool showing;
    private ShowView showView;
    private float showUntil;
    private float nextShowAt;
    private PlayerController showReturnTo;

    /// <summary>The main room from the door, the wall of token items (the active theme's), the streamer's shelves.</summary>
    public enum ShowView { Tavern, Shop, Shelves }
    public enum ShowResult { Shown, Closed, CameraBusy, Cooldown }

    /// <summary>
    /// Takes the camera into the tavern for <see cref="ShowSeconds"/>, looking at <paramref name="view"/>. Refused while
    /// the streamer has the camera (flying it, a cutscene, the race, a character played by hand, already in the tavern)
    /// and for a minute after the last visit. During a visit another view just turns the camera for the rest of it.
    /// </summary>
    public ShowResult Show(ShowView view)
    {
        if (maintenanceMode || !tavern || !gameCamera || !fadeToBlack) return ShowResult.Closed;
        if (showing)
        {
            if (insideTavern && view != showView) { showView = view; PlaceShowCamera(); }
            return ShowResult.Shown;
        }
        if (Time.time < nextShowAt) return ShowResult.Cooldown;
        var state = gameCamera.State;
        if (insideTavern || fadeToBlack.FadeActive || gameCamera.ForcedFreeCamera || gameCamera.IsFreeCameraActive
            || state == GameCameraType.Cinematic || state == GameCameraType.Race || state == GameCameraType.Controlled)
            return ShowResult.CameraBusy;

        var gm = GameManager.Instance;
        showReturnTo = gm && gm.ObservedPlayerDetails ? gm.ObservedPlayerDetails.ObservedPlayer : null;
        showing = true;
        showView = view;
        showUntil = Time.time + ShowSeconds;
        nextShowAt = showUntil + ShowCooldownSeconds;
        fadeToBlack.StartFade();
        return ShowResult.Shown;
    }

    // The token wall and the streamer's shelves face each other across the back room (about 5 m): the camera stands
    // near one wall and looks at the other, far enough back for the whole row and its sign.
    private void PlaceShowCamera()
    {
        var cam = gameCamera.transform;
        var shelves = TavernShop.Instance ? TavernShop.Instance.transform : null;
        if (showView == ShowView.Shop && TryTokenWall(out var wall))
        {
            var into = Flat((shelves ? shelves.position : enterPoint.position) - wall);
            // a little above the middle so the wall's title is in the picture
            var aim = wall + Vector3.up * 0.35f;
            cam.position = wall + into * 4.5f + Vector3.up * 0.5f;
            cam.rotation = Quaternion.LookRotation(aim - cam.position);
        }
        else if (showView != ShowView.Tavern && shelves)
        {
            var row = shelves.position + Vector3.up * 1.5f;
            cam.position = row + Flat(-shelves.forward) * 4.6f + Vector3.up * 0.3f;
            cam.rotation = Quaternion.LookRotation(row - cam.position);
        }
        else
        {
            cam.position = enterPoint.position;
            cam.rotation = enterPoint.rotation;
        }
    }

    // the middle of the token items on show in the active theme (each theme has its own wall of them); the middle of
    // their bounds, as rows of different lengths pull an average to one side
    private bool TryTokenWall(out Vector3 centre)
    {
        centre = default;
        var collection = activeTheme ? activeTheme.GetComponentInChildren<RedeemableDisplayCollection>() : null;
        if (!collection) return false;
        var any = false;
        var bounds = default(Bounds);
        foreach (var display in collection.GetComponentsInChildren<RedeemableDisplay>())
        {
            if (!any) bounds = new Bounds(display.transform.position, Vector3.zero);
            else bounds.Encapsulate(display.transform.position);
            any = true;
        }
        centre = bounds.center;
        return any;
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0;
        return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
    }

    private void EndShow()
    {
        showing = false;
        var back = showReturnTo;
        showReturnTo = null;
        if (back && !back.isDestroyed) gameCamera.ObservePlayer(back);
        else gameCamera.ObserveNextPlayer();
    }

    public TicTacToe TicTacToe => ticTacToeGame;
    public PetRacingGame PetRacing => petRacingGame;
    public ITavernGame ActiveGame => activeGame;
    public bool IsActivated => insideTavern;

    /// <summary>The inside of the tavern, on only while someone is in it (the world gags put their tavern pieces under it).</summary>
    public Transform Interior => tavern ? tavern.transform : null;

    /// <summary>The Halloween theme is up: the time is frozen at night and the lighting (TavernMood) is dimmer and purple.</summary>
    public bool IsSpookyTheme => activeTheme && activeTheme == halloweenTheme;
    public bool MaintenanceMode => maintenanceMode;
    public bool CanRedeemItems;

    private DayNightCycle dayNightCycle;
    private float previousTimeOfDay;

    // Start is called before the first frame update
    void Start()
    {
        dayNightCycle = FindAnyObjectByType<DayNightCycle>();
        if (!gameCamera) gameCamera = FindAnyObjectByType<GameCamera>();
        fadeToBlack.FadeHalfWay = OnFadeHalfway;

        tavern.SetActive(false);
        defaultTheme.SetActive(false);
        halloweenTheme.SetActive(false);
        christmasTheme.SetActive(false);
    }

    private void OnFadeHalfway()
    {
        if (!insideTavern)
        {
            insideTavern = true;
            tavern.SetActive(true);
            SetActiveTheme();
            gameCamera.transform.position = enterPoint.position;
            gameCamera.transform.rotation = enterPoint.rotation;
            // before the free camera comes on: it keeps the spot it is given then (GameCamera.SetTransform puts it back a frame later)
            if (showing) PlaceShowCamera();
            gameCamera.ForceFreeCamera();
        }
        else
        {
            tavern.SetActive(false);
            gameCamera.transform.position = exitPoint.position;
            gameCamera.transform.rotation = exitPoint.rotation;
            gameCamera.ReleaseFreeCamera();
            insideTavern = false;
            UnfreezeDayTime();
            if (showing) EndShow();
        }
    }

    private void SetActiveTheme()
    {
        // the events' own windows (RavenNest.Combat.Seasons, the same as the server's shop and the decor): the Christmas
        // stands stay until January 6 instead of going with the local month on January 1
        switch (RavenNest.Combat.Seasons.Running(DateTime.UtcNow))
        {
            case RavenNest.Combat.Seasons.Halloween:
                SetHalloweenTheme();
                break;
            case RavenNest.Combat.Seasons.Christmas:
                SetTheme(christmasTheme);
                break;
            default:
                SetTheme(defaultTheme);
                break;
        }
    }

    private void UnfreezeDayTime()
    {
        dayNightCycle.SetTimeOfDay(previousTimeOfDay, 0);
    }
    private void FreezeDayTimeAt(float time)
    {
        this.previousTimeOfDay = dayNightCycle.TotalTime;
        dayNightCycle.SetTimeOfDay(time, float.MaxValue);
    }
    private void SetHalloweenTheme()
    {
        SetTheme(halloweenTheme);
        FreezeDayTimeAt(DayNightCycle.TimeOfDay_Night);
    }

    private void SetTheme(GameObject theme)
    {
        if (activeTheme) activeTheme.SetActive(false);
        activeTheme = theme;
        activeTheme.SetActive(true);
    }


    /// <summary>
    /// World space centre of a sphere collider.
    /// </summary>
    /// <remarks>
    /// This used to be written as <c>transform.position + collider.center</c>, which is only
    /// correct when the collider's transform has no rotation and no scale. The tavern's transform
    /// is rotated -90 degrees on Y, so a centre offset of (0.52, 0.49, 2.58) was being applied
    /// along the wrong axes and put the trigger point about 2.6 units away from where it is drawn
    /// in the editor. TransformPoint applies the rotation and scale the same way the physics system
    /// does.
    /// </remarks>
    private static Vector3 WorldCenter(SphereCollider collider)
    {
        return collider.transform.TransformPoint(collider.center);
    }

    /// <summary>
    /// World space radius of a sphere collider. <see cref="SphereCollider.radius"/> is in local
    /// space, so a scaled transform makes the raw value disagree with the sphere actually drawn.
    /// Unity scales a sphere collider by the largest axis, so this matches it.
    /// </summary>
    private static float WorldRadius(SphereCollider collider)
    {
        var scale = collider.transform.lossyScale;
        var largest = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        return collider.radius * largest;
    }

    // Update is called once per frame
    void Update()
    {
        if (maintenanceMode)
            return;

        if (!insideTavern)
        {
            var enterTavernPoint = WorldCenter(enterCollider);
            var dist = Vector3.Distance(gameCamera.transform.position, enterTavernPoint);
            if (dist <= WorldRadius(enterCollider))
            {
                if (!fadeToBlack.FadeActive)
                {
                    fadeToBlack.StartFade();
                }

                leaveTimer = 2f;
            }
        }
        else if (showing)
        {
            // a visit leaves on its own time, wherever the camera is in the room
            if (Time.time >= showUntil && !fadeToBlack.FadeActive) fadeToBlack.StartFade();
        }
        else
        {
            leaveTimer -= Time.deltaTime;
            if (leaveTimer > 0)
            {
                return;
            }

            var exitTavernPoint = WorldCenter(exitCollider);
            var dist = Vector3.Distance(gameCamera.transform.position, exitTavernPoint);
            if (dist >= WorldRadius(exitCollider))
            {
                if (!fadeToBlack.FadeActive)
                {
                    fadeToBlack.StartFade();
                }
            }
        }
    }
}
