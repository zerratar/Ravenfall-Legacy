using Assets.Scripts;
using Shinobytes.Linq;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

public class PetController : MonoBehaviour
{
    /// <summary>Hidden while its owner's battle pet is out (PlayerBattlePets): its light stays off too.</summary>
    [System.NonSerialized] public bool HiddenByBattlePet;

    [SerializeField] private float movementSpeed = 1.0f;
    [SerializeField] private Vector3 offsetPosition;
    [SerializeField] private float sleepTimer = 3.0f;
    [SerializeField] private GameManager gameManager;

    [SerializeField] private int IdlePoses = 1;
    [SerializeField] private float idlePoseTimer = 3.0f;

    [Header("Equipment")] public bool HasSeasonalEquipment;
    [ShowIf("HasSeasonalEquipment")] public GameObject[] HalloweenEquipment;
    [ShowIf("HasSeasonalEquipment")] public GameObject[] ChristmasEquipment;
    //public bool HasRandomEquipment;


    public bool CanSleep = true;
    public bool HasEmotions;

    [Header("Emotion Settings")]
    [ShowIf("HasEmotions")] public bool ReactToChatMessage = true;
    [ShowIf("HasEmotions")] public float Happiness = 0.5f; // 0.5f normal, 1f very happy, 0 very angry or sad
    [ShowIf("HasEmotions")] public float Hunger = 0f; // 0: not hungry, 1: very hungry
    [ShowIf("HasEmotions")] public float Energy = 1f; // 1: full of energy, 0: no energy
    [ShowIf("HasEmotions")] public float EnergyRecoveryPerSecond = 0.1f;

    /*[ShowIf("HasEmotions"), SerializeField] */private float emotionTimer = 60.0f;
    [ShowIf("HasEmotions"), SerializeField] private SkinnedMeshRenderer emotionRenderer;
    [ShowIf("HasEmotions"), SerializeField] private int emotionRendererMaterialIndex = 1;
    [ShowIf("HasEmotions")] public Material[] EmotionMaterials;
    //[ShowIf("HasEmotions")] public EmotionMaterial[] Emotions;

    //[ShowIf("HasEmotions")] public Material mat_standard;
    //[ShowIf("HasEmotions")] public Material mat_happy;
    //[ShowIf("HasEmotions")] public Material mat_drool;
    //[ShowIf("HasEmotions")] public Material mat_angry;
    //[ShowIf("HasEmotions")] public Material mat_sad;
    //[ShowIf("HasEmotions")] public Material mat_confused;
    //[ShowIf("HasEmotions")] public Material mat_love;

    private float timeForNextEmotion = 0f;
    private float timeForNextIdlePose = 0f;
    private bool isSleeping;
    private float lastPlayerMove;

    private Animator animator;
    private PlayerController player;
    private Light lightSource;
    private bool playerWasMoving;
    private Transform _transform;
    private List<Material> sharedMaterials;

    private int currentIdlePoseIndex = 0;
    private int currentMonth;

    //[SerializeField] private bool hasGearStats;
    //[SerializeField] private int gearStat;

#if UNITY_EDITOR
    [Button("Generate Animation Controller")]
    public void GenerateAnimationController()
    {
        var itemName = gameObject.name;

        // try get existing controller so we can grab the correct animations and then replace the animation controller used.

        var animator = gameObject.GetComponentInChildren<Animator>();

        var currentController = animator.runtimeAnimatorController; // this is the one we want to replace later.

        // get all animation clips, we will use these to determine which animations to use later.
        var availableAnimations = currentController.animationClips;


        var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/Pets/" + itemName.Replace(" ", "") + ".controller");

        // Add parameters
        controller.AddParameter("Run", AnimatorControllerParameterType.Float);
        controller.AddParameter("Walk", AnimatorControllerParameterType.Float);
        controller.AddParameter("Sleeping", AnimatorControllerParameterType.Bool);


        // Add StateMachines
        var rootStateMachine = controller.layers[0].stateMachine;

        var stateIdle = rootStateMachine.AddState("Idle");
        stateIdle.motion = availableAnimations.OrderBy(x => x.name.Length).FirstOrDefault(x => x.name.Contains("idle", System.StringComparison.OrdinalIgnoreCase));

        var stateRun = rootStateMachine.AddState("Run");
        stateRun.motion = availableAnimations.OrderBy(x => x.name.Length).FirstOrDefault(x => x.name.Contains("run", System.StringComparison.OrdinalIgnoreCase));

        var stateSleeping = rootStateMachine.AddState("Sleeping");
        stateSleeping.motion = availableAnimations.OrderBy(x => x.name.Length).FirstOrDefault(x => x.name.Contains("sleep", System.StringComparison.OrdinalIgnoreCase)) ?? stateIdle.motion;

        rootStateMachine.AddEntryTransition(stateIdle);

        //rootStateMachine.AddAnyStateTransition

        // Idle to Run
        var idleTransitionToRun = stateIdle.AddTransition(stateRun);
        idleTransitionToRun.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Greater, 0, "Run");
        idleTransitionToRun.duration = 0;

        if (CanSleep)
        {
            // Idle to Sleeping
            var idleTransitionToSleep = stateIdle.AddTransition(stateSleeping);
            idleTransitionToSleep.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Sleeping");
            idleTransitionToSleep.duration = 0;

            // Sleeping to Run
            var sleepingTransitionToRun = stateSleeping.AddTransition(stateRun);
            sleepingTransitionToRun.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Greater, 0, "Run");
            sleepingTransitionToRun.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Sleeping");
            sleepingTransitionToRun.duration = 0;

            // Sleeping to Idle
            var sleepingTransitionToIdle = stateSleeping.AddTransition(stateIdle);
            sleepingTransitionToIdle.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Sleeping");
            sleepingTransitionToIdle.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Less, 0.1f, "Run");
            sleepingTransitionToIdle.duration = 0;

            // Run to Sleeping
            var runTransitionToSleeping = stateRun.AddTransition(stateSleeping);
            runTransitionToSleeping.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Less, 0.1f, "Run");
            runTransitionToSleeping.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Sleeping");
            runTransitionToSleeping.duration = 0;
        }

        if (HasEmotions)
        {
            // Idle should be able to go to any emotion animation, these can only be active while standing still.
        }

        // Run to Idle
        var runTransitionToIdle = stateRun.AddTransition(stateIdle);
        runTransitionToIdle.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Less, 0.1f, "Run");
        runTransitionToIdle.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Sleeping");
        runTransitionToIdle.duration = 0;

        // replace the used runtime controller
        animator.runtimeAnimatorController = controller;
    }

    [Button("Generate Item Row")]
    public void GenerateItemRow()
    {
        //Shinobytes.Debug.Log("Button for " + gameObject.name);
        var itemId = System.Guid.NewGuid();
        var itemName = gameObject.name;

        var itemRow = new RavenNest.Models.Item
        {
            Id = itemId,
            Name = itemName,
            Category = RavenNest.Models.ItemCategory.Pet,
            Type = RavenNest.Models.ItemType.Pet,
            IsGenericModel = true,
            GenericPrefab = "Pets/" + itemName.Replace(" ", ""),
            Level = 1,
            ShopSellPrice = 1000,
        };

        var resx = Resources.Load<GameObject>(itemRow.GenericPrefab);
        if (!resx)
        {
            Shinobytes.Debug.LogWarning(itemRow.GenericPrefab + " does not exist. Saving a copy");
            var instance = Instantiate(this.gameObject);
            instance.transform.position = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(instance, "Assets/Resources/" + itemRow.GenericPrefab + ".prefab");
            DestroyImmediate(instance);
        }
        var data = Newtonsoft.Json.JsonConvert.SerializeObject(itemRow);
        GUIUtility.systemCopyBuffer = data;
        Shinobytes.Debug.Log(data);
    }

#endif
    // a model whose controller has no Run (made for battle pets): its clips are played by name, as a battle pet's are
    private PetClipPlayer clips;

    /// <summary>
    ///     A pet model made without this script (the winter festival's Frostwing and Gingerbread Man) gets it here. They
    ///     stood right inside their player, who looked to be mounting the dragon (mikdawg on Discord, 2026-12-21).
    /// </summary>
    public static void EnsureOn(GameObject model)
    {
        if (!model || model.GetComponentInChildren<PetController>(true)) return;
        var half = 0f;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            if (!(r is ParticleSystemRenderer)) half = Mathf.Max(half, r.localBounds.extents.x * r.transform.lossyScale.x);
        // beside the player like the others, a wide one (wings) further out
        model.AddComponent<PetController>().offsetPosition = new Vector3(Mathf.Clamp(half * 0.85f, 0.74f, 1.3f), 0f, -0.51f);
    }

    private static bool HasParameter(Animator animator, string name)
    {
        foreach (var p in animator.parameters) if (p.name == name) return true;
        return false;
    }

    private void OnDestroy() => clips?.Dispose();

    void Start()
    {
        this._transform = this.transform;
        if (!gameManager) gameManager = FindAnyObjectByType<GameManager>();
        animator = GetComponent<Animator>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (animator && animator.runtimeAnimatorController && !HasParameter(animator, "Run") && !HasParameter(animator, "Walk"))
            clips = new PetClipPlayer(animator, animator.runtimeAnimatorController.animationClips);
        player = GetComponentInParent<PlayerController>();
        lightSource = GetComponentInChildren<Light>();
    }

    void Update()
    {
        if (GameCache.IsAwaitingGameRestore) return;
        if (!player)
        {
            player = GetComponentInParent<PlayerController>();
            return;
        }

        if (!animator)
        {
            return;
        }

        // Check if we should enable halloween or christmas equipment
        if (HasSeasonalEquipment)
        {
            var month = GameTime.now.Month;
            if (month != currentMonth)
            {
                DisableAllSeasonalEquipment();
                if (month == 10)
                {
                    EnableHalloweenEquipment();
                }
                else if (month == 12)
                {
                    EnableChristmasEquipment();
                }
                currentMonth = month;
            }
        }

        if (lightSource && Overlay.IsGame)
        {
            lightSource.enabled = !gameManager.PotatoMode && !HiddenByBattlePet;
        }

        if (HasEmotions && GameTime.time >= timeForNextEmotion)
        {
            SetNextEmotionMaterial();
        }

        if (IdlePoses > 1)
        {
            if (GameTime.time >= timeForNextIdlePose)
            {
                currentIdlePoseIndex = UnityEngine.Random.Range(0, IdlePoses);
                timeForNextIdlePose = GameTime.time + idlePoseTimer;
            }
        }

        // the pet's own walking (Follow), not its player's: it sets off a moment later and stops when it gets there
        var playerIsMoving = petSpeed > MovingSpeed;
        if (CanSleep)
        {
            if (playerIsMoving)
            {
                lastPlayerMove = GameTime.time;
                if (isSleeping)
                {
                    isSleeping = false;
                    if (clips == null) animator.SetBool("Sleeping", false);
                }
            }

            if (GameTime.time - lastPlayerMove > sleepTimer && !isSleeping)
            {
                isSleeping = true;
                if (clips == null) animator.SetBool("Sleeping", true);
            }

            // if (!isSleeping && Energy)
            // should we make the pet stay and not move until it got energy? nah, to troublesome :)

            if (isSleeping && Energy < 1f)
            {
                Energy = Mathf.Clamp01(Energy + GameTime.deltaTime * EnergyRecoveryPerSecond);
            }
        }


        UpdateAnimator(playerIsMoving);
    }


    // ---- Following -------------------------------------------------------------------------------------------
    // The pet was glued to its spot beside the player, turning and moving as one with it, which looked odd whenever the
    // player turned round (the user, 2026-11-04). It keeps a place of its own in the world now: it walks after its spot
    // with a little slack, runs to catch up when it falls behind, faces where it goes and looks at its player when it
    // stops, and sniffs about now and then while the player stands still. Glued as before on a ferry or a boat and in
    // the onsen, and snapped back after any jump (a teleport, a dungeon, another island).

    private const float FollowSlack = 0.5f;      // metres off its spot before it walks after it
    private const float CatchUpBeyond = 2f;      // further than this, it runs to catch up
    private const float CatchUpFactor = 1.7f;
    private const float WalkSpeed = 2.2f;        // its pace with the player standing still (going to its spot, sniffing about)
    private const float Acceleration = 12f;
    private const float SnapDistance = 12f;
    private const float TurnDegrees = 420f;      // a second
    private const float MovingSpeed = 0.3f;      // walking for the animator and for waking up
    private const float GroundEvery = 0.25f;

    private Vector3 worldPosition, lastPlayerPosition, wanderOffset;
    private Quaternion worldRotation;
    private bool following;
    private float petSpeed, playerSpeed, groundOffset, nextGround, nextWander, playerStillSince;

    private const float EdgeDrop = 1.2f;         // ground this far off its player's is past an edge (a pier, a cliff)
    private Vector3 spotOffset;

    /// <summary>
    ///     Its place beside the player and the ground there. Past the edge of a pier it stood on the seabed under the
    ///     planks, so there it takes the player's other side, or comes in close behind.
    /// </summary>
    private void FindSpot(Transform playerTransform, float playerY)
    {
        for (var i = 0; i < 4; ++i)
        {
            var o = i == 0 ? offsetPosition + wanderOffset
                : i == 1 ? offsetPosition
                : i == 2 ? new Vector3(-offsetPosition.x, offsetPosition.y, offsetPosition.z)
                : new Vector3(0f, offsetPosition.y, -Mathf.Max(0.8f, offsetPosition.x));
            var at = playerTransform.TransformPoint(o);
            at.y = playerY;
            if (!PetGround.Find(at + Vector3.up * 3f, 8f, out var y) || Mathf.Abs(y - playerY) > EdgeDrop) continue;
            spotOffset = o;
            groundOffset = y - playerY;
            return;
        }
        // nothing but edges around it: at its player's height
        spotOffset = offsetPosition;
        groundOffset = 0f;
    }

    private void LateUpdate()
    {
        if (GameCache.IsAwaitingGameRestore || !player || !_transform) return;

        var playerTransform = player.transform;
        var dt = Mathf.Max(GameTime.deltaTime, 0.0001f);
        var playerPosition = playerTransform.position;
        var moved = playerPosition - lastPlayerPosition;
        moved.y = 0f;
        lastPlayerPosition = playerPosition;
        playerSpeed = Mathf.Lerp(playerSpeed, moved.magnitude / dt, 8f * dt);

        if (player.ferryHandler.OnFerry || player.ferryHandler.Active || player.onsenHandler.InOnsen)
        {
            _transform.localPosition = offsetPosition;
            _transform.localRotation = Quaternion.identity;
            following = false;
            petSpeed = 0f;
            return;
        }

        // sniffing about while the player stands still a while, back to its spot when the player moves on
        if (playerSpeed > MovingSpeed) { playerStillSince = GameTime.time; wanderOffset = Vector3.zero; }
        else if (!isSleeping && GameTime.time - playerStillSince > 4f && GameTime.time >= nextWander)
        {
            nextWander = GameTime.time + UnityEngine.Random.Range(5f, 9f);
            wanderOffset = UnityEngine.Random.value < 0.35f ? Vector3.zero : new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0f, UnityEngine.Random.Range(-1.2f, 1.2f));
        }

        if (GameTime.time >= nextGround)
        {
            nextGround = GameTime.time + GroundEvery;
            FindSpot(playerTransform, playerPosition.y);
        }
        var spot = playerTransform.TransformPoint(spotOffset);
        spot.y = playerPosition.y + offsetPosition.y + groundOffset;

        var to = spot - worldPosition;
        to.y = 0f;
        var distance = to.magnitude;
        if (!following || distance > SnapDistance)
        {
            worldPosition = spot;
            worldRotation = playerTransform.rotation;
            following = true;
            petSpeed = 0f;
        }
        else
        {
            var wanted = distance <= FollowSlack ? 0f : Mathf.Max(playerSpeed, WalkSpeed) * (distance > CatchUpBeyond ? CatchUpFactor : 1f);
            petSpeed = Mathf.MoveTowards(petSpeed, wanted, Acceleration * dt);
            var step = Mathf.Min(distance, petSpeed * dt);
            if (distance > 0.001f) worldPosition += to / distance * step;
            worldPosition.y = Mathf.Lerp(worldPosition.y, spot.y, 10f * dt);

            // where it goes while it walks; its player when it stands
            var look = petSpeed > MovingSpeed ? to : playerPosition - worldPosition;
            look.y = 0f;
            if (look.sqrMagnitude > 0.0001f)
                worldRotation = Quaternion.RotateTowards(worldRotation, Quaternion.LookRotation(look), TurnDegrees * dt * (petSpeed > MovingSpeed ? 1f : 0.35f));
        }

        // one with nothing to animate (a gingerbread man) hops along instead of gliding
        var hop = !animator && petSpeed > MovingSpeed ? Mathf.Abs(Mathf.Sin(GameTime.time * 9f)) * 0.12f : 0f;
        _transform.SetPositionAndRotation(worldPosition + Vector3.up * hop, worldRotation);
    }

    private void DisableChristmasEquipment()
    {
        if (ChristmasEquipment != null && ChristmasEquipment.Length > 0)
        {
            foreach (var eq in ChristmasEquipment)
            {
                eq.SetActive(false);
            }
        }
    }

    private void DisableHalloweenEquipment()
    {
        if (HalloweenEquipment != null && HalloweenEquipment.Length > 0)
        {
            foreach (var eq in HalloweenEquipment)
            {
                eq.SetActive(false);
            }
        }
    }

    private void EnableChristmasEquipment()
    {
        if (ChristmasEquipment != null && ChristmasEquipment.Length > 0)
        {
            ChristmasEquipment.Random().SetActive(true);
        }
    }

    private void EnableHalloweenEquipment()
    {
        if (HalloweenEquipment != null && HalloweenEquipment.Length > 0)
        {
            HalloweenEquipment.Random().SetActive(true);
        }
    }

    private void DisableAllSeasonalEquipment()
    {
        DisableHalloweenEquipment();
        DisableChristmasEquipment();
    }

    private void SetNextEmotionMaterial()
    {
        if (sharedMaterials == null)
        {
            var mats = emotionRenderer.sharedMaterials.Length > emotionRenderer.materials.Length ? emotionRenderer.sharedMaterials : emotionRenderer.materials;
            sharedMaterials = new List<Material>(mats.Length);
            for (int i = 0; i < mats.Length; ++i)
            {
                sharedMaterials.Add(mats[i]);
            }
        }

        timeForNextEmotion = GameTime.time + emotionTimer;
        sharedMaterials[emotionRendererMaterialIndex] = EmotionMaterials.Random();
        emotionRenderer.SetSharedMaterials(sharedMaterials);
    }

    private void UpdateAnimator(bool playerIsMoving)
    {
        if (clips != null)
        {
            clips.Play(playerIsMoving ? PetClipPlayer.Kind.Move : isSleeping && clips.Has(PetClipPlayer.Kind.Sleep) ? PetClipPlayer.Kind.Sleep : PetClipPlayer.Kind.Idle);
            clips.Tick();
            return;
        }

        if (playerWasMoving != playerIsMoving)
        {
            animator.SetFloat("Walk", playerIsMoving ? movementSpeed : 0);
            animator.SetFloat("Run", playerIsMoving ? movementSpeed : 0);
            playerWasMoving = playerIsMoving;
        }
    }

    internal void SetEmotion(string emotion)
    {
        UnityEngine.Debug.Log("Setting Emotion to: " + emotion);
    }
}

//[Serializable]
//public struct EmotionMaterial
//{
//    public string Emotion;
//    public Material Material;
//}