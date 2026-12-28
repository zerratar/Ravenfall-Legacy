using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Shinobytes.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Assets.Scripts;
using RavenNest.Models;
using UnityEngine;
using UnityEngine.AI;
using Resources = RavenNest.Models.Resources;
using Debug = Shinobytes.Debug;
using RavenNest.Models.TcpApi;
using Sirenix.OdinInspector;

public class PlayerController : MonoBehaviour, IAttackable, IPollable
{
    // the parts of a player's update, as their own entries in the Profiler: with hundreds of players the update as
    // a whole is one of the bigger costs of a frame, and this shows which part
    private static readonly Unity.Profiling.ProfilerMarker BotMarker = new Unity.Profiling.ProfilerMarker("Player.Bot");
    private static readonly Unity.Profiling.ProfilerMarker AnimationMarker = new Unity.Profiling.ProfilerMarker("Player.Animations");
    private static readonly Unity.Profiling.ProfilerMarker MovementMarker = new Unity.Profiling.ProfilerMarker("Player.Movement");
    private static readonly Unity.Profiling.ProfilerMarker HandlersMarker = new Unity.Profiling.ProfilerMarker("Player.Handlers");
    private static readonly Unity.Profiling.ProfilerMarker EffectsMarker = new Unity.Profiling.ProfilerMarker("Player.Effects");
    private static readonly Unity.Profiling.ProfilerMarker TaskMarker = new Unity.Profiling.ProfilerMarker("Player.Task");

    private readonly HashSet<Guid> pickedItems = new HashSet<Guid>();
    internal readonly HashSet<string> AttackerNames = new HashSet<string>();
    internal readonly List<IAttackable> Attackers = new List<IAttackable>();

    public GameManager GameManager;

    [SerializeField] public ManualPlayerController manualPlayerController;
    [NonSerialized] public string taskArgument;
    [SerializeField] public ChunkManager chunkManager;

    [SerializeField] public HealthBarManager healthBarManager;
    [SerializeField] public NavMeshAgent agent;
    [SerializeField] public Animator animator;
    [SerializeField] public RaidHandler raidHandler;
    [SerializeField] public StreamRaidHandler streamRaidHandler;

    [SerializeField] public ClanHandler clanHandler;
    [SerializeField] public DungeonHandler dungeonHandler;
    [NonSerialized] public TowerHandler towerHandler;
    [SerializeField] public OnsenHandler onsenHandler;

    [SerializeField] public ArenaHandler arenaHandler;
    [SerializeField] public DuelHandler duelHandler;
    [SerializeField] public FerryHandler ferryHandler;
    [SerializeField] public TeleportHandler teleportHandler;
    [SerializeField] public EffectHandler effectHandler;
    [SerializeField] public PlayerAnimationController playerAnimations;
    //[SerializeField] private Rigidbody rbody;

    [SerializeField] private float attackAnimationTime = 1.5f;
    [SerializeField] private float rangeAnimationTime = 1.5f;
    // Default matches Player.prefab. The prefab value wins at runtime either way; keeping them
    // in step means the code states what the game actually does, and lets this field move off
    // the MonoBehaviour later without changing behaviour.
    [SerializeField] private float healingAnimationTime = 2f;
    [SerializeField] private float magicAnimationTime = 1.5f;
    [SerializeField] private float chompTreeAnimationTime = 2f;
    [SerializeField] private float rakeAnimationTime = 3f;
    [SerializeField] private float fishingAnimationTime = 3f;
    [SerializeField] private float craftingAnimationTime = 3f;
    [SerializeField] private float cookingAnimationTime = 3f;
    [SerializeField] private float mineRockAnimationTime = 2f;
    [SerializeField] private float respawnTime = 4f;

    [SerializeField] private GameObject[] availableMonsterMeshes;

    [NonSerialized] public Transform _transform;
    private StatsModifiers playerStatsModifiers = new StatsModifiers();

    /// <summary>
    /// Experience gain: multipliers, how much an action is worth, and how it is spread across
    /// skills. Split out of this class; see PlayerProgression.
    /// </summary>
    public PlayerProgression Progression { get; private set; }

    /// <summary>Passive out of combat health regeneration. See PlayerHealthRegeneration.</summary>
    public PlayerHealthRegeneration HealthRegeneration { get; private set; }

    /// <summary>Attack and heal execution. See PlayerCombat.</summary>
    public PlayerCombat Combat { get; private set; }

    /// <summary>Battle pets: the stable, the pet that is out, taming (docs/battle-pets-design.md).</summary>
    public PlayerBattlePets BattlePets => battlePets ??= new PlayerBattlePets(this);
    private PlayerBattlePets battlePets;

    /// <summary>Outfits per skill: gear that follows what is trained (docs/outfits-design.md).</summary>
    public PlayerOutfits Outfits => outfits ??= new PlayerOutfits(this);
    private PlayerOutfits outfits;

    /// <summary>Equip and unequip operations. See PlayerEquipmentActions.</summary>
    public PlayerEquipmentActions EquipmentActions { get; private set; }

    // Exposed for PlayerCombat. These stay on the controller because they are [SerializeField]
    // and carry values set on the Player prefab, or because the task system shares them.
    internal float AttackAnimationTime => attackAnimationTime;
    internal float RangeAnimationTime => rangeAnimationTime;
    internal float HealingAnimationTime => healingAnimationTime;
    internal float MagicAnimationTime => magicAnimationTime;
    internal float ChompTreeAnimationTime => chompTreeAnimationTime;
    internal float ActionTimer { get => actionTimer; set => actionTimer = value; }
    internal Skill LastTrainedSkill { get => lastTrainedSkill; set => lastTrainedSkill = value; }
    private ConcurrentDictionary<StatusEffectType, StatusEffect> statusEffects = new ConcurrentDictionary<StatusEffectType, StatusEffect>();

    // Snapshot of the active effects, rebuilt only when one is added or removed.
    // UpdateActiveEffects runs every frame for every player, and ConcurrentDictionary.Values
    // already builds a snapshot list internally, so the old "statusEffects.Values.ToList()" there
    // allocated twice per affected player per frame. At a thousand players that is the single
    // largest source of per-frame garbage in the player update path.
    private readonly List<StatusEffect> activeEffectsBuffer = new List<StatusEffect>();
    private bool statusEffectsDirty = true;

    private SyntyPlayerAppearance playerAppearance;
    private float actionTimer = 0f;
    private Skill lastTrainedSkill = Skill.Attack;

    private ArenaController arena;
    private DamageCounterManager damageCounterManager;

    private TaskType? lateGotoClosestType = null;
    private bool lateGotoClosestSilent;
    internal Transform attackTarget;
    internal object taskTarget;

    [NonSerialized] public Chunk Chunk;

    [NonSerialized] public Skills Stats = new Skills();

    [NonSerialized] public Resources Resources = new Resources();
    //public Statistics Statistics = new Statistics();
    [NonSerialized] public PlayerEquipment Equipment;
    [NonSerialized] public Inventory Inventory;

    [NonSerialized] public string PlayerName;
    [NonSerialized] public string PlayerNameLowerCase;

    [NonSerialized] public string PlayerNameHexColor = "#FFFFFF";

    [NonSerialized] public Guid Id;
    [NonSerialized] public Guid UserId;

    [NonSerialized] public string Platform;
    [NonSerialized] public string PlatformId;

    [NonSerialized] public float TimeSinceLastTaskChange = 9999f;

    // Default matches Player.prefab (and zerratar.prefab).
    public float AttackRange = 2.4f;
    public float RangedAttackRange = 15F;
    public float MagicAttackRange = 15f;
    // Default matches Player.prefab.
    public float HealingRange = 18f;
    public int PatreonTier;

    public EquipmentStats EquipmentStats = new EquipmentStats();
    public PlayerLootManager Loot = new PlayerLootManager();
    public bool Controlled { get; private set; }

    [NonSerialized] public bool IsModerator;
    [NonSerialized] public bool IsBroadcaster;

    /// <summary>
    ///     The handler of the place the player is away from the islands in (a dungeon, later the tower), or null when
    ///     on the islands, at sea or anywhere else in the world (docs/tower-design.md, section 8).
    /// </summary>
    public IAwayHandler AwayHandler
    {
        get
        {
            if (dungeonHandler != null && dungeonHandler.InDungeon) return dungeonHandler;
            if (towerHandler != null && towerHandler.InTower) return towerHandler;
            return null;
        }
    }

    /// <summary>Where the player is away from the islands, or None.</summary>
    public AwayPlace Away => AwayHandler?.Place ?? AwayPlace.None;

    /// <summary>Away from the islands (a dungeon, later the tower): no sailing, travel, rest or raids until back.</summary>
    public bool IsAway => AwayHandler != null;

    public bool Climbing => towerHandler != null && towerHandler.InTower;

    /// <summary>
    ///     How much of the real health pool one point of synced health is, on a tower part or in a gate: damage and
    ///     healing taken there are multiplied by it. 1 where nothing is synced.
    /// </summary>
    public float SyncHealthScale =>
        towerHandler != null && towerHandler.SyncFloor > 0 ? towerHandler.SyncHealthScale :
        dungeonHandler != null ? dungeonHandler.SyncHealthScale : 1f;

    /// <summary>Out of the tower for good (a raid or dungeon they chose by hand): as !tower leave does.</summary>
    public void LeaveTower()
    {
        if (!Climbing) return;
        if (TowerManager.Instance) TowerManager.Instance.Leave(this);
        else towerHandler.Exit();
    }

    /// <summary>
    ///     Held where they are, so a raid or dungeon must not pull them away (or charge them for auto join): in a dungeon or
    ///     the tower, in Ravebridge, in a war, a duel or a running arena. The same rules as !raid join. A climber may still
    ///     choose a raid or dungeon by hand (!raid join, !dungeon join): they leave the tower for it.
    /// </summary>
    public bool HeldForEvents => IsAway || InRavebridge || (streamRaidHandler && streamRaidHandler.InWar)
        || (duelHandler && duelHandler.InDuel) || (arenaHandler && arenaHandler.InArena && GameManager.Instance && GameManager.Instance.Arena && GameManager.Instance.Arena.Started);

    /// <summary>The reply for something that cannot be done away from the islands: the dungeon's own words in a dungeon.</summary>
    public string AwayReply(string dungeonMessage) => Away == AwayPlace.Dungeon ? dungeonMessage : Localization.MSG_BUSY_IN_TOWER;

    /// <summary>On the Ravebridge event island (RavebridgeManager): brought back where they came from when it ends.</summary>
    [NonSerialized] public bool InRavebridge;

    /// <summary>The streamer's Ravebridge character (RavebridgeCharacter): never sent to the server, no bot of its own.</summary>
    [NonSerialized] public bool IsLocal;
    [NonSerialized] public bool IsSubscriber;
    [NonSerialized] public bool IsVip;

    //public int BitsCheered;
    //public int GiftedSubs;
    //public int TotalBitsCheered;
    //public int TotalGiftedSubs;
    public User User { get; private set; }
    public int CharacterIndex { get; private set; }
    public string Identifier { get; private set; }

    [NonSerialized] public DateTime LastChatCommandUtc;

    [NonSerialized] public bool IsGameAdmin;
    [NonSerialized] public bool IsGameModerator;

    public float RegenTime = 10f;
    public float RegenRate = 0.1f;

    [NonSerialized] public Vector3 TempScale = Vector3.one;
    private HealthBar healthBar;
    /// <summary>Exposed for PlayerHealthRegeneration, which updates the bar after regenerating.</summary>
    internal HealthBar HealthBar => healthBar;
    private bool hasBeenInitialized;

    private ItemController targetDropItem;
    private float monsterTimer;
    private float scaleTimer;
    private TaskType currentTask;

    [NonSerialized] public string CurrentTaskName;

    private readonly ConcurrentQueue<GameInventoryItem> queuedItemAdd = new ConcurrentQueue<GameInventoryItem>();

    public Transform Target
    {
        get => attackTarget ?? (taskTarget as IAttackable)?.Transform ?? (taskTarget as Transform) ?? (taskTarget as MonoBehaviour)?.transform;
        internal set => attackTarget = value;
    }
    /// <summary>
    /// Whether there is something to go for: an attack target, or a task target, which can be a tree or gather
    /// spot without a transform (see <see cref="ResourceTarget"/>).
    /// </summary>
    public bool HasTarget => Target || taskTarget is ResourceTarget;

    /// <summary>Where the current target is, for the stuck checks.</summary>
    public Vector3 TargetPosition => Target ? Target.position : taskTarget is ResourceTarget resource ? resource.Position : Position;

    /// <summary>The current target's name, for logs.</summary>
    public string TargetName => Target ? Target.name : (taskTarget as ResourceTarget)?.Name;

    public IAttackable CombatTarget
    {
        get => (attackTarget as IAttackable) ?? (taskTarget as IAttackable);
    }

    [NonSerialized] public CharacterRestedState Rested = new CharacterRestedState();
    [NonSerialized] public RavenNest.Models.Player Definition;

    private Transform cachedTransform;
    public Transform Transform
    {
        get
        {
            if (isDestroyed)
            {
                return null;
            }

            try
            {
                if (cachedTransform == null)
                {
                    cachedTransform = this.transform;
                }

                return cachedTransform; //gameObject != null && gameObject && transform != null && transform && gameObject.transform != null ? gameObject.transform : null;
            }
            catch { return null; }
        }
    }

    [SerializeField] internal PlayerMovementController Movement;
    public Vector3 Position => Movement.Position;

    [NonSerialized] public bool IsUpToDate = true;
    [NonSerialized] public bool Removed;
    public bool IsNPC => IsBot || PlayerName != null && PlayerName.StartsWith("Player ");
    public bool IsReadyForAction => actionTimer <= 0f;
    public string Name => PlayerName;
    public bool IsEnemy => false;
    public bool GivesExperienceWhenKilled => false;
    public bool InCombat { get; set; }
    public float HealthBarOffset => 0f;
    [NonSerialized] public StreamRaidInfo Raider;
    [NonSerialized] public bool UseLongRange;
    [NonSerialized] public bool TrainingRanged;
    [NonSerialized] public bool TrainingMelee;
    [NonSerialized] public bool TrainingAll;
    [NonSerialized] public bool TrainingStrength;
    [NonSerialized] public bool TrainingDefense;
    [NonSerialized] public bool TrainingAttack;
    [NonSerialized] public bool TrainingMagic;
    [NonSerialized] public bool TrainingHealing;
    [NonSerialized] public bool TrainingResourceChangingSkill;

    public PlayerAnimationController Animations => playerAnimations;

    private IslandController _island;
    [NonSerialized] public bool isDestroyed;

    private bool hasQueuedItemAdd;
    private SphereCollider hitRangeCollider;

    public IslandController Island
    {
        get => _island;
        set
        {
            if (_island && _island != value)
            {
                _island.RemovePlayer(this);
            }
            else if (value && value != _island)
            {
                value.AddPlayer(this);
                //if (!value.AllowRaidWar)
                //IslandHistory.Add(value);
            }
            _island = value;
        }
    }

    public SyntyPlayerAppearance Appearance => playerAppearance ?? (playerAppearance = GetComponent<SyntyPlayerAppearance>());
    //public StreamRaidHandler StreamRaid => streamRaidHandler;
    //public RaidHandler Raid => raidHandler;
    //public ClanHandler Clan => clanHandler;
    //public ArenaHandler Arena => arenaHandler;
    //public DuelHandler Duel => duelHandler;
    //public CombatHandler Combat => combatHandler;
    //public FerryHandler Ferry => ferryHandler;
    //public EffectHandler Effects => effectHandler;
    //public TeleportHandler Teleporter => teleportHandler;
    //public DungeonHandler Dungeon => dungeonHandler;
    //public OnsenHandler Onsen => onsenHandler;

    [NonSerialized] public bool ItemDropEventActive;
    [NonSerialized] public Skill ActiveSkill;
    [NonSerialized] public bool IsDiaperModeEnabled;
    [NonSerialized] public bool IsBot;
    [NonSerialized] public BotPlayerController Bot;

    public bool IsAfk
    {
        get
        {
            var hours = PlayerSettings.Instance.PlayerAfkHours;

            if (hours.HasValue && hours.Value > 0)
            {
                return hours.Value < (DateTime.UtcNow - LastChatCommandUtc).TotalHours;
            }

            return false;
        }
    }

    public TimeSpan TimeSinceLastChatCommandUtc => DateTime.UtcNow - LastChatCommandUtc;

    [NonSerialized] public ExperienceUpdate LastExperienceUpdate;
    [NonSerialized] public SkillUpdate LastSailingSaved;
    [NonSerialized] public SkillUpdate LastSlayerSaved;
    [NonSerialized] public CharacterStateUpdate LastSavedState;

    private ScheduledAction activeScheduledAction;
    private float healTimer;
    private float healDuration;
    private int statusEffectCount;
    private float lastHealTick;
    private float lastUnstuckUsed;
    private bool componentsInitialized;

    private bool hasGameManager;

    internal string FullBodySkinPath;
    private PlayerSessionStats sessionStats = new PlayerSessionStats();
    public ScheduledAction ScheduledAction => activeScheduledAction;

    public PlayerSessionStats SessionStats => sessionStats;
    public DateTime LastDungeonAutoJoinFailUtc { get; internal set; }
    public DateTime LastRaidAutoJoinFailUtc { get; internal set; }
    /// <summary>The UTC day this player was last told their own auto join limit stopped them (told once a day).</summary>
    public DateTime AutoJoinLimitNoticeDay { get; internal set; }
    public GameInventoryItem LastEnchantedItem { get; internal set; }
    public DateTime LastEnchantedItemExpire { get; internal set; }
    public PlayerSkinObject ActiveFullBodySkin { get; private set; }
    public Skill? RaidSkill { get; set; }
    public Skill? DungeonSkill { get; set; }
    /// <summary>!tower skill: the combat skill trained in the tower (the server keeps it; TowerManager fetches it).</summary>
    public Skill? TowerSkill { get; set; }
    public int AutoTrainTargetLevel { get; set; }
    public bool IsStuck { get; set; }

    // the emperor pulls the sun down (TowerBossShades): off to the shade, and stay in it until it has landed
    private Vector3 shelterAt;
    private float shelterUntil = -1f, nextShelterStep;

    /// <summary>They drop what they are doing and run to <paramref name="at"/>, and wait there until <paramref name="until"/> (Time.time).</summary>
    public void TakeShelter(Vector3 at, float until)
    {
        shelterAt = at;
        shelterUntil = until;
        nextShelterStep = 0f;
        InterruptAction();
    }

    /// <summary>One frame of running to a shelter, asked by whoever steers them in a fight: true while they have no time for anything else.</summary>
    public bool UpdateShelter()
    {
        if (Time.time >= shelterUntil || Stats.IsDead) return false;
        var to = shelterAt - Position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.6f * 0.6f)
        {
            if (Movement.IsMoving) Movement.Lock();
            return true;
        }
        if (Time.time < nextShelterStep && Movement.IsMoving) return true;
        nextShelterStep = Time.time + 0.5f;
        if (!Movement.SetDestination(shelterAt)) Movement.DisableLocalAvoidance();
        return true;
    }

    internal void InterruptAction()
    {
        if (activeScheduledAction != null)
        {
            var schedule = activeScheduledAction;

            activeScheduledAction = null;

            schedule.Interrupt();
        }
    }

    internal async void BeginInterruptableAction<TState>(
        TState state,
        Func<TState, Task> action,
        Action<TState> onInterrupt,
        double actionLengthSeconds,
        string description = null,
        object tag = null)
        where TState : class
    {
        InterruptAction();

        if (actionLengthSeconds <= 0)
        {
            // execute immediately without interruption.
            await action(state);
            return;
        }

        // create a timed action
        this.activeScheduledAction = new ScheduledAction<TState>(
            state, action, onInterrupt, actionLengthSeconds, description, tag);
    }

    internal void ClearTarget()
    {
        this.attackTarget = null;
        this.taskTarget = null;
    }

    internal void ToggleDiaperMode()
    {
        IsDiaperModeEnabled = !IsDiaperModeEnabled;
        if (IsDiaperModeEnabled)
        {
            UnequipAllArmor();
        }
        else
        {
            EquipBestItems();
        }
    }

    public void EquipBestItems()
    {
        Inventory.EquipBestItems();
    }

    public void UnequipAllArmor()
    {
        Inventory.UnequipArmor();
    }

    public void UnequipAllItems()
    {
        Inventory.UnequipAll();
    }

    public float GetHitRange()
    {
        if (hitRangeCollider)
        {
            return hitRangeCollider.radius;
        }
        return 0;
    }
    public float GetAttackRange()
    {
        if (TrainingHealing) return HealingRange;
        if (TrainingMagic) return MagicAttackRange;
        if (TrainingRanged) return RangedAttackRange;
        return AttackRange;
    }

    public bool HasTaskArgument(string args) => !string.IsNullOrEmpty(taskArgument) && taskArgument.Equals(args, StringComparison.OrdinalIgnoreCase);
    internal void SetScale(float scale)
    {
        scaleTimer = 300f;
        transform.localScale = Vector3.one * scale;
        TempScale = Vector3.one * scale;
        //foreach (var item in Equipment.EquippedItems)
        //    item.transform.localScale = Vector3.one;
    }

    internal bool TurnIntoMonster(float time)
    {
        if (monsterTimer > 0 || Appearance.FullBodySkinMesh)
        {
            ResetFullBodySkin();
        }

        monsterTimer = time;
        // Pick random monster
        if (availableMonsterMeshes == null || availableMonsterMeshes.Length == 0)
            return false;

        return ApplyPlayerFullBodySkin(availableMonsterMeshes.Random());
    }

    // We could add things like "Turn into werewolf during fullmoon" if you have a specific treat
    // on your charater. And it would limit the player in certain combat related skills. but give boost to different things.

    internal bool ApplyPlayerFullBodySkin(GameObject meshSkinObject)
    {
        if (Appearance.FullBodySkinMesh)
        {
            ResetFullBodySkin();
        }

        Equipment.HideEquipments(true);
        Appearance.SetFullBodySkinMesh(meshSkinObject);

        var monsterMesh = Appearance.FullBodySkinMesh;
        if (!monsterMesh)
            return false;

        var controller = animator.runtimeAnimatorController;

        if (!monsterMesh.GetComponent<AnimationEventController>())
            monsterMesh.AddComponent<AnimationEventController>();

        animator = monsterMesh.GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.runtimeAnimatorController = controller;
        Animations.SetActiveAnimator(animator);
        return true;
    }

    internal void ApplyPlayerFullBodySkin(PlayerSkinObject skin)
    {
        this.ActiveFullBodySkin = skin;
        this.ApplyPlayerFullBodySkin(ActiveFullBodySkin.SkinMeshObject);
    }

    internal void RemoveFullBodySkin()
    {
        this.ActiveFullBodySkin = null;
        this.ResetFullBodySkin();
    }

    internal void SetRestedState(PlayerRestedUpdate data)
    {
        Rested.CombatStatsBoost = data.StatsBoost;
        Rested.ExpBoost = data.ExpBoost;
        Rested.RestedPercent = data.RestedPercent;
        Rested.RestedTime = data.RestedTime;
    }

    /// <summary>
    /// Called whenever the player is removed from the PlayerManager
    /// </summary>
    public void OnRemoved()
    {
        Removed = true;
        battlePets?.Leave(); // what the pet earned since its last report goes to the server, and the pet goes
        if (healthBarManager) healthBarManager.Remove(this);

        GameManager.NameTags.Remove(this);
    }
    public void UpdateCharacterAppearance()
    {
        Inventory.UpdateAppearance();
    }
    /// <summary>
    /// A short errand that comes before the task (the Mangrove island's monkeys and treasure, docs/banana-island.md):
    /// called each frame while the player is free; it returns false when done, and the task carries on.
    /// </summary>
    [NonSerialized] public Func<PlayerController, bool> Errand;

    /// <summary>Gives the player an errand: what they were doing is interrupted, and picked up again after it.</summary>
    public void BeginErrand(Func<PlayerController, bool> errand)
    {
        InterruptAction();
        Errand = errand;
    }

    public void BeginItemDropEvent()
    {
        ItemDropEventActive = true;
    }

    public void EndItemDropEvent()
    {
        ItemDropEventActive = false;
        targetDropItem = null;
    }

    void Awake()
    {
        this._transform = this.transform;
        // Initialize handlers that are no longer monobehaviours
        this.dungeonHandler = new DungeonHandler(this, FindObjectOfType<DungeonManager>());
        this.towerHandler = new TowerHandler(this);
        this.Progression = new PlayerProgression(this);
        this.HealthRegeneration = new PlayerHealthRegeneration(this);
        this.Combat = new PlayerCombat(this);
        this.EquipmentActions = new PlayerEquipmentActions(this);
    }

    void Start()
    {
        playerAppearance = GetComponent<SyntyPlayerAppearance>();
        this.hitRangeCollider = GetComponent<SphereCollider>();
        EnsureComponents();

        if (healthBarManager) healthBar = healthBarManager.Add(this);
    }

    public void EnsureComponents()
    {
        if (componentsInitialized) return;
        try
        {
            if (!Movement) Movement = GetComponent<PlayerMovementController>();
            if (!Movement) Movement = gameObject.AddComponent<PlayerMovementController>();
            if (!onsenHandler) onsenHandler = GetComponent<OnsenHandler>();
            if (!clanHandler) clanHandler = GetComponent<ClanHandler>();
            if (!Equipment) Equipment = GetComponent<PlayerEquipment>();
            if (!Inventory) Inventory = GetComponent<Inventory>();
            if (!GameManager) GameManager = FindAnyObjectByType<GameManager>();
            if (!chunkManager) chunkManager = GameManager.Chunks; ;
            if (!healthBarManager) healthBarManager = FindAnyObjectByType<HealthBarManager>();
            if (!agent) agent = GetComponent<NavMeshAgent>();
            if (!Equipment) Equipment = GetComponent<PlayerEquipment>();
            if (!effectHandler) effectHandler = GetComponent<EffectHandler>();
            if (!teleportHandler) teleportHandler = GetComponent<TeleportHandler>();
            if (!ferryHandler) ferryHandler = GetComponent<FerryHandler>();
            if (!raidHandler) raidHandler = GetComponent<RaidHandler>();
            if (!streamRaidHandler) streamRaidHandler = GetComponent<StreamRaidHandler>();
            if (!arenaHandler) arenaHandler = GetComponent<ArenaHandler>();
            if (!duelHandler) duelHandler = GetComponent<DuelHandler>();
            if (!playerAnimations) playerAnimations = GetComponent<PlayerAnimationController>();
            if (!playerAppearance) playerAppearance = GetComponent<SyntyPlayerAppearance>();
            if (!this.hitRangeCollider) this.hitRangeCollider = GetComponent<SphereCollider>();
            this.componentsInitialized = true;
        }
        catch { }
    }

    public void LateUpdate()
    {
        if (GameCache.IsAwaitingGameRestore || !Overlay.IsGame) return;

        // Keep the player standing straight by zeroing any pitch.
        // Writing transform.rotation dirties the transform and forces a matrix rebuild that
        // propagates to children, so with a thousand players it is worth paying only when the
        // rotation is actually wrong. Reading eulerAngles is cheap next to the write it avoids,
        // and in the common case the pitch is already zero and nothing is written at all.
        var euler = _transform.rotation.eulerAngles;
        if (euler.x != 0f)
        {
            _transform.rotation = Quaternion.Euler(0f, euler.y, euler.z);
        }

        //// if the player is not in a raid, dungeon, or arena, we should check if the player are in a "no-go" zone
        //// aka, under the map, or in a place they should not be. If so, we should teleport them to the island spawn position
        //if (!raidHandler.InRaid && !dungeonHandler.InDungeon && !arenaHandler.InArena)
        //{
        //    //if (transform.position.y < -100)
        //    //{
        //    //    teleportHandler.TeleportToIslandSpawn();
        //    //}
        //}
    }

    void OnDrawGizmosSelected()
    {
        if (Movement.Destination != Vector3.zero)
        {
            Gizmos.color = new Color(0, 1, 1, 0.75F);
            Gizmos.DrawLine(transform.position, this.Movement.Destination);
            Gizmos.DrawSphere(Movement.Destination, 0.1f);
        }

        if (agent && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            if (agent.pathPending)
            {
                Debug.LogWarning("Path is being processed");
            }

            if (agent.hasPath)
            {
                Debug.LogWarning("Path is ready");
            }

            if (agent.isPathStale)
            {
                Debug.LogWarning("Path is stale");
            }
        }

        if (agent && agent.isActiveAndEnabled && agent.destination != Vector3.zero)
        {
            Gizmos.color = new Color(1, 0, 1, 0.75F);
            Gizmos.DrawSphere(agent.destination, 0.1f);
            Vector3 last = transform.position;
            foreach (var corner in agent.path.corners)
            {
                Gizmos.DrawLine(last, corner);
                Gizmos.DrawSphere(corner, 0.1f);
                last = corner;
            }
        }
    }

    public void Poll()
    {
        Update();
    }

    public void LatePoll()
    {
        LateUpdate();
    }

    public void Update()
    {
        FreezeChecker.SetCurrentScriptUpdate(this.PlayerName);

        if ((IsBot && !Overlay.IsGame) || GameCache.IsAwaitingGameRestore)
        {
            return;
        }

        if (!hasBeenInitialized)
        {
            return;
        }

        if (!GameManager.Players.Validate(this))
        {
            return;
        }

        if (IsBot && Bot && !IsLocal)
        {
            using (BotMarker.Auto()) Bot.Poll();
        }

        using (AnimationMarker.Auto()) Animations.Poll();
        using (MovementMarker.Auto()) Movement.Poll();
        using (HandlersMarker.Auto())
        {
            onsenHandler.Poll();
            ferryHandler.Poll();
            manualPlayerController.Poll();
            duelHandler.Poll();
            arenaHandler.Poll();
            raidHandler.Poll();
            streamRaidHandler.Poll();
        }

        battlePets?.Tick();
        outfits?.Tick();

        // training away from the islands: the rate is learned on them, and paid in calm places (a tower town while not
        // resting, a tower floor for a skill its fights do not train, Ravebridge)
        Progression.TrackTraining(GameTime.deltaTime);
        if (InRavebridge || (towerHandler != null && towerHandler.TrainsAway) || WorldTower.Calm(this)) Progression.TrainAway(GameTime.deltaTime);

        using (EffectsMarker.Auto()) UpdateActiveEffects();

        var schedule = activeScheduledAction;
        if (schedule != null)
        {
            if (schedule.Interrupted)
            {
                activeScheduledAction = null;
            }

            if (schedule.CanInvoke())
            {
                activeScheduledAction = null;
                schedule.InvokeAsync();
            }
        }

        var deltaTime = GameTime.deltaTime;

        TimeSinceLastTaskChange += deltaTime;

        this.Movement.UpdateIdle(this.ferryHandler.OnFerry);

        //HandleRested();

        if (hasQueuedItemAdd)
        {
            AddQueuedItemAsync();
        }
        if (scaleTimer > 0)
        {
            //foreach (var item in Equipment.EquippedItems)
            //    item.transform.localScale = Vector3.one;

            scaleTimer -= deltaTime;
            if (scaleTimer <= 0)
            {
                transform.localScale = Vector3.one;
                TempScale = Vector3.one;
            }
            else if (scaleTimer < 1)
            {
                transform.localScale = Vector3.Lerp(TempScale, Vector3.one, 1f - scaleTimer);
            }
        }

        if (monsterTimer > 0)
        {
            monsterTimer -= deltaTime;

            HideCombinedMesh();

            if (monsterTimer <= 0)
            {
                // if we have an active full body skin, this is what we should go back to use.
                if (ActiveFullBodySkin != null)
                {
                    ApplyPlayerFullBodySkin(ActiveFullBodySkin);
                }
                else
                {
                    ResetFullBodySkin();
                }
            }
        }


        //if (fullbodyPlayerSkinActive)
        //{
        //    HideCombinedMesh();
        //}

        UpdateHealthRegeneration();

        actionTimer -= deltaTime;

        if (onsenHandler.InOnsen)
            return;

        // in case we are about to go auto-resting, we shouldnt trigger anything
        if (onsenHandler.AutoRestAvailable && onsenHandler.ShouldAutoRest)
            return;

        this.Movement.UpdateMovement();

        if (Controlled)
            return;

        if (streamRaidHandler.InWar) return;

        // helping the streamer's character on Ravebridge (!ravebridge follow, heal) instead of the own task
        if (InRavebridge && RavebridgeManager.Instance && RavebridgeManager.Instance.UpdateHelper(this)) return;
        // not away from the world (the tower, a dungeon): whatever the ferry's state says there, the place's own
        // handler runs (a player who entered the tower on the way to the ferry stood at its arrival for good)
        if ((ferryHandler.OnFerry || ferryHandler.Active) && !IsAway) return;

        if (dungeonHandler.InDungeon)
        {
            dungeonHandler.Update();
            return;
        }

        if (towerHandler.InTower)
        {
            towerHandler.Update();
            return;
        }

        if (duelHandler.InDuel) return;
        if (arenaHandler.InArena) return;
        if (raidHandler.InRaid) return;
        if (Stats.IsDead) return;

        // a short errand instead of the task: chasing the monkey that took something, digging up a treasure
        if (Errand != null)
        {
            if (Errand(this)) return;
            Errand = null;
        }

        if (ItemDropEventActive)
        {
            UpdateDropEvent();
            return;
        }

        if (lateGotoClosestType != null)
        {
            var t = lateGotoClosestType.Value;
            lateGotoClosestType = null;
            GotoClosest(t, lateGotoClosestSilent);
            lateGotoClosestSilent = false;
        }

        if (Chunk != null)
        {
            using (TaskMarker.Auto()) DoTask();
        }

        //if (currentTask != TaskType.None)
        //{
        //    AddTimeExp();
        //}
    }

    private void UpdateActiveEffects()
    {
        this.playerStatsModifiers.Reset();

        // clearing the effects first will just reset the player state, so if the
        // active effect is still active later then it will be reapplied. Its just a simple way to avoid having to keep track on when to toggle on or off.
        if (statusEffectCount > 0)
        {
            if (statusEffectsDirty)
            {
                activeEffectsBuffer.Clear();
                foreach (var fx in statusEffects.Values)
                {
                    activeEffectsBuffer.Add(fx);
                }
                statusEffectsDirty = false;
            }

            // Indexed loop rather than foreach: RemoveEffect below mutates the dictionary and marks
            // the buffer dirty, but does not touch the buffer itself, so it stays valid for the rest
            // of this frame and gets rebuilt on the next one. Order matches the previous behaviour.
            for (var i = 0; i < activeEffectsBuffer.Count; i++)
            {
                var fx = activeEffectsBuffer[i];
                if (fx.Expired)
                {
                    RemoveEffect(fx);
                    continue;
                }

                if (UpdateEffect(fx))
                {
                    RemoveEffect(fx);
                }
            }
        }

        playerAnimations.CastSpeedMultiplier = playerStatsModifiers.CastSpeedMultiplier;
        playerAnimations.AttackSpeedMultiplier = playerStatsModifiers.AttackSpeedMultiplier;
        Movement.MovementSpeedMultiplier = playerAnimations.MovementSpeedMultiplier = playerStatsModifiers.MovementSpeedMultiplier;
    }

    private bool UpdateEffect(StatusEffect fx)
    {
        var now = DateTime.UtcNow;
        //var elapsed = now - fx.LastUpdateUtc;
        var timeDuration = fx.Duration;//fx.Effect.ExpiresUtc - fx.Effect.StartUtc;

        fx.LastUpdateUtc = now;

        // set effect, if healing over time then heal if elapsed time is >= 1 second. This is not perfect since it wont always heal the full amount
        // but its better than nothing.
        var effect = fx.Effect;
        try
        {
            switch (effect.Type)
            {
                case StatusEffectType.HealOverTime:
                    var secondsLeft = fx.TimeLeft;
                    healTimer = (float)secondsLeft;
                    healDuration = (float)timeDuration;
                    return RegenerateHealth(ref healTimer, healDuration, effect.Amount);

                case StatusEffectType.Heal:
                    // one time use, heal this player!
                    this.Heal((int)(this.Stats.Health.MaxValue * effect.Amount));
                    return true;

                case StatusEffectType.IncreasedStrength:
                    this.playerStatsModifiers.StrengthMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedDefense:
                    this.playerStatsModifiers.DefenseMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedAttackPower:
                    this.playerStatsModifiers.AttackPowerMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedMagicPower:
                    this.playerStatsModifiers.MagicPowerMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedHealingPower:
                    this.playerStatsModifiers.HealingPowerMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedRangedPower:
                    this.playerStatsModifiers.RangedPowerMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedExperienceGain:
                    this.playerStatsModifiers.ExpMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedCastSpeed:
                    this.playerStatsModifiers.CastSpeedMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedMovementSpeed:
                    this.playerStatsModifiers.MovementSpeedMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedDodge:
                    this.playerStatsModifiers.DodgeChance += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedHitChance:
                    this.playerStatsModifiers.HitChanceMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedAttackSpeed:
                    this.playerStatsModifiers.AttackSpeedMultiplier += effect.Amount;
                    return false;

                case StatusEffectType.IncreaseCriticalHit:
                    this.playerStatsModifiers.CriticalHitChance += effect.Amount;
                    return false;

                case StatusEffectType.IncreasedCriticalHitDamage:
                    // it had no case, so it was dropped the moment it arrived (combat v2 baseline bug)
                    this.playerStatsModifiers.CriticalHitDamage += effect.Amount;
                    return false;

                case StatusEffectType.AttackAttributePoison:
                    this.playerStatsModifiers.AttackAttributePoisonEffect += effect.Amount;
                    return false;

                case StatusEffectType.AttackAttributeBleeding:
                    this.playerStatsModifiers.AttackAttributeBleedingEffect += effect.Amount;
                    return false;

                case StatusEffectType.AttackAttributeBurning:
                    this.playerStatsModifiers.AttackAttributeBurningEffect += effect.Amount;
                    return false;

                case StatusEffectType.AttackAttributeHealthSteal:
                    this.playerStatsModifiers.AttackAttributeHealthStealEffect += effect.Amount;
                    return false;

                case StatusEffectType.Poison:
                    this.playerStatsModifiers.PoisonEffect += effect.Amount;
                    return false;

                case StatusEffectType.Bleeding:
                    this.playerStatsModifiers.BleedingEffect += effect.Amount;
                    return false;

                case StatusEffectType.Burning:
                    this.playerStatsModifiers.BurningEffect += effect.Amount;
                    return false;

                case StatusEffectType.Damage:
                    this.TakeDamage(null, (int)(this.Stats.Health.MaxValue * effect.Amount));
                    return true;

                case StatusEffectType.ReducedHitChance:
                    this.playerStatsModifiers.HitChanceMultiplier -= effect.Amount;
                    return false;

                case StatusEffectType.ReducedMovementSpeed:
                    this.playerStatsModifiers.MovementSpeedMultiplier -= effect.Amount;
                    return false;

                case StatusEffectType.ReducedAttackSpeed:
                    this.playerStatsModifiers.AttackSpeedMultiplier -= effect.Amount;
                    return false;

                case StatusEffectType.ReducedCastSpeed:
                    this.playerStatsModifiers.CastSpeedMultiplier -= effect.Amount;
                    return false;
            }
            return true;
        }
        finally
        {
            fx.TimeLeft -= Time.deltaTime;
        }
    }

    private bool RegenerateHealth(ref float healTimer, float healDuration, float effectAmount)
    {
        if (healTimer <= 0)
        {
            return true;
        }

        var fullAmount = this.Stats.Health.MaxValue * effectAmount;
        var healAmount = 0f;
        if (lastHealTick <= 0)
        {
            lastHealTick = healTimer;
        }

        var finished = false;
        if (healTimer < 1)
        {
            var percentLeft = healTimer / healDuration;
            healAmount = fullAmount * percentLeft;
            finished = true;
        }
        else
        {
            var delta = lastHealTick - healTimer;
            if (delta > 1.5f)
            {
                var percent = delta / healDuration;
                healAmount = fullAmount * percent;
            }
        }

        var amount = Mathf.FloorToInt(healAmount);
        if (amount > 0)
        {
            this.Heal(amount);
            lastHealTick = healTimer;
        }

        return finished;
    }

    private void RemoveEffect(StatusEffect fx)
    {
        // if we have visual effects bound to this, remove it.
        // then delete it from the activeEffects dict
        statusEffects.TryRemove(fx.Effect.Type, out _);
        statusEffectCount = statusEffects.Count;
        statusEffectsDirty = true;
        lastHealTick = -1;
    }

    private void HideCombinedMesh()
    {
        var visibleMesh = this.Appearance.GetCombinedMesh();
        if (visibleMesh)
            visibleMesh.gameObject.SetActive(false);
    }

    private void ResetFullBodySkin()
    {
        Appearance.DestroyFullBodySkinMesh();
        animator = gameObject.GetComponent<Animator>();
        Animations.ResetActiveAnimator();
    }

    private void UpdateDropEvent()
    {
        if (!ItemDropEventActive)
            return;

        if (targetDropItem && GameManager.DropEvent.Contains(targetDropItem))
        {
            var island = GameManager.Islands.FindIsland(targetDropItem.transform.position);
            if (!island || !Island || island.name != Island.name)
            {
                targetDropItem = null;
                return;
            }

            if (targetDropItem.transform.position == agent.destination)
                return;

            if (!SetDestination(targetDropItem.transform.position))
                targetDropItem = null;

            return;
        }

        var availableDropItems = GameManager.DropEvent.GetDropItems();

        targetDropItem = availableDropItems
            .OrderBy(x => Vector3.Distance(x.transform.position, Movement.Position))
            .FirstOrDefault(x => !pickedItems.Contains(x.ItemId));

        if (targetDropItem == null)
        {
            EndItemDropEvent();
        }
    }

    // Passive out of combat regeneration lives in PlayerHealthRegeneration.
    private void UpdateHealthRegeneration() => HealthRegeneration.Poll();

    public bool PickupItemById(Guid id)
    {
        if (pickedItems.Add(id))
        {
            PickupItem(GameManager.Items.Get(id));
            EndItemDropEvent();
            return true;
        }
        return false;
    }


    /// <summary>
    ///     Adds an item to the player inventory and updates the server with newly added item.
    /// </summary>
    /// <param name="item">Item to add</param>
    /// <param name="alertInChat">Whether or not player should be alerted in Twitch Chat</param>
    /// <returns></returns>
    public GameInventoryItem PickupItem(Item item, bool alertInChat = true, bool addToServer = true)
    {
        if (item == null) return null;

        var itemInstance = Inventory.AddToBackpack(item);
        if (itemInstance == null) return null;

        if (!IsBot && addToServer)
        {
            EnqueueItemAdd(itemInstance);
        }

        var wasEquipped = EquipIfBetter(itemInstance);
        if (alertInChat && !IsBot)
        {
            GameManager.RavenBot.SendReply(this, wasEquipped
                ? Localization.MSG_PLAYER_ITEM_FOUND_EQUIPPED
                : Localization.MSG_PLAYER_ITEM_FOUND, item.Name);
        }

        return itemInstance;
    }


    public void Cheer() => playerAnimations.ForceCheer();

    public void GotoActiveChunk()
    {
        if (Chunk == null) return;
        SetDestination(Chunk.CenterPointWorld);
    }

    public void GotoStartingArea()
    {
        if (!chunkManager) chunkManager = FindAnyObjectByType<ChunkManager>();
        Chunk = null;
        SetDestination(chunkManager.GetStarterChunk().CenterPointWorld);
    }

    public void GotoClosest(TaskType type, bool silent = false)
    {
        // a newer walk replaces one saved for later: leaving the tower saved one while the island was still empty, it
        // waited out the onsen and ran after !train farming, sending a farmer to the monsters with no exp (2026-12-03)
        lateGotoClosestType = null;
        lateGotoClosestSilent = false;

        if (raidHandler.InRaid || IsAway)
        {
            return;
        }

        var onFerry = ferryHandler && ferryHandler.Active;
        var hasNotReachedFerryDestination = ferryHandler.Destination && Island != ferryHandler.Destination;

        if (onFerry || Island == null || hasNotReachedFerryDestination)
        {
            LateGotoClosest(type, silent);
            return;
        }

        if (!animator) animator = GetComponentInChildren<Animator>();

        chunkManager = GameManager.Chunks;
        Island = GameManager.Islands.FindPlayerIsland(this);
        Chunk = chunkManager.GetChunkOfType(this, type);

        hasNotReachedFerryDestination = ferryHandler.Destination && Island != ferryHandler.Destination;
        if (Island == null || hasNotReachedFerryDestination)
        {
            LateGotoClosest(type, silent);
            return;
        }

        // the islet at the foot of the world tower is a calm place: nothing to train, the player takes a place on the
        // plaza and goes on learning as on their island (WorldTower)
        if (WorldTower.Calm(this))
        {
            WorldTower.Settle(this, silent);
            return;
        }

        try
        {
            if (Chunk == null)
            {
                if (IsBot)
                {
                    return;
                }

                // nothing fits under the island's level rules: a fallback for this player's choice alone. It used to turn
                // ChunkManager.StrictLevelRequirements off for the whole game until the session settings set it again, so
                // one player at the edge changed the rules for everyone in the stream. Now: the highest area their combat
                // or skill level reaches (a healer as in SetChunk, the lowest when none, where the island's rules say
                // "level too low"), and the "not high enough" reply as before when nothing does.
                var chunks = chunkManager.GetChunksOfType(Island, type);
                var skill = GetSkill(type) ?? GetActiveSkillStat(); // if its null, then its a combat skill

                if (type == TaskType.Fighting && TrainingHealing)
                {
                    Chunk = HealerChunk();
                }
                // but if its still null, we can't do any extra step checks. Not a valid task to skill
                else if (skill != null)
                {
                    foreach (var chunk in chunks)
                    {
                        var reqCombat = chunk.GetRequiredCombatLevel();
                        var reqSkill = chunk.GetRequiredSkillLevel();

                        if ((reqCombat > 1 && Stats.CombatLevel >= reqCombat) || (reqSkill > 1 && skill.Level >= reqSkill))
                        {
                            Chunk = chunk;
                            break;
                        }
                    }
                }

                // still null? well..
                if (Chunk == null)
                {
                    if (silent)
                    {
                        return;
                    }

                    if (chunks.Count > 0)
                    {
                        var lowestReq = chunks.Lowest(x => x.GetRequiredCombatLevel() + x.GetRequiredSkillLevel());//chunks.OrderBy(x => x.GetRequiredCombatLevel() + x.GetRequiredSkillLevel()).FirstOrDefault();
                        var reqCombat = lowestReq.GetRequiredCombatLevel();
                        var reqSkill = lowestReq.GetRequiredSkillLevel();

                        var arg0 = "";
                        var arg1 = "";
                        var msg = "";

                        // the fallback above takes combat or skill level, so the reply says so (the same words as when
                        // the setting was turned off right before this)
                        if (reqCombat > 1)
                        {
                            msg = Localization.NOT_HIGH_ENOUGH_SKILL_OR_COMBAT;
                            arg0 = type.ToString();
                            arg1 = reqCombat.ToString();

                        }
                        else if (reqSkill > 1)
                        {
                            msg = Localization.NOT_HIGH_ENOUGH_SKILL;
                            arg0 = reqSkill.ToString();
                            arg1 = type.ToString();

                            if (type == TaskType.Fighting)
                            {
                                arg1 = ActiveSkill.ToString();
                            }
                        }
                        if (!GameManager.HasMessageFilter("TrainWarning"))
                            GameManager.RavenBot.SendReply(this, msg, arg0, arg1);
                        return;
                    }

                    if (!GameManager.HasMessageFilter("TrainWarning"))
                        GameManager.RavenBot.SendReply(this, Localization.CANT_TRAIN_HERE, type.ToString());
#if UNITY_EDITOR
                    Shinobytes.Debug.LogWarning($"{PlayerName}. No suitable chunk found of type '{type}'");
#endif
                    return;
                }
            }

        }
        finally
        {
            playerAnimations.ResetAnimationStates();
            taskTarget = null;
            Movement.Lock();
        }

        SetDestination(Chunk.CenterPointWorld);
    }

    public void SetChunk(TaskType type, bool silent = false)
    {
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!chunkManager) chunkManager = FindAnyObjectByType<ChunkManager>();
        if (!chunkManager)
        {
            Shinobytes.Debug.LogError($"No ChunkManager found!");
            return;
        }

        Island = GameManager.Islands.FindPlayerIsland(this);

        // the islet at the foot of the world tower is a calm place for a healer too, as GotoClosest makes it for everyone
        // else: no area, a place on the plaza and the word about it, and the island's rate (PlayerProgression.TrainAway)
        if (WorldTower.Calm(this))
        {
            Chunk = null;
            taskTarget = null;
            playerAnimations.ResetAnimationStates();
            WorldTower.Settle(this, silent);
            return;
        }

        Chunk = chunkManager.GetChunkOfType(this, type);
        if (Chunk == null && type == TaskType.Fighting && TrainingHealing) Chunk = HealerChunk();
        playerAnimations.ResetAnimationStates();
    }

    /// <summary>
    ///     A healer heals where it stands, but needs one of the island's fighting areas for its task and the island's level
    ///     rules. With strict level requirements those go by combat level alone, so a healer whose combat level is under
    ///     all of them got none and stood still with no word and no experience (Healing 370 and combat 168 on Kyo,
    ///     docs/investigations/2026-11-28-zero-xp-dj_ladylox1.md). As GotoClosest does when nothing fits: the highest
    ///     area its combat or Healing level reaches, or else the lowest, where the island's rules say "level too low".
    /// </summary>
    private Chunk HealerChunk()
    {
        if (!Island || !chunkManager) return null;
        var chunks = chunkManager.GetChunksOfType(Island, TaskType.Fighting); // highest requirement first
        if (chunks == null || chunks.Count == 0) return null;
        foreach (var chunk in chunks)
        {
            if (Stats.CombatLevel >= chunk.GetRequiredCombatLevel() || Stats.Healing.Level >= chunk.GetRequiredSkillLevel()) return chunk;
        }
        return chunks[chunks.Count - 1];
    }

    internal void RevokeControl()
    {
        this.Controlled = false;
        manualPlayerController.Active = false;
        manualPlayerController.enabled = false;
    }

    internal void EnableControl()
    {
        this.Controlled = true;
        manualPlayerController.enabled = true;
        manualPlayerController.Active = true;
    }

    internal void ToggleControl()
    {
        if (this.Controlled)
        {
            RevokeControl();
        }
        else
        {
            EnableControl();
        }
    }

    private void LateGotoClosest(TaskType type, bool silent = false)
    {
        lateGotoClosestType = type;
        lateGotoClosestSilent = silent;
    }

    private void SetTaskArgument(string taskArg)
    {
        if (taskArg == null || taskArg.Length == 0)
        {
            if (string.IsNullOrEmpty(CurrentTaskName))
                return;

            taskArg = CurrentTaskName;
        }

        taskArgument = taskArg.ToLower();//taskArguments.First();
        taskTarget = null;

        // Try to get the active skill based on the task argument.
        UpdateTrainingFlags();

        // in case we change what we train.
        // we don't want shield armor to be added to magic, ranged or healing.
        Inventory.UpdateEquipmentEffect();

        var skillStat = GetActiveSkillStat();
        if (skillStat != null)
            skillStat.ResetExperiencePerHour();
    }

    internal void UpdateTrainingFlags()
    {
        TrainingRanged = ActiveSkill == Skill.Ranged || HasTaskArgument("ranged");
        TrainingMagic = ActiveSkill == Skill.Magic || HasTaskArgument("magic");
        TrainingHealing = ActiveSkill == Skill.Healing || HasTaskArgument("heal") || HasTaskArgument("healing");
        UseLongRange = TrainingRanged || TrainingMagic || TrainingHealing;
        TrainingAll = ActiveSkill == Skill.Melee || ActiveSkill == Skill.Health || HasTaskArgument("all");
        TrainingStrength = ActiveSkill == Skill.Strength || HasTaskArgument("str");
        TrainingDefense = ActiveSkill == Skill.Defense || HasTaskArgument("def");
        TrainingAttack = ActiveSkill == Skill.Attack || HasTaskArgument("atk") || HasTaskArgument("att");

        TrainingMelee = TrainingAll || TrainingStrength || TrainingDefense || TrainingAttack;

        TrainingResourceChangingSkill =
            ActiveSkill == Skill.Woodcutting || ActiveSkill == Skill.Farming || ActiveSkill == Skill.Crafting ||
            ActiveSkill == Skill.Fishing || ActiveSkill == Skill.Gathering || ActiveSkill == Skill.Cooking || ActiveSkill == Skill.Mining ||
            HasTaskArgument("wood") || HasTaskArgument("farm") || HasTaskArgument("craft")
            || HasTaskArgument("woodcutting") || HasTaskArgument("mining")
            || HasTaskArgument("fishing") || HasTaskArgument("cooking")
            || HasTaskArgument("crafting") || HasTaskArgument("farming");
    }

    public TaskType GetTask() => currentTask;//Chunk?.ChunkType ?? TaskType.None;
    public string GetTaskArgument() => taskArgument;

    // Equip and unequip operations live in PlayerEquipmentActions. These stay so every existing
    // call site keeps working unchanged.
    internal Task<GameInventoryItem> CycleEquippedPetAsync() => EquipmentActions.CycleEquippedPetAsync();

    internal Task UnequipAllItemsAsync() => EquipmentActions.UnequipAllItemsAsync();

    internal Task UnequipAsync(GameInventoryItem item) => EquipmentActions.UnequipAsync(item);

    internal void Unequip(GameInventoryItem item) => EquipmentActions.Unequip(item);

    public void Equip(GameInventoryItem item, bool reportShieldWarning = true)
        => EquipmentActions.Equip(item, reportShieldWarning);

    public void AnnounceLevelToLowToEquip(GameInventoryItem item)
        => EquipmentActions.AnnounceLevelToLowToEquip(item);

    internal Task<bool> EquipAsync(GameInventoryItem item) => EquipmentActions.EquipAsync(item);

    internal Task<bool> EquipAsync(Item item) => EquipmentActions.EquipAsync(item);


    public void UpdateUser(User user)
    {
        if (user == null)
        {
            return;
        }

        if (user.Id == Guid.Empty)
        {
            user.Id = UserId;
        }

        // you can never not be broadcaster, but if for any reason you were not before, make sure you are now.
        IsBroadcaster = IsBroadcaster || user.IsBroadcaster;
        IsModerator = user.IsModerator;
        IsSubscriber = user.IsSubscriber;
        IsVip = user.IsVip;
        User = user;

        if (!string.IsNullOrEmpty(user.Platform))
        {
            Platform = user.Platform;
        }

        if (!string.IsNullOrEmpty(user.PlatformId))
        {
            PlatformId = user.PlatformId;
        }

        if (Id != Guid.Empty)
        {
            user.CharacterId = Id;
        }
    }

    public void SetPlayer(
        Player player,
        User user,
        StreamRaidInfo raidInfo,
        GameManager gm,
        bool prepareForCamera)
    {
        EnsureComponents();

        if (prepareForCamera)
        {
            LastChatCommandUtc = DateTime.UtcNow;
        }

        gameObject.name = player.Name;

        GameManager = gm;

        if (!GameManager && Overlay.IsOverlay)
        {
            GameManager = FindAnyObjectByType<GameManager>();
        }

        hasGameManager = !!GameManager;

        if (clanHandler && GameManager)
            clanHandler.SetClan(player.Clan, player.ClanRole, GameManager, GameManager.PlayerLogo);

        Definition = player;

        IsGameAdmin = player.IsAdmin;
        IsGameModerator = player.IsModerator;

        Id = player.Id;
        UserId = player.UserId;

        if (user == null)
        {
            user = new User(
                player.UserId,
                player.Id,
                player.UserName,
                player.Name,
                PlayerNameHexColor,
                "ravenfall",
                player.Id.ToString(),
                false, false, false, false,
                player.IsAdmin,
                player.IsModerator,
                player.Identifier);
        }
        if (user.Id == Guid.Empty)
        {
            user.Id = UserId;
        }

        PlatformId = user.PlatformId;
        Platform = user.Platform;

        if ((!string.IsNullOrEmpty(user.PlatformId) && user.PlatformId[0] == '#') || this.IsBot)
        {
            this.IsBot = true;
            this.Bot = this.gameObject.GetComponent<BotPlayerController>() ?? this.gameObject.AddComponent<BotPlayerController>();
            this.Bot.playerController = this;
        }
        Movement.Lock();
        Movement.SetAvoidancePriority(UnityEngine.Random.Range(1, 99));

        PatreonTier = player.PatreonTier;
        SkillBuild = RavenNest.Combat.SkillBuild.Parse(player.SkillBuild);
        BattlePets.Load(player.BattlePets);
        Outfits.Load(player.Outfits);
        PlayerName = player.Name;
        PlayerNameLowerCase = player.Name.ToLower();
        Stats = new Skills(player.Skills);
        Stats.Health.PlayerPool = true; // eight a Vitality level and armour health (combat v2)
        CharacterIndex = player.CharacterIndex;
        Identifier = player.Identifier;
        Resources = player.Resources;

        Raider = raidInfo;

        UpdateUser(user);

        var joinFerryAfterInitialize = false;

        ClearTask();

        FullBodySkinPath = player.FullBodySkin;

        var setTask = true;
        var inOnsen = false;

        //if (Raider != null)
        if (player.State != null && Overlay.IsGame)
        {
            raidHandler.AutoJoinCount = player.State.AutoJoinRaidCount;
            dungeonHandler.AutoJoinCount = player.State.AutoJoinDungeonCount;
            onsenHandler.IsAutoResting = player.State.IsAutoResting;

            if (player.State.RestedTime > 0)
            {
                Rested.RestedTime = player.State.RestedTime;
                Rested.ExpBoost = 2;
            }

            AutoTrainTargetLevel = player.State.AutoTrainTargetLevel;
            if (player.State.DungeonCombatStyle != null)
            {
                DungeonSkill = (Skill)player.State.DungeonCombatStyle.Value;
            }

            if (player.State.RaidCombatStyle != null)
            {
                RaidSkill = (Skill)player.State.RaidCombatStyle.Value;
            }

            Rested.AutoRestTarget = player.State.AutoRestTarget;
            Rested.AutoRestStart = player.State.AutoRestStart;

            dungeonHandler.AutoJoinCounter = player.State.AutoJoinDungeonCounter;
            raidHandler.AutoJoinCounter = player.State.AutoJoinRaidCounter;

            if (hasGameManager && Overlay.IsGame)
            {
                this.teleportHandler.islandManager = this.GameManager.Islands;
                this.teleportHandler.player = this;

                if (player.State.InOnsen && onsenHandler)
                {
                    inOnsen = true;
                }

                // fishing over the side of their own boat is saved as the island "Sea", which is no island here: they were
                // put down on the sea floor and left the boat behind (Eric_The_Blue on Discord, 2026-12-21)
                var atSea = string.IsNullOrEmpty(player.State.Island)
                    || string.Equals(player.State.Island, "Sea", StringComparison.OrdinalIgnoreCase)
                    || player.State.Island == ((int)SeaFishing.Island).ToString()
                    // no island: away from the sea in the tower, a dungeon or a raid when the game went down
                    || (string.Equals(player.State.Island, "None", StringComparison.OrdinalIgnoreCase)
                        && (player.State.InRaid || player.State.InDungeon || !GameManager.Islands.FindIsland(new Vector3(
                            (float)player.State.X.GetValueOrDefault(), (float)player.State.Y.GetValueOrDefault(), (float)player.State.Z.GetValueOrDefault()))));

                if (!atSea && player.State.X != null)
                {
                    this.Island = GameManager.Islands.Find(player.State.Island);
                    if (player.State.InDungeon)
                    {
                        if (Island)
                        {
                            this.teleportHandler.Teleport(Island.SpawnPosition);
                        }
                    }
                    else
                    {
                        var newPosition = new Vector3(
                            (float)player.State.X.Value,
                            (float)player.State.Y.Value,
                            (float)player.State.Z.Value);

                        newPosition = PlacementUtility.FindGroundPoint(newPosition);

                        var targetIsland = GameManager.Islands.FindIsland(newPosition);
                        if (targetIsland)
                        {
                            // check if we are under the water surface with this new position.
                            // if so, teleport to the spawn position instead.
                            if (newPosition.y < -3.5f)
                            {
                                newPosition = targetIsland.SpawnPosition;
                            }

                            if (inOnsen && GameManager.Onsen.RestingAreaAvailable(targetIsland))
                            {
                                this.Island = targetIsland;

                                GameManager.Onsen.Join(this);
                            }
                            else
                            {
                                inOnsen = false;
                            }
                        }

                        if (!inOnsen)
                        {
                            this.teleportHandler.Teleport(newPosition);
                        }
                    }
                }

                // could it be? are we on the ferry??
                // ... Let scheck?

                if (atSea && (
                    Mathf.Abs((float)player.State.X.GetValueOrDefault()) > 0.01 ||
                    Mathf.Abs((float)player.State.Y.GetValueOrDefault()) > 0.01 ||
                    Mathf.Abs((float)player.State.Z.GetValueOrDefault()) > 0.01))
                {
                    //setTask = false;
                    // most likely on the ferry, bub!
                    joinFerryAfterInitialize = true;
                }
                else if (!Island)
                {
                    Island = GameManager.Islands.FindPlayerIsland(this);
                }
            }
        }

        if (GameManager && GameManager.NameTags)
            GameManager.NameTags.Add(this);

        Stats.Health.Reset();
        //Inventory.EquipBestItems();
        //Equipment.HideEquipments(true); // don't show sword on join

        var itemManager = GameManager?.Items;
        if (itemManager == null)
        {
            itemManager = FindAnyObjectByType<ItemManager>();
        }

        Equipment.HideEquipments(true); // don't show sword on join

        ApplyStatusEffects(player.StatusEffects);

        this.Appearance.player = this;
        this.Appearance.gameManager = GameManager;
        Appearance.SetAppearance(player.Appearance, () =>
        {
            Inventory.Create(player.InventoryItems);
            // the server's copy of this inventory starts from the same items (RavenNest.SDK.V2.InventorySync)
            if (!IsBot) GameManager.RavenNest?.V2?.InventoryFeed.Seed(Id, player.InventoryItems);
            hasBeenInitialized = true;
            //if (joinOnsenAfterInitialize)
            //{
            //    GameManager.Onsen.Join(this);
            //}

            if (AwayTaskLog.Take(Id, out var trained) && setTask)
            {
                // the game went down while they were in the tower or a dungeon: what they trained outside, not its skill
                SetTask(trained.Task, trained.Argument, true);
            }
            else if (setTask && !string.IsNullOrEmpty(player.State.Task))
            {
                SetTask(player.State.Task, player.State.TaskArgument ?? player.State.Task);
            }

            if (joinFerryAfterInitialize)
            {
                Movement.Lock();
                ferryHandler.RestoreAtSea();
            }

            // check if the player object has a full body skin assigned or not
            // this will override any item based skins.
            if (!string.IsNullOrEmpty(FullBodySkinPath))
            {
                PlayerSkinObject skin = itemManager.GetSkin(FullBodySkinPath);
                if (skin != null)
                {
                    ApplyPlayerFullBodySkin(skin);
                }
            }
        }, prepareForCamera, false); // Inventory.Create will update the appearance.
    }

    public void SetTask(TaskType task, string arg = null, bool silent = false)
    {
        // if our active scheduled action is to brew|craft|cook etc
        // and we set a new task that is the same as the target action
        // do not interrupt, otherwise interrupt.

        if (activeScheduledAction != null &&
            activeScheduledAction.Tag != null &&
            (TaskType)activeScheduledAction.Tag != task)
        {
            InterruptAction();
        }

        SetTask(task.ToString(), arg, silent);
    }

    /// <summary>
    /// Sets the current task for the player, determining the activity to perform and its associated parameters.
    /// </summary>
    /// <remarks>This method attempts to match the provided task name to a valid task. If the task name is
    /// invalid, it uses a Levenshtein distance algorithm to suggest the closest matching task. If no valid match is
    /// found or the match is too distant, the task is not set. Certain conditions, such as being in a duel, raid, or
    /// dungeon, may restrict task changes.</remarks>
    /// <param name="targetTaskName">The name of the task to set. This can be a valid task name or a close approximation.</param>
    /// <param name="args">Optional arguments associated with the task. Defaults to <see langword="null"/> if not provided.</param>
    /// <param name="silent">A value indicating whether to suppress feedback messages. If <see langword="true"/>, no messages will be sent to
    /// the player for invalid tasks or suggestions.</param>
    public void SetTask(string targetTaskName, string args = null, bool silent = false)
    {
        if (string.IsNullOrEmpty(targetTaskName))
        {
            return;
        }

        targetTaskName = targetTaskName.Trim();
        var t = targetTaskName.ToLower();

        // this needs to be fixed in the bot, but lets allow it for now.
        if (t.StartsWith("brewing"))
        {
            targetTaskName = "Alchemy";
        }

        // Taming is not a task: it trains while a battle pet is out, with whatever is trained ("taming" is two letters from farming)
        if (t == "taming" || t == "tame" || t == "pets")
        {
            if (!silent) GameManager.RavenBot.SendReply(this, Localization.MSG_TRAIN_TAMING);
            return;
        }

        // Sailing is the ferry, not a task: the server keeps "Sailing" as a sailor's task, and the closest task name to
        // it was Mining, so a sailor restored after a restart was given Mining (and took it into a tower town)
        if (t == "sailing" || t == "sail")
        {
            return;
        }

        if (!Enum.TryParse<TaskType>(targetTaskName, true, out var type) || type == TaskType.None)
        {
            var score = int.MaxValue;

            foreach (var tt in Enum.GetValues(typeof(TaskType)).OfType<TaskType>())
            {
                var s = ItemResolver.LevenshteinDistance(targetTaskName.ToLower(), tt.ToString().ToLower());
                if (s < score)
                {
                    score = s;
                    type = tt;
                }
            }

            if (type == TaskType.None || score > 3)
            {
                if (score > 3)
                {
                    if (!silent)
                    {
                        GameManager.RavenBot.SendReply(this, Localization.MSG_TRAINING_NOT_TRAINABLE_SUGGEST, targetTaskName, type.ToString());
                    }
                }
                return;
            }
        }

        TimeSinceLastTaskChange = 0f;

        if (string.IsNullOrEmpty(args))
        {
            args = targetTaskName.ToLower();
        }

        var skill = Skill.None;
        if (type != TaskType.Fighting)
        {
            skill = SkillUtilities.ParseSkill(targetTaskName);
        }
        else if (!string.IsNullOrEmpty(args))
        {
            skill = SkillUtilities.ParseSkill(args);
        }

        if (Overlay.IsOverlay || duelHandler.InDuel)
        {
            currentTask = type;
            CurrentTaskName = currentTask.ToString();
            SetTaskArgument(args);
            return;
        }

        // a new task at sea means going ashore, except fishing from an own boat at anchor (docs/own-boats.md); a guest
        // aboard someone's boat keeps their seat, their line going in when the owner drops anchor
        var fishingAtAnchor = type == TaskType.Fishing && ferryHandler
            && (ferryHandler.OnOwnBoat && ferryHandler.OwnBoat.State == OwnBoat.Course.Anchored || ferryHandler.IsGuest);
        if (ferryHandler && ferryHandler.Active && !fishingAtAnchor && !IsAway)
        {
            ferryHandler.BeginDisembark();
        }
        var Game = GameManager;
        if (Game.Arena && Game.Arena.HasJoined(this) && !Game.Arena.Leave(this))
        {
            if (!silent)
            {
                Shinobytes.Debug.Log(PlayerName + " task cannot be done as you're inside the arena.");
            }
            return;
        }

        if (onsenHandler.InOnsen)
        {
            this.onsenHandler.Exit();
            this.onsenHandler.HoldAutoRest(); // a new task: give it time before auto rest takes them back
        }

        // resting in a tower town ends with a new task (training there goes on at the island's rate)
        if (towerHandler != null && towerHandler.Resting) towerHandler.StopResting();

        if (Game.Arena.HasJoined(this))
        {
            Game.Arena.Leave(this);
        }

        var isCombatSkill = skill.IsCombatSkill();

        if (raidHandler.InRaid && !isCombatSkill)
        {
            Game.Raid.Leave(this);
        }

        if (dungeonHandler.InDungeon && !isCombatSkill)
        {
            return;
        }

        if (ActiveSkill.IsCombatSkill() && !isCombatSkill)
        {
            Equipment.HideEquipments();
        }

        if (isCombatSkill)
        {
            if (raidHandler.InRaid)
            {
                RaidSkill = skill;
            }

            if (dungeonHandler.InDungeon)
            {
                DungeonSkill = skill;
            }
        }

        ActiveSkill = Skills.SkillTypeListIds.Contains((int)skill) ? skill : Skill.None;
        currentTask = type;
        CurrentTaskName = currentTask.ToString();
        SetTaskArgument(args);

        if (!silent && towerHandler != null) towerHandler.TaskPicked(type, GetTaskArgument(), isCombatSkill || type == TaskType.Fighting);

        if (raidHandler.InRaid || IsAway)
        {
            return;
        }

        // training healing is enough if you stay in place.
        if (TrainingHealing)
        {
            SetChunk(type, silent);
        }
        else
        {
            GotoClosest(type, silent);
        }
    }

    public void SetTaskBySkillSilently(Skill skill)
    {
        ActiveSkill = skill;
        currentTask = skill.GetTaskType();
        CurrentTaskName = currentTask.ToString();
        SetTaskArgument(skill.ToString());
    }

    public void SetTaskBySkillSilently(Skill skill, int targetLevel)
    {
        SetTaskBySkillSilently(skill);
        AutoTrainTargetLevel = targetLevel;
    }

    [NonSerialized] public ExpGainState CurrentExpGainState;
    internal bool IsObserved;

    //[NonSerialized]
    //public bool CanBeControlledByStreamer;
    private DateTime? badIslandTimeStart = null;
    private DateTime? badIslandReportTime = null;
    [NonSerialized] public float LastExecutedTaskTime;

    internal void SetExpGainState(ExpGainState state, SkillStat activeSkill)
    {
        if (state != CurrentExpGainState)
        {
            CurrentExpGainState = state;
        }

        if (state == ExpGainState.LevelTooHigh || state == ExpGainState.LevelTooLow)
        {
            // in case our level is too high or too low,
            // we should warn the user about it and if they don't change skill themselves or move to a different location
            // since this can be intentional behaviour if a player is trying to help new players level up.
            // we will let the streamer decide whether or not the player should be traveling to their recommended island.

            // 1. if player has not gained any exp due to level too high or too low for the past 5 minutes send a notification
            // 2. streamer can now use !sail <destination> <user> to send the player to the recommended island.

            //var activeSkill = GetActiveSkillStat();
            if (activeSkill == null)
            {
                activeSkill = GetActiveSkillStat();
            }
            if (activeSkill == null)
            {
                return;
            }

            var recommendedIsland = IslandManager.GetSuitableIsland(activeSkill.Level);

            if (recommendedIsland != this._island?.Island)
            {

                var now = DateTime.UtcNow;

                if (badIslandTimeStart == null)
                {
                    badIslandTimeStart = now;
                    badIslandReportTime = null;
                }
                else
                {
                    var timeBetweenNotifications = badIslandReportTime == null
                        ? PlayerSettings.Instance.NoExpGainWarningMinutes
                        : PlayerSettings.Instance.NoExpGainWarningMinutes * 5;

                    var noExpTime = now - badIslandTimeStart.Value;
                    var reportTime = now - (badIslandReportTime ?? badIslandTimeStart).Value;
                    if (reportTime.TotalMinutes >= timeBetweenNotifications)
                    {
                        //this.CanBeControlledByStreamer = true;
                        badIslandReportTime = now;

                        if (PlayerSettings.Instance.AnnounceNoExpGain.GetValueOrDefault())
                        {
                            GameManager.RavenBot.SendReply(this,
                                Localization.MSG_TRAINING_NO_EXP_RECOMMENDED_ISLAND, 
                                Math.Round(noExpTime.TotalMinutes, 1),
                                recommendedIsland.ToString(),
                                recommendedIsland.ToString(),
                                this.PlayerName);
                        }
                    }
                }
            }

            // ClearTask();
        }
        else
        {
            badIslandTimeStart = null;
            badIslandReportTime = null;
        }

        if (IsObserved && GameManager.ObservedPlayerDetails)
        {
            GameManager.ObservedPlayerDetails.SetExpGainState(state);
        }
    }

    public void ResetPlayerControl()
    {
        //this.CanBeControlledByStreamer = false;
        badIslandTimeStart = null;
        badIslandReportTime = null;
    }

    public void ClearTask()
    {
        // if we are fighting, we have to stop fighting.
        var combatTarget = CombatTarget;
        if (combatTarget != null)
        {
            var enemy = combatTarget as EnemyController;
            if (enemy)
            {
                enemy.RemoveAttacker(this);
            }
        }

        currentTask = TaskType.None;
        CurrentTaskName = null;
        taskArgument = null;//taskArguments.First();
        taskTarget = null;

        ActiveSkill = Skill.None;

        UpdateTrainingFlags();

        if (Inventory)
        {
            // in case we change what we train.
            // we don't want shield armor to be added to magic, ranged or healing.
            Inventory.UpdateEquipmentEffect();
        }
    }

    public bool Fish(FishingController fishingSpot)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = fishingAnimationTime;
        InCombat = false;
        Movement.Lock();

        Equipment.ShowFishingRod();
        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Fishing || currentAnimState != PlayerAnimationState.Fishing)
        {
            lastTrainedSkill = Skill.Fishing;
            playerAnimations.StartFishing();
            return true;
        }

        playerAnimations.Fish();
        GameSounds.Play(SoundKind.WaterSplash, fishingSpot.transform.position, 0.6f, 0.7f, this);

        LookAt(fishingSpot.LookTransform);

        if (fishingSpot.Fish(this))
        {
            Island.Statistics.FishCaught++;
            // the banana island's lagoon sometimes gives up a soggy treasure map (docs/banana-island.md)
            if (Island.Island == IslandController.MangroveIsland) TreasureHunt.FishedUp(this);

            var factor = GetExpFactor(out var state);
            SetExpGainState(state, Stats.Fishing);
            if (AutoTrainTargetLevel <= 0 || AutoTrainTargetLevel > Stats.Fishing.Level)
                AddExp(Skill.Fishing, factor);

            //var amount = fishingSpot.Resource * Mathf.FloorToInt(Stats.Fishing.CurrentValue / 10f);
            //Statistics.TotalFishCollected += (int)amount;
        }

        return true;
    }

    /// <summary>
    /// A cast over the side of an own boat at anchor (docs/own-boats.md, phase 3): as <see cref="Fish"/>, with the sea
    /// where the line goes in and no island to count on; the catch itself comes from the server, as on land.
    /// </summary>
    public void FishAtSea(Vector3 water)
    {
        LastExecutedTaskTime = Time.time;
        InCombat = false;
        Equipment.ShowFishingRod();
        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Fishing || currentAnimState != PlayerAnimationState.Fishing)
        {
            lastTrainedSkill = Skill.Fishing;
            playerAnimations.StartFishing();
            return;
        }

        playerAnimations.Fish();
        GameSounds.Play(SoundKind.WaterSplash, water, 0.6f, 0.7f, this);
        if (AutoTrainTargetLevel <= 0 || AutoTrainTargetLevel > Stats.Fishing.Level)
            AddExp(Skill.Fishing, 1d);
    }

    public bool Cook(CraftingStation craftingStation)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = cookingAnimationTime;
        Movement.Lock();
        InCombat = false;

        Equipment.HideEquipments();

        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Cooking || currentAnimState != PlayerAnimationState.Cooking)
        {
            lastTrainedSkill = Skill.Cooking;
            playerAnimations.StartCooking();
            return true;
        }

        LookAt(craftingStation.transform);
        GameSounds.Play(SoundKind.Sizzle, craftingStation.transform.position, 0.5f, 0.2f, this);

        if (craftingStation.Craft(this) && Chunk != null)
        {
            var factor = Chunk.CalculateExpFactor(this, out var state);

            SetExpGainState(state, Stats.Cooking);

            if (AutoTrainTargetLevel <= 0 || AutoTrainTargetLevel > Stats.Cooking.Level)
                AddExp(Skill.Cooking, factor);//, craftingStation.GetExperience(this));
        }

        return true;
    }

    public bool Brew(CraftingStation craftingStation)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = craftingAnimationTime;
        Movement.Lock();
        InCombat = false;

        //Equipment.ShowHammer();
        Equipment.HideEquipments();
        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Alchemy || currentAnimState != PlayerAnimationState.Brewing)
        {
            lastTrainedSkill = Skill.Alchemy;
            playerAnimations.StartBrewing();
            return true;
        }

        playerAnimations.Brew();
        GameSounds.Play(SoundKind.Bubbles, craftingStation.transform.position, 0.5f, 0.2f, this);
        //playerAnimations.StartBrewing();

        LookAt(craftingStation.transform);
        if (craftingStation.Craft(this) && Chunk != null)
        {
            var factor = Chunk.CalculateExpFactor(this, out var state);

            SetExpGainState(state, Stats.Alchemy);

            if (factor > 0)
            {
                AddExp(Skill.Alchemy, factor);//, craftingStation.GetExperience(this));
            }
        }

        return true;
    }

    public bool Craft(CraftingStation craftingStation)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = craftingAnimationTime;
        Movement.Lock();
        InCombat = false;

        Equipment.ShowHammer();
        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Crafting || currentAnimState != PlayerAnimationState.Crafting)
        {
            lastTrainedSkill = Skill.Crafting;
            playerAnimations.StartCrafting();
            return true;
        }

        playerAnimations.Craft();
        GameSounds.Play(UnityEngine.Random.value < 0.6f ? SoundKind.Hammer : SoundKind.Saw, craftingStation.transform.position, 0.6f, 0.3f, this);

        LookAt(craftingStation.transform);
        if (craftingStation.Craft(this) && Chunk != null)
        {
            var factor = Chunk.CalculateExpFactor(this, out var state);

            SetExpGainState(state, Stats.Crafting);

            if (AutoTrainTargetLevel <= 0 || AutoTrainTargetLevel > Stats.Crafting.Level)
                AddExp(Skill.Crafting, factor);//, craftingStation.GetExperience(this));
        }

        return true;
    }

    public bool Mine(RockController rock)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = mineRockAnimationTime;
        InCombat = false;
        Movement.Lock();

        Equipment.ShowPickAxe();

        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Mining || currentAnimState != PlayerAnimationState.Mining)
        {
            lastTrainedSkill = Skill.Mining;
            playerAnimations.StartMining();
            return true;
        }

        playerAnimations.Mine();
        GameSounds.Play(SoundKind.RockImpact, rock.transform.position, 0.8f, 0.35f, this);

        LookAt(rock.transform);

        if (rock.Mine(this) && Chunk != null)
        {
            Island.Statistics.RocksMined++;

            var factor = Chunk.CalculateExpFactor(this, out var state);

            SetExpGainState(state, Stats.Mining);

            if (AutoTrainTargetLevel <= 0 || AutoTrainTargetLevel > Stats.Mining.Level)
                AddExp(Skill.Mining, factor);
            //var amount = rock.Resource * Mathf.FloorToInt(Stats.Mining.CurrentValue / 10f);
            //Statistics.TotalOreCollected += (int)amount;
        }
        return true;
    }
    public bool Farm(FarmController farm)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = rakeAnimationTime;
        InCombat = false;
        Movement.Lock();

        Equipment.ShowRake();
        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Farming || currentAnimState != PlayerAnimationState.Farming)
        {
            lastTrainedSkill = Skill.Farming;
            playerAnimations.StartFarming();
            return true;
        }

        LookAt(farm.transform);
        GameSounds.Play(SoundKind.Soil, farm.transform.position, 0.6f, 0.3f, this);

        if (farm.Farm(this) && Chunk != null)
        {
            Island.Statistics.CropsHarvested++;

            var factor = Chunk.CalculateExpFactor(this, out var state);

            SetExpGainState(state, Stats.Farming);

            if (AutoTrainTargetLevel <= 0 || AutoTrainTargetLevel > Stats.Farming.Level)
                AddExp(Skill.Farming, factor);

            //var amount = farm.Resource * Mathf.FloorToInt(Stats.Farming.MaxLevel / 10f);
            //Statistics.TotalWheatCollected += amount;
        }

        return true;
    }

    public bool Cut(ResourceTarget tree)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = chompTreeAnimationTime;
        InCombat = false;
        Movement.Lock();

        Equipment.ShowHatchet();

        var currentAnimState = playerAnimations.State;
        if (lastTrainedSkill != Skill.Woodcutting || currentAnimState != PlayerAnimationState.Woodcutting)
        {
            lastTrainedSkill = Skill.Woodcutting;
            playerAnimations.StartWoodcutting();
            return true;
        }

        playerAnimations.Chop(0);

        //StartCoroutine(DamageTree(tree));
        var startTime = Time.time;

        ActionSystem.Run(() => DamageTree(tree, startTime), true);

        return true;
    }

    private bool Gather(ResourceTarget gather, float startTime)
    {
        try
        {
            if (gather == null || Chunk == null || sessionStats == null || isDestroyed)
            {
                Debug.LogWarning($"{name} unable to process gather, target or chunk is null or player has been destroyed.");
                return true;
            }

            LastExecutedTaskTime = Time.time;
            var delta = Time.time - startTime;
            var actionTime = chompTreeAnimationTime / 2f;
            if (delta < actionTime)
                return false;

            // the hands are in the plants now
            GameSounds.Play(SoundKind.Foliage, gather.Position, 0.55f, 0f, this);

            if (!gather.Gather(this))
                return false;

            sessionStats.IncrementGather();

            if (Island)
            {
                Island.Statistics.ItemsGathered++;
                // on the banana island, the monkeys get their share (docs/banana-island.md)
                if (Island.Island == IslandController.MangroveIsland) BananaPile.Add(BananaPile.PerGather);
            }

            // everyone who targeted the spot gets the exp, gathered by them or not; deliberate
            var gatherers = gather.Targeters;
            for (var i = 0; i < gatherers.Count; ++i)
            {
                var player = gatherers[i];
                if (player == null || !player || player.isDestroyed)
                {
                    continue;
                }

                var factor = Chunk.CalculateExpFactor(player, out var state);

                player.SetExpGainState(state, player.Stats.Gathering);

                if (player.AutoTrainTargetLevel <= 0 || player.AutoTrainTargetLevel > player.Stats.Gathering.Level)
                    player.AddExp(Skill.Gathering, factor);
            }

            return true;
        }
        catch (Exception exc)
        {
            var pos = gather.Position;
            Shinobytes.Debug.LogError($"Unable to gather from {gather.Name} at x{pos.x} y{pos.y} z{pos.z}: " + exc.Message);
            return false;
        }
    }

    public bool Gather(ResourceTarget gather)
    {
        LastExecutedTaskTime = Time.time;
        actionTimer = rakeAnimationTime;
        InCombat = false;
        Movement.Lock();

        Equipment.HideEquipments();
        lastTrainedSkill = Skill.Gathering;
        playerAnimations.Gather(gather.KneelToGather);

        LookAt(gather.Position);

        var startTime = Time.time;

        ActionSystem.Run(() => Gather(gather, startTime), true);

        return true;
    }

    // Attack and heal execution lives in PlayerCombat. These stay so every existing call site
    // keeps working unchanged.
    public bool Attack(PlayerController player) => Combat.Attack(player);

    public bool Attack(EnemyController enemy) => Combat.Attack(enemy);

    public bool Heal(PlayerController target) => Combat.Heal(target);

    public AttackType GetAttackType() => Combat.GetAttackType();

    public bool HealTarget(IAttackable target, float hitTime, float startTime)
        => Combat.HealTarget(target, hitTime, startTime);

    public bool DamageEnemy(IAttackable enemy, float hitTime, float startTime)
        => Combat.DamageEnemy(enemy, hitTime, startTime);

    public bool DamageTree(ResourceTarget tree, float startTime) => Combat.DamageTree(tree, startTime);


    #region Manage EXP/Resources

    // Experience gain now lives in PlayerProgression. These remain so every existing call site
    // keeps working unchanged; they are the public surface of this controller.
    public double GetTierExpMultiplier() => Progression.GetTierExpMultiplier();

    public double GetExpMultiplier(Skill skill) => Progression.GetExpMultiplier(skill);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double GetMultiplierFactor() => Progression.GetMultiplierFactor();

    public double GetExpFactor(out ExpGainState state) => Progression.GetExpFactor(out state);

    public double GetExperience(Skill skill, double factor) => Progression.GetExperience(skill, factor);

    public void AddExp(Skill skill, double factor = 1) => Progression.AddExp(skill, factor);

    /// <summary>Enemies this player helped defeat since the game started; the saves carry it to the server for quests.</summary>
    public long EnemiesDefeated;

    /// <summary>
    ///     Adds experience based on the given factor to the currently trained skill.
    /// </summary>
    public bool AddExp(double factor = 1) => Progression.AddExp(factor);


    /// <summary>
    ///     Coins promised to a spend the server has not answered yet (the regatta's meddling, hero mode's elites), so a
    ///     second command cannot spend them again in the meantime. Never taken off <see cref="Resources"/>: the coins
    ///     there are the server's (its ResourceUpdate sets them), and changing them here raced that update.
    /// </summary>
    [NonSerialized] public long CoinsOnHold;

    /// <summary>The coins a command may spend now: the server's amount less what is on hold.</summary>
    public double SpendableCoins => Resources.Coins - CoinsOnHold;

    /// <summary>
    ///     Only for characters the game owns itself (bots, the Ravebridge character). A real character's coins are the
    ///     server's: never change them here, its coin update brings the new amount.
    /// </summary>
    public void RemoveResource(Resource resource, double amount)
    {
        switch (resource)
        {
            case Resource.Mining:
                Resources.Ore -= amount;
                break;
            case Resource.Woodcutting:
                Resources.Wood -= amount;
                break;
            case Resource.Fishing:
                Resources.Fish -= amount;
                break;
            case Resource.Farming:
                Resources.Wheat -= amount;
                break;
            case Resource.Currency:
                Resources.Coins -= amount;
                break;
        }
    }

    public void AddResource(Resource resource, double amount, bool allowMultiplier = true)
    {
        amount = Math.Max(1, amount);

        switch (resource)
        {
            case Resource.Mining:
                Resources.Ore += amount;
                break;
            case Resource.Woodcutting:
                Resources.Wood += amount;
                break;
            case Resource.Fishing:
                Resources.Fish += amount;
                break;
            case Resource.Farming:
                Resources.Wheat += amount;
                break;
            case Resource.Currency:
                Resources.Coins += amount;
                break;
        }
    }

    //private void AddTimeExp()
    //{
    //    timeExpTimer -= GameTime.deltaTime;
    //    if (timeExpTimer <= 0)
    //    {
    //        if (AddExpToActiveSkillStat(ExpOverTime, true))
    //        {
    //            timeExpTimer = 1f;
    //        }
    //    }
    //}

    //AsSkill
    // internal rather than private: PlayerProgression raises this when a skill levels up.
    internal void CelebrateSkillLevelUp(Skill skill, int levelCount)
    {
        // percent enchantments ("Strength 10%") are worked out from the level, so they grow with it
        UpdateEquipmentEffect();
        CelebrateLevelUp();// skill.ToString(), levelCount);
    }

    private void CelebrateLevelUp()//(string skillName, int levelCount)
    {
        if (playerAnimations)
            playerAnimations.Cheer();
        //gameManager.PlayerLevelUp(this, GetSkill(skillName));
        if (effectHandler)
            effectHandler.LevelUp();
    }

    #endregion

    private void DoTask()
    {
        if (Chunk == null)
        {
            Shinobytes.Debug.LogError("Cannot do task if we do not know in which chunk we are. :o");
            return;
        }

        if (taskTarget != null)
        {
            var taskCompleted = Chunk.IsTaskCompleted(this, taskTarget);
            if (taskCompleted)
            {
                LastExecutedTaskTime = GameTime.time;
                Movement.Unlock();
            }
            else
            {
                if (!Chunk.CanExecuteTask(this, taskTarget, out var reason))
                {
                    if (reason == TaskExecutionStatus.InvalidTarget)
                    {
                        taskTarget = Chunk.GetTaskTarget(this);
                        if (taskTarget == null)
                            return;

                        Chunk.TargetAcquired(this, taskTarget);
                        return;
                    }

                    if (reason == TaskExecutionStatus.OutOfRange)
                    {
                        // Charge or Lunge: a dash to an enemy that is out of reach
                        if (taskTarget is EnemyController && Combat.CloseGap(GetTaskTargetPosition(taskTarget), GetAttackRange())) return;
                        if (!SetDestination(GetTaskTargetPosition(taskTarget)) && Movement.PathStatus == NavMeshPathStatus.PathInvalid)
                        {
                            // path is invalid, this target is therefor invalid.
                            Chunk.SetTargetInvalid(taskTarget);

                            // turn off local avoidance as well.
                            Movement.DisableLocalAvoidance();

                            taskTarget = null;
                        }
                    }

                    return;
                }
                else
                {
                    LastExecutedTaskTime = GameTime.time;
                }

                if (Chunk.ExecuteTask(this, taskTarget))
                {
                    LastExecutedTaskTime = GameTime.time;
                    return;
                }
            }
        }

        taskTarget = Chunk.GetTaskTarget(this);
        if (taskTarget == null)
        {
            return;
        }

        Chunk.TargetAcquired(this, taskTarget);

        if (!Chunk.CanExecuteTask(this, taskTarget, out var exeTaskReason))
        {
            if (exeTaskReason == TaskExecutionStatus.OutOfRange)
            {
                // Charge or Lunge: a dash to an enemy that is out of reach
                if (taskTarget is EnemyController && Combat.CloseGap(GetTaskTargetPosition(taskTarget), GetAttackRange())) return;
                SetDestination(GetTaskTargetPosition(taskTarget));
            }

            return;
        }

        Chunk.ExecuteTask(this, taskTarget);
        LastExecutedTaskTime = GameTime.time;
    }

    /// <summary>
    /// Played by hand (ManualPlayerController): the task of a clicked target, without walking off to the closest
    /// training spot. The target's own training spot does the work, as it does in automatic play.
    /// </summary>
    public void SetManualTask(TaskType type, string args, Chunk chunk, object target)
    {
        args ??= type.ToString().ToLower();
        if (currentTask != type || taskArgument != args)
        {
            var skill = type == TaskType.Fighting ? SkillUtilities.ParseSkill(args) : SkillUtilities.ParseSkill(type.ToString());
            if (ActiveSkill.IsCombatSkill() && !skill.IsCombatSkill()) Equipment.HideEquipments();
            ActiveSkill = Skills.SkillTypeListIds.Contains((int)skill) ? skill : Skill.None;
            currentTask = type;
            CurrentTaskName = currentTask.ToString();
            SetTaskArgument(args);
            TimeSinceLastTaskChange = 0f;
        }
        Chunk = chunk;
        taskTarget = target;
        if (chunk != null && target != null) chunk.TargetAcquired(this, target);
    }

    /// <summary>One step of the clicked target's task: into range, then the action. False once it is done or gone.</summary>
    /// <summary>How far from a target the end of a path that cannot reach it may be for the target to be worked anyway.</summary>
    private const float PartialPathReach = 5f;

    public bool DoManualTask()
    {
        if (Chunk == null || taskTarget == null) return false;
        if (Chunk.IsTaskCompleted(this, taskTarget))
        {
            taskTarget = null;
            Movement.Unlock();
            return false;
        }

        if (!Chunk.CanExecuteTask(this, taskTarget, out var reason))
        {
            if (reason == TaskExecutionStatus.OutOfRange)
            {
                // as near as the path gets: rocks packed close together leave some with no walkable spot within their
                // reach, and the character stood at the path's end for ever, doing nothing (the user, 2026-11-04: a click
                // on one of Ravebridge's tin rocks). From there, a few metres off, it works the target all the same.
                if (taskTarget is not IAttackable && Movement.PathStatus == NavMeshPathStatus.PathPartial && !Movement.IsMoving
                    && Vector3.Distance(Position, GetTaskTargetPosition(taskTarget)) <= PartialPathReach)
                {
                    Chunk.ExecuteTask(this, taskTarget);
                    LastExecutedTaskTime = GameTime.time;
                    return true;
                }

                // Charge or Lunge: a dash to an enemy that is out of reach
                if (taskTarget is EnemyController && Combat.CloseGap(GetTaskTargetPosition(taskTarget), GetAttackRange())) return true;
                if (!SetDestination(GetTaskTargetPosition(taskTarget)) && Movement.PathStatus == NavMeshPathStatus.PathInvalid)
                {
                    taskTarget = null;
                    return false;
                }
                return true;
            }
            if (reason == TaskExecutionStatus.InvalidTarget)
            {
                taskTarget = null;
                return false;
            }
            return true;
        }

        Chunk.ExecuteTask(this, taskTarget);
        LastExecutedTaskTime = GameTime.time;
        return true;
    }

    private Vector3 GetTaskTargetPosition(object obj)
    {
        if (obj is IAttackable attackable)
        {
            return attackable.Position;
        }

        if (obj is Transform t)
        {
            return t.position;
        }

        if (obj is MonoBehaviour b)
        {
            return b.transform.position;
        }

        if (obj is ResourceTarget resource)
        {
            return resource.Position;
        }

        return Position;
    }

    //private Transform GetTaskTargetTransform(object obj)
    //{
    //    return (obj as IAttackable)?.Transform ?? (obj as Transform) ?? (obj as MonoBehaviour)?.transform;
    //}

    #region Transform Adjustments

    private void LookAt(Transform targetTransform)
    {
        LookAt(targetTransform.position);
    }

    private void LookAt(Vector3 targetPosition)
    {
        var rotBefore = transform.eulerAngles;
        transform.LookAt(targetPosition);

        var rotAfter = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(rotAfter.x, rotBefore.y, rotAfter.z);
    }

    public bool SetDestination(Vector3 position)
    {
        InCombat = duelHandler.InDuel || attackTarget;
        return Movement.SetDestination(position);
    }

    public void SetPosition(Vector3 position)
    {
        this.Movement.SetPosition(position);
        this.Island = GameManager.Islands.FindPlayerIsland(this);
    }

    #endregion

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SkillStat GetSkill(string skillName) => Stats.GetSkillByName(skillName);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SkillStat GetSkill(Skill skill) => Stats[skill];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SkillStat GetSkill(TaskType type)
    {
        switch (type)
        {
            case TaskType.Cooking: return Stats.Cooking;
            case TaskType.Crafting: return Stats.Crafting;
            case TaskType.Farming: return Stats.Farming;
            case TaskType.Gathering: return Stats.Gathering;
            case TaskType.Alchemy: return Stats.Alchemy;
            case TaskType.Fishing: return Stats.Fishing;
            case TaskType.Woodcutting: return Stats.Woodcutting;
            case TaskType.Mining: return Stats.Mining;
        }
        return null;
    }

    internal SkillStat GetActiveSkillStat()
    {
        if (string.IsNullOrEmpty(taskArgument)) return null;
        var skill = ActiveSkill;//GetActiveSkill();
        if (skill == Skill.None) return null;
        return Stats[skill];
    }

    public void ClearAttackers()
    {
        AttackerNames.Clear();
        Attackers.Clear();
    }

    // ---- combat v2: skill trees -------------------------------------------------------------------------------

    /// <summary>The skill tree choices from the server (docs/combat-skills-design.md): passives count like gear stats.</summary>
    [NonSerialized] public RavenNest.Combat.SkillBuild SkillBuild = new RavenNest.Combat.SkillBuild();

    /// <summary>Uses the loadout's actives by themselves (combat v2).</summary>
    public CombatSkillRunner SkillRunner => skillRunner ??= new CombatSkillRunner(this);
    [NonSerialized] private CombatSkillRunner skillRunner;

    /// <summary>A shield from Barrier or a heal with Warding Light: taken off before health until it runs out.</summary>
    [NonSerialized] public int CombatShield;
    [NonSerialized] public float CombatShieldUntil;

    // Last Stand: once per fight; a fight ends after 10 s without being hit
    [NonSerialized] private bool lastStandUsed;
    [NonSerialized] private float lastHitTime;

    /// <summary>The server changed the skill build (!learn, !loadout, !respec): passives and the loadout follow.</summary>
    public void ApplySkillBuild(string build)
    {
        var before = SkillBuild;
        SkillBuild = RavenNest.Combat.SkillBuild.Parse(build);
        UpdateEquipmentEffect();
        // the battle pet follows its owner's Beastmaster nodes
        if (battlePets != null) battlePets.BuildChanged(before);
    }

    public void AddShield(int amount, float seconds)
    {
        if (amount <= 0) return;
        if (Time.time > CombatShieldUntil) CombatShield = 0;
        CombatShield = Mathf.Max(CombatShield, amount);
        CombatShieldUntil = Mathf.Max(CombatShieldUntil, Time.time + seconds);
    }

    public bool Heal(int amount)
    {
        if (!transform || transform == null)
            return false;

        if (Stats == null || Stats.IsDead)
            return false;

        // level sync on a tower floor or in a gate: a heal is the same share of the pool as it would be of the synced one
        if (amount > 0) amount = Mathf.RoundToInt(amount * SyncHealthScale);

        // more healing received (Resilience)
        if (CombatRules.Enabled && amount > 0)
        {
            var received = EquipmentStats.Gear(RavenNest.Combat.GearStat.HealingReceived);
            if (received != 0) amount = Mathf.Max(0, Mathf.RoundToInt(amount * (float)(1 + received)));
        }

        if (!damageCounterManager)
            damageCounterManager = FindAnyObjectByType<DamageCounterManager>();

        // no number for a heal that restores nothing (a healer with nobody to heal heals itself at full health)
        if (damageCounterManager && amount > 0 && (Stats.Health == null || Stats.Health.CurrentValue < Stats.Health.MaxValue))
            damageCounterManager.Add(transform, amount, true);

        if (Stats.Health != null)
            Stats.Health.Add(amount);

        // Shared Mending (Beastmaster): what heals the owner heals the pet by the same share
        if (CombatRules.Enabled && amount > 0 && battlePets != null && SkillBuild != null && SkillBuild.HealsReachPet && Stats.Health != null)
            battlePets.OwnerHealed(amount, Stats.Health.MaxValue);

        if (healthBar != null && healthBar) healthBar.UpdateHealth();
        return true;
    }

    public bool TakeDamage(IAttackable attacker, int damage)
    {
        if (Stats.IsDead)
        {
            return false;
        }

        // the hero's aura, a dodge's moment and the war cry's guard (HeroController)
        var hero = HeroController.Active;
        if (hero && hero.Player == this) damage = hero.AdjustTaken(attacker, damage);
        else
        {
            // a wave enemy's blow on a viewer is a share of the viewer's health (WaveRun.ViewerBlow)
            var run = WaveRun.Current;
            if (run && attacker is EnemyController enemy && run.Owns(enemy)) damage = run.ViewerBlow(enemy, this);
            if (hero && damage > 1 && hero.IsTaunting(this)) damage /= 2;
        }

        InCombat = true;

        // a tank pet takes its share of the blow (all of it while it guards)
        if (battlePets != null && damage > 0 && attacker != null && attacker.IsEnemy) damage = battlePets.Intercept(damage);

        // Shield of the Many (Bulwark's Guardian): a guardian near takes its share of the blow in this player's place
        if (damage > 1 && attacker != null && attacker.IsEnemy) damage = CombatPaths.Guard(this, attacker, damage);

        // level sync on a tower floor or in a gate: a blow takes the same share of the pool as it would of the synced one
        if (damage > 0) damage = Mathf.RoundToInt(damage * SyncHealthScale);

        if (attacker != null)
        {
            if (AttackerNames.Add(attacker.Name))
            {
                Attackers.Add(attacker);
            }
        }

        // combat v2: a shield takes the blow first; Last Stand leaves 1 health once a fight
        var angelHeal = 0;
        if (CombatRules.Enabled)
        {
            if (Time.time - lastHitTime > 10f) lastStandUsed = false;
            lastHitTime = Time.time;
            if (CombatShield > 0 && Time.time <= CombatShieldUntil)
            {
                var absorbed = Mathf.Min(CombatShield, damage);
                CombatShield -= absorbed;
                damage -= absorbed;
            }
            if (damage >= Stats.Health.CurrentValue && !lastStandUsed && SkillBuild.HasLastStand)
            {
                lastStandUsed = true;
                damage = Mathf.Max(0, (int)Stats.Health.CurrentValue - 1);
            }
            // Guardian Angel (Restoration's Lifebinder): a healer near leaves this player at 1 health and heals them
            else if (damage >= Stats.Health.CurrentValue && attacker != null && attacker.IsEnemy)
            {
                angelHeal = CombatPaths.Angel(this);
                if (angelHeal > 0) damage = Mathf.Max(0, (int)Stats.Health.CurrentValue - 1);
            }
        }

        if (!damageCounterManager)
        {
            damageCounterManager = FindAnyObjectByType<DamageCounterManager>(FindObjectsInactive.Include);
        }

        if (damageCounterManager)
        {
            damageCounterManager.Add(transform, damage);
        }

        Stats.Health.Add(-damage);
        if (angelHeal > 0) Heal(angelHeal);
        if (dungeonHandler != null && dungeonHandler.InDungeon) CombatMeter.Dungeon.AddTaken(this, damage);
        else TowerManager.MeterOf(this)?.AddTaken(this, damage);
        //if (damage > 0)
        //{
        //    Statistics.TotalDamageTaken += damage;
        //}

        if (healthBar) healthBar.UpdateHealth();

        if (Stats.IsDead)
        {
            Die();
            return true;
        }

        return false;
    }

    public void Die()
    {
        if (!arena) arena = FindAnyObjectByType<ArenaController>();
        if (dungeonHandler.InDungeon) dungeonHandler.Died();
        if (towerHandler.InTower) towerHandler.Died();
        if (arena) arena.Died(this);
        if (duelHandler.InDuel) duelHandler.Died();
        if (streamRaidHandler) streamRaidHandler.Died();

        InCombat = false;
        Animations.Death();
        Movement.Lock();
        StartCoroutine(Respawn());
    }

    public void OnKicked()
    {
        if (arena) arena.Died(this);
        if (duelHandler.InDuel) duelHandler.Died();
        if (streamRaidHandler) streamRaidHandler.Died();
    }

    public IReadOnlyList<IAttackable> GetAttackers()
    {
        return Attackers;
    }

    public Skills GetStats()
    {
        return Stats;
    }
    public EquipmentStats GetEquipmentStats()
    {
        return EquipmentStats;
    }
    public int GetCombatStyle() => 1;

    public double GetExperience() => 0;

    /// <summary>
    /// Equips a stack the server gave once the inventory feed brings it (see <see cref="Inventory.FedByServer"/>), if
    /// it beats what is worn.
    /// </summary>
    public async void EquipIfBetterWhenArrived(Guid inventoryItemId, bool equipAll = false)
    {
        try
        {
            var stack = await Inventory.WaitForStackAsync(inventoryItemId);
            if (!this || stack == null) return;
            EquipIfBetter(stack);
            if (equipAll) Inventory.EquipAll();
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("EquipIfBetterWhenArrived: " + exc);
        }
    }

    public bool EquipIfBetter(GameInventoryItem item)
    {
        if (item == null || !item.CanBeEquipped())
            return false;

        // outfits per skill: a better piece also goes into the outfits that are not on, where their slot is "best"
        Outfits.Arrived(item);

        // dual wielding: the weapon in the off-hand is the player's pick, a shield does not replace it, and a weapon
        // of both hands that would take it off is not put on by itself
        var offHand = Inventory.GetOffHandWeapon();
        if (offHand != null && (item.Type == ItemType.Shield || InventoryItemFlags.IsTwoHanded(item.Type)))
        {
            return false;
        }

        // a shield that arrives does not go on with a weapon of both hands
        if (item.Type == ItemType.Shield && Inventory.HoldsTwoHanded())
        {
            return false;
        }

        var currentEquipment = Inventory.GetEquipmentOfType(item.Category, item.Type);
        if (currentEquipment == null)
        {
            Inventory.Equip(item);
            Outfits.PutOn(item);
            return true;
        }

        // with "upgrade to better gear automatically" off nothing is replaced by itself, and a slot that is pinned in
        // the outfit that is on never is
        if (!Outfits.MayReplace(item.Type))
        {
            return false;
        }

        // an outfit the player asked for ("!equip tank", "!equip rogue", "!equip plate") stays on: a worn piece of
        // it is only replaced by another piece of it, whatever other armor would be worth
        var outfit = Inventory.AskedOutfit;
        if (outfit != null && item.Category == ItemCategory.Armor && Inventory.IsArmorSlot(Inventory.GetEquipmentSlot(item.Type)) &&
            outfit.Covers(currentEquipment.Item.Material) && !outfit.Covers(item.Item.Material))
        {
            return false;
        }

        // class gear is ranked by what is trained (GearScore, the server's rule too), or by the outfit that was asked
        // for ("!equip tank": Inventory.AskedOutfit) until "!equip all"; everything else as before
        // several lines can fit one skill: between two of them of the same tier what is worn stays
        // and one line for the outfit: a piece of another fitting line does not break up the set that is worn
        var fits = GearScore.KeepWorn(Inventory.OutfitFits(item), currentEquipment.Item.Material);
        if (item.BeatsWorn(currentEquipment, fits))
        {
            // cosmetic ones should not be replaced.
            // maybe we should find a good way to mark an item as cosmetic?
            if (currentEquipment.Category == ItemCategory.Skin || currentEquipment.Category == ItemCategory.Cosmetic || currentEquipment.GetTotalStats() == 0)
            //(currentEquipment.Type == ItemType.Helmet || currentEquipment.Type == ItemType.Hat || currentEquipment.Type == ItemType.Mask))
            {
                return false;
            }

            if (!Inventory.Equip(item)) return false;
            // the server is told what the game put on, so both know the same outfit
            Outfits.PutOn(item);
            return true;
        }

        return false;
    }

    // items the game found and is still telling the server of: the server does not know their stack yet
    private readonly HashSet<GameInventoryItem> itemsBeingAdded = new HashSet<GameInventoryItem>();

    /// <summary>An item the game found whose add has not reached the server yet.</summary>
    public bool IsBeingAdded(GameInventoryItem item) => item != null && itemsBeingAdded.Contains(item);

    private void EnqueueItemAdd(GameInventoryItem itemInstance)
    {
        itemsBeingAdded.Add(itemInstance);
        queuedItemAdd.Enqueue(itemInstance);
        this.hasQueuedItemAdd = true;
        AddQueuedItemAsync();
    }
    private async void AddQueuedItemAsync()
    {
        if (IsBot)
        {
            return;
        }

        if (!GameManager.RavenNest.ServerReady)
        {
            return;
        }

        if (queuedItemAdd.TryDequeue(out var item))
        {
            try
            {
                var result = await GameManager.RavenNest.Players.AddItemAsync(Id, item);

                if (result == null || result.Result == AddItemResult.Failed)
                {
                    // this needs to give a better response.
                    // empty guid? are we Okay not to retry?
                    // if player is not in the client. Ignore this
                    if (GameManager.Players.Contains(Id))
                    {
                        queuedItemAdd.Enqueue(item);
                        //Shinobytes.Debug.LogError("Item add for user: " + UserId + ", item: " + item + ", result: " + result);
                    }
                }
                else if (result.Result == AddItemResult.Added || result.Result == AddItemResult.AddedAndEquipped)
                {
                    item.InstanceId = result.InstanceId;
                    // a found piece that went on at once: the server can be told now that it has the stack
                    itemsBeingAdded.Remove(item);
                    outfits?.PutOn(item);
                }
                else
                {
                    itemsBeingAdded.Remove(item);
                    Shinobytes.Debug.LogError("Failed to add item (" + item.Item.Name + " x " + item.Amount + ") to user with ID '" + UserId + "' (" + Name + "), server returned: " + result.Result + " (" + result.Message + ")");
                }
            }
            catch (Exception exc)
            {
                queuedItemAdd.Enqueue(item);
                Shinobytes.Debug.LogError("PlayerController.AddQueuedItemAsync: " + exc);
            }
        }

        hasQueuedItemAdd = queuedItemAdd.Count > 0;
    }

    public void UpdateEquipmentEffect()
    {
        if (Overlay.IsOverlay && (!Inventory || Inventory.Equipped == null))
        {
            return;
        }

        UpdateEquipmentEffect(Inventory.Equipped);
    }

    /// <summary>
    ///     Combat v2's magical enchantments (CRIT_CHANCE:3%, THORNS:8%, ...; the server's GameData.MagicalAttributes)
    ///     count like the same stats on gear. AIM, POWER and ARMOR stay the enchantment bonus they always were.
    /// </summary>
    private static void AddMagicalEnchantments(GameInventoryItem item, RavenNest.Combat.GearStats extras)
    {
        if (item.Enchantments == null) return;
        foreach (var e in item.Enchantments)
        {
            if (e?.Name == null || !RavenNest.Combat.GearStats.TryParseKey(e.Name, out var stat)) continue;
            if (stat <= RavenNest.Combat.GearStat.Armor && stat != RavenNest.Combat.GearStat.HealingPower) continue; // ARMOR is the old enchantment bonus
            if (stat == RavenNest.Combat.GearStat.Substitution) continue; // a chance from the best source, never a sum (EquipmentStats.Substitution)
            if (!RavenNest.Combat.GearStats.IsShare(stat) && e.ValueType == AttributeValueType.Percent) continue; // a percentage of power is the old kind
            var value = e.Value;
            if (e.ValueType == AttributeValueType.Percent && value >= 1) value /= 100d;
            extras[stat] += value;
        }
    }

    public void UpdateEquipmentEffect(IReadOnlyList<GameInventoryItem> equipped)
    {
        EquipmentStats.BaseArmorPower = 0;
        EquipmentStats.BaseWeaponAim = 0;
        EquipmentStats.BaseWeaponPower = 0;
        EquipmentStats.BaseMagicPower = 0;
        EquipmentStats.BaseMagicAim = 0;
        EquipmentStats.BaseRangedPower = 0;
        EquipmentStats.BaseRangedAim = 0;

        EquipmentStats.ArmorPowerBonus = 0;
        EquipmentStats.WeaponAimBonus = 0;
        EquipmentStats.WeaponPowerBonus = 0;
        EquipmentStats.MagicPowerBonus = 0;
        EquipmentStats.MagicAimBonus = 0;
        EquipmentStats.RangedPowerBonus = 0;
        EquipmentStats.RangedAimBonus = 0;

        var extras = new RavenNest.Combat.GearStats();
        RavenNest.Combat.GearStats[] weaponExtras = null;
        var armorHealth = 0;
        // worn Legendaries and their awakening ranks (docs/legendary-design.md): the rank comes from the server's tag
        var legendaries = new List<EquipmentStats.WornLegendary>();
        // Substitution: the best of the worn gear's attribute and Shadowstones (docs/substitution-escape-idea.md)
        var substitution = default(RavenNest.Combat.SubstitutionPower);

        foreach (var s in Stats.SkillList)
        {
            s.Bonus = 0;
            if (s == this.Stats.Health)
            {
                continue;
            }

            s.CurrentValue = Mathf.FloorToInt(s.Level + (float)s.Bonus);
            s.MaxLevel = Mathf.FloorToInt(s.Level + s.Bonus);
        }

        // only what is in the hands counts (v0.9.8.2a): a bow for Ranged, a staff for Magic and Healing, the melee weapons,
        // the off-hand weapon and the shield (not beside a two-handed melee weapon) for Melee. Every worn weapon's gems and
        // stats counted for every style before: Diamonds in a bow and a staff gave a melee fighter crits (Luan, Discord)
        var style = TrainingRanged ? RavenNest.Combat.AttackStyle.Ranged
            : TrainingMagic ? RavenNest.Combat.AttackStyle.Magic
            : TrainingHealing ? RavenNest.Combat.AttackStyle.Healing
            : RavenNest.Combat.AttackStyle.Melee;
        var holdsTwoHanded = Inventory.HoldsTwoHanded();

        // dual wielding (docs/dual-wield-design.md): a weapon in the off-hand counts at a share (more with Off-hand
        // Mastery), and swings are faster. The share is read from the passives only when there is one. Only in melee:
        // the off-hand weapon is not in the hands for a bow or a staff
        var dualWielding = false;
        var offHandShare = 1d;
        foreach (var e in equipped)
        {
            if (style != RavenNest.Combat.AttackStyle.Melee || !Inventory.IsOffHand(e)) continue;
            dualWielding = true;
            var mastery = CombatRules.Enabled && SkillBuild != null ? SkillBuild.Passives(false)[RavenNest.Combat.GearStat.OffHandShare] : 0;
            offHandShare = RavenNest.Combat.DualWield.Share(mastery);
            break;
        }

        // daggers (docs/daggers-design.md): an off-hand dagger's speed and threat count in full only beside a dagger in
        // the main hand (the pair rule, RavenNest.Combat.Daggers); level sync caps the weapons lower while daggers count
        var mainHandDagger = false;
        var offHandDagger = false;
        if (style == RavenNest.Combat.AttackStyle.Melee)
        {
            foreach (var e in equipped)
            {
                if (e?.Item == null || !RavenNest.Combat.Daggers.IsDagger(e.Item.Id)) continue;
                if (Inventory.IsOffHand(e)) offHandDagger = dualWielding;
                else mainHandDagger = true;
            }
        }
        var daggerPair = RavenNest.Combat.Daggers.Pair(mainHandDagger, offHandDagger);

        foreach (var e in equipped)
        {
            if (!RavenNest.Combat.Wielding.Counts((int)e.Item.Type, Inventory.IsOffHand(e), style, holdsTwoHanded))
                continue;

            // the off-hand weapon's share of its aim, power and weapon stats (1 for everything else)
            var held = Inventory.IsOffHand(e) ? offHandShare : 1d;
            int Held(int v) => held == 1d ? v : (int)System.Math.Round(v * held);

            var stats = e.GetItemStats();
            // a worn Legendary and its rank (its numbers at that rank come from GetItemStats)
            var legend = RavenNest.Combat.Legendary.Get(e.Item.Id);
            var legendRank = 1;
            if (legend != null)
            {
                var kills = RavenNest.Combat.Legendary.KillsOf(e.InventoryItem?.Tag);
                legendRank = RavenNest.Combat.Legendary.RankOf(kills);
                legendaries.Add(new EquipmentStats.WornLegendary { Info = legend, Rank = legendRank, Kills = kills });
            }
            int AtRank(int v) => legend != null ? RavenNest.Combat.Legendary.AtRank(v, legendRank, ItemExtension.LegendaryLevel(this, legend)) : v;

            // armour pieces' own armour gives health (combat v2: eight a Vitality level, the rest from armour)
            if (RavenNest.Combat.CombatMath.IsArmorPiece((int)e.Item.Type)) armorHealth += RavenNest.Combat.CombatMath.ArmorHealth(AtRank(e.Item.ArmorPower));

            // combat v2's stats beyond aim, power and armour; a weapon's element goes on its own style
            var gear = e.Item.GetGearStats();
            var gearStyle = e.Item.Category == ItemCategory.Weapon ? gear.WeaponStyle() : null;
            AddMagicalEnchantments(e, extras);
            substitution = RavenNest.Combat.Substitution.Best(substitution, e.GetSubstitution());
            // gems in its sockets (combat v2, gems): a weapon's go with its style, like its own element
            var gems = e.GetGemStats();
            // an off-hand weapon's gems count in full, as a shield's do; only the weapon's own stats are at its share
            // (the owner, 2026-12-02, after ZaCarry's Onyx gave 0.4% life steal instead of 4%)
            if (gems != null && held == 1d) gear.Add(gems);
            // a Legendary's power, where it is a gear stat (Iron Aegis's thorns)
            if (legend != null) gear.Add(RavenNest.Combat.Legendary.Stats(legend.Power, legendRank));
            if (gearStyle.HasValue)
            {
                weaponExtras ??= new RavenNest.Combat.GearStats[4];
                (weaponExtras[(int)gearStyle.Value] ??= new RavenNest.Combat.GearStats()).Add(gear, held);
                if (gems != null && held != 1d) weaponExtras[(int)gearStyle.Value].Add(gems);
                // the pair rule: beside a main-hand dagger an off-hand dagger keeps all of its speed and its lower threat
                if (held != 1d && daggerPair && RavenNest.Combat.Daggers.IsDagger(e.Item.Id))
                    RavenNest.Combat.Daggers.AddPairInFull(weaponExtras[(int)gearStyle.Value], gear, held, true);
            }
            else
            {
                extras.Add(gear);
            }

            // the item's own numbers here and the enchantment's in the bonus: an ItemStat read as an int is both, which
            // counted every POWER, AIM and ARMOR enchantment twice (combat v2 baseline bug)
            // (a Legendary's are at its rank already: GetItemStats)
            EquipmentStats.BaseArmorPower += stats.ArmorPower.Value;
            EquipmentStats.BaseWeaponAim += Held(stats.WeaponAim.Value);
            EquipmentStats.BaseWeaponPower += Held(stats.WeaponPower.Value);

            EquipmentStats.BaseMagicPower += stats.MagicPower.Value;
            EquipmentStats.BaseMagicAim += stats.MagicAim.Value;

            EquipmentStats.BaseRangedPower += stats.RangedPower.Value;
            EquipmentStats.BaseRangedAim += stats.RangedAim.Value;

            EquipmentStats.ArmorPowerBonus += stats.ArmorPower.Bonus;
            EquipmentStats.WeaponAimBonus += Held(stats.WeaponAim.Bonus);
            EquipmentStats.WeaponPowerBonus += Held(stats.WeaponPower.Bonus);

            EquipmentStats.MagicPowerBonus += stats.MagicPower.Bonus;
            EquipmentStats.MagicAimBonus += stats.MagicAim.Bonus;

            EquipmentStats.RangedPowerBonus += stats.RangedPower.Bonus;
            EquipmentStats.RangedAimBonus += stats.RangedAim.Bonus;

            var skillBonus = e.GetSkillBonuses();
            foreach (var sb in skillBonus)
            {
                sb.Skill.Bonus += (float)sb.Bonus;
                if (sb.Skill == this.Stats.Health)
                {
                    continue;
                }
                sb.Skill.CurrentValue = Mathf.FloorToInt(sb.Skill.Level + (float)sb.Skill.Bonus);
                sb.Skill.MaxLevel = Mathf.FloorToInt(sb.Skill.Level + sb.Skill.Bonus);
            }
        }

        // what the gear alone gives the battle pet and taming (the Beastmaster line): the pet adds it to its owner's
        // tree, which it reads from the build, so it is kept apart from the passives added next
        var petGear = new RavenNest.Combat.GearStats();
        foreach (var stat in EquipmentStats.PetGearStats)
        {
            petGear[stat] = extras[stat];
            if (weaponExtras != null) foreach (var w in weaponExtras) if (w != null) petGear[stat] += w[stat];
        }
        var petGearChanged = false;
        foreach (var stat in EquipmentStats.PetGearStats) if (petGear[stat] != EquipmentStats.Pet(stat)) petGearChanged = true;
        EquipmentStats.PetGear = petGear;

        // the skill trees' passives count like gear stats (combat v2)
        if (CombatRules.Enabled && SkillBuild != null)
        {
            // with a battle pet out and on its feet, Kinship counts and Elemental Bond puts its element on the owner's hits
            var petOut = battlePets != null && battlePets.Standing;
            // (with the levels: an ending whose tree's skill is at 999 is mastered, a quarter stronger)
            extras.Add(SkillBuild.Passives(petOut, SkillsCommand.LevelsOf(this)));
            if (petOut) extras.Add(SkillBuild.PetElementBonus(battlePets.Controller.Species.Element));
            if (dualWielding) extras[RavenNest.Combat.GearStat.AttackSpeed] += RavenNest.Combat.DualWield.SpeedBonus;
        }

        EquipmentStats.Extras = extras;
        EquipmentStats.OffHandShare = dualWielding ? offHandShare : 0;
        EquipmentStats.Daggers = RavenNest.Combat.Daggers.Count(mainHandDagger, offHandDagger);
        EquipmentStats.WeaponExtras = weaponExtras;
        EquipmentStats.Legendaries = legendaries;
        // bonds (docs/bonds-design.md): pairs of pieces that wake a power when both are worn, as strong as the less
        // awakened of the two
        var wornIds = new HashSet<Guid>();
        foreach (var e in equipped) if (e?.Item != null) wornIds.Add(e.Item.Id);
        var bonds = new List<EquipmentStats.WornBond>();
        foreach (var bond in RavenNest.Combat.Bonds.AwakeAmong(wornIds))
        {
            int RankOfPiece(Guid id)
            {
                foreach (var l in legendaries) if (l.Info.ItemId == id) return l.Rank;
                return 0;
            }
            bonds.Add(new EquipmentStats.WornBond { Info = bond, Rank = RavenNest.Combat.Bonds.Rank(RankOfPiece(bond.First), RankOfPiece(bond.Second)) });
        }
        var bondsBefore = EquipmentStats.Bonds;
        EquipmentStats.Bonds = bonds;
        CombatBonds.Changed(this, bondsBefore, bonds);
        EquipmentStats.Substitution = substitution;
        if (petGearChanged && battlePets != null) battlePets.GearChanged(); // the pet's numbers follow at once
        if (!CombatRules.Enabled) armorHealth = 0;
        var gearHealth = extras[RavenNest.Combat.GearStat.MaxHealth] + armorHealth;
        if (weaponExtras != null) foreach (var w in weaponExtras) if (w != null) gearHealth += w[RavenNest.Combat.GearStat.MaxHealth];
        // a share more health (Hardy, Titan, gems in armour): of the whole pool, Vitality's and gear's
        var healthBonus = EquipmentStats.Gear(RavenNest.Combat.GearStat.MaxHealthBonus);
        var flatHealth = gearHealth;
        if (healthBonus != 0) gearHealth += (CombatRules.PlayerMaxHealth(Mathf.FloorToInt(Stats.Health.Level + Stats.Health.Bonus)) + flatHealth) * healthBonus;
        EquipmentStats.ArmorHealth = armorHealth;
        EquipmentStats.FlatGearHealth = (int)(flatHealth - armorHealth);
        EquipmentStats.BonusHealth = (int)(gearHealth - flatHealth);
        Stats.Health.ArmorHealth = armorHealth;
        if (Stats.Health.GearHealth != (int)gearHealth)
        {
            Stats.Health.GearHealth = (int)gearHealth;
            if (Stats.Health.CurrentValue > Stats.Health.MaxValue) Stats.Health.CurrentValue = Stats.Health.MaxValue;
        }

        if (GameManager && !Overlay.IsOverlay)
        {
            var op = this.GameManager.Camera.Observer.ObservedPlayer;
            if (op && op.Id == Id)
            {
                this.GameManager.Camera.Observer.ForceUpdate();
            }
        }
    }

    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(respawnTime);

        ClearAttackers();

        // in a wave run on Ravebridge, back up beside the hero: from the island's spawn, hundreds of metres off, the
        // waves never came near enough to pick the viewer up again and it stood there for the rest of the run (the
        // user, 2026-11-04). Warped (SetPosition), so the agent is on the navmesh where it stands.
        var run = InRavebridge ? WaveRun.Current : null;
        var hero = run && !run.Finished && RavebridgeManager.Instance ? RavebridgeManager.Instance.Hero : null;
        // in the tower: back up by the floor's (or town's) arrival, still in the tower
        if (towerHandler != null && towerHandler.RespawnSpot(out var towerSpot))
            SetPosition(towerSpot);
        // in a red gate: back up inside it (nobody leaves until its guardian falls)
        else if (dungeonHandler != null && dungeonHandler.RespawnSpot(out var gateSpot))
            SetPosition(gateSpot);
        else if (hero && hero != this && !hero.Stats.IsDead
            && UnityEngine.AI.NavMesh.SamplePosition(hero.Position - hero.transform.forward * 4f, out var beside, 6f, UnityEngine.AI.NavMesh.AllAreas))
            SetPosition(beside.position);
        else if (Island && Island.SpawnPositionTransform)
            transform.position = Island.SpawnPosition;
        else
            transform.position = chunkManager.GetStarterChunk().GetPlayerSpawnPoint();

        Movement.ResetTimers();

        transform.rotation = Quaternion.identity;
        playerAnimations.Revive();

        // A player who got back up and walked off at once slid a second or two before the run began (the owner,
        // 2026-12-01, watching the tower). Measured there: after the getting up the animator plays "Exit Combat" (the
        // weapon put away) for nearly two seconds, and the player is free to walk half a second into it; then the
        // plain Idle and the draw follow before the run. So where they get up into a fight (a tower part, a gate)
        // the putting away is cut half a second before they are free and the weapon is drawn at once: they stand
        // ready when the walk begins, and the run plays with the first step. Elsewhere they stand up into the plain
        // Idle, as arriving in a tower town does (PlayerAnimationController.SnapToIdle).
        var fightsHere = (towerHandler != null && towerHandler.InTower && towerHandler.Floor && !towerHandler.SatOut)
            || (dungeonHandler != null && dungeonHandler.InDungeon);
        if (fightsHere)
        {
            yield return new WaitForSeconds(1.5f);
            playerAnimations.SnapToIdle();
            if (Combat != null) Combat.ReadyStance();
            yield return new WaitForSeconds(0.5f);
        }
        else yield return new WaitForSeconds(2f);

        Stats.Health.Reset();

        Movement.Unlock();
        if (!fightsHere) playerAnimations.SnapToIdle();

        // up again in a red gate: in its fight again
        if (dungeonHandler != null && dungeonHandler.InDungeon) dungeonHandler.GotUp();

        if (Chunk != null && Chunk.Island != Island)
            GotoClosest(Chunk.ChunkType);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool StartsWith(string str, string arg) => str.IndexOf(arg) == 0;

    [Button("Adjust Placement")]
    public void AdjustPlacement()
    {
        PlacementUtility.PlaceOnGround(this.gameObject);
    }

    internal bool Unstuck(bool forceUnstuck = false, float unstuckTimeout = 30f)
    {
        var now = Time.realtimeSinceStartup;
        if (!forceUnstuck && now - lastUnstuckUsed < unstuckTimeout)
        {
            return false;
        }

        try
        {
            // if we are in a raid, teleport to the spawnposition of the island the player is on.
            // this could potentially be improved by teleporting to the spawnposition of the raid instead
            if (raidHandler.InRaid)
            {
                this.SetPosition(this.Island.SpawnPosition);
                return true;
            }

            // if we are in a dungeon (or the tower), back to where it puts players
            var away = AwayHandler;
            if (away != null)
            {
                this.SetPosition(away.SpawnPosition);
                return true;
            }

            // if we are in a duel, interrupt the duel
            if (duelHandler.InDuel)
            {
                this.duelHandler.Interrupt();
                this.SetPosition(this.Island.SpawnPosition);
                return true;
            }

            if (InRavebridge && RavebridgeManager.Instance && RavebridgeManager.Instance.Island)
            {
                var ravebridge = RavebridgeManager.Instance.Island;
                SetPosition(ravebridge.SpawnPosition);
                Island = ravebridge;
                return true;
            }

            if (streamRaidHandler.InWar)
            {
                var warIsland = GameManager.Islands.All.FirstOrDefault(x => x.AllowRaidWar);
                SetPosition(warIsland.SpawnPosition);
                Island = warIsland;
                return true;
            }
            else
            // if the player is stuck on the war island, teleport to home
            if (Island && Island.AllowRaidWar && !streamRaidHandler.InWar)
            {
                var homeIsland = GameManager.Islands.All.FirstOrDefault(x => x.Identifier.Equals("home", StringComparison.OrdinalIgnoreCase));
                if (homeIsland)
                {
                    SetPosition(homeIsland.SpawnPosition);
                    Island = homeIsland;
                    return true;
                }
            }

            if (!Island || ferryHandler.OnFerry)
            {
                this.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                this.ferryHandler.AddPlayerToFerry();
                return true;
            }

            if (onsenHandler.InOnsen)
            {
                // leave and join onsen
                this.onsenHandler.Exit();
                GameManager.Onsen.Join(this);
                return true;
            }

            //if (string.IsNullOrEmpty(CurrentTaskName) && Stats.CombatLevel > 3)
            //{
            //    SetTask(TaskType.Fighting, "all");
            //}

            // if we are not in an onsen, dungeon and not on the ferry but we are playing a moving animation
            // then we are teleported to the spawnposition of the current island we are on.
            // if no island can be detected, then telepor to home island.
            // (this could be improved to take closest island into consideration)
            if (!onsenHandler.InOnsen)
            {
                var i = Island;
                if (!i) i = this.GameManager.Islands.FindPlayerIsland(this);
                if (!i) i = GameManager.Islands.All.OrderBy(x => Vector3.Distance(x.SpawnPositionTransform.position, this.transform.position)).FirstOrDefault();
                if (!i) i = GameManager.Islands.All.FirstOrDefault(x => x.Identifier == "home");
                this.SetPosition(i.SpawnPosition);

                if (!string.IsNullOrEmpty(CurrentTaskName))
                {
                    SetTask(currentTask, taskArgument, true);
                }

                return true;
            }

            Movement.AdjustPlayerPositionToNavmesh();
            return true;
        }
        finally
        {
            lastUnstuckUsed = Time.realtimeSinceStartup;
        }
    }

    public void Destroy()
    {
        if (!isDestroyed)
        {
            GameObject.Destroy(gameObject);
            isDestroyed = true;
        }
    }

    public int ApplyInstantHealEffect(CharacterStatusEffect effect)
    {
        var healAmount = Mathf.FloorToInt(effect.Amount * this.Stats.Health.MaxValue);
        this.Heal(healAmount);
        return healAmount;
    }

    public int ApplyInstantDamageEffect(CharacterStatusEffect effect)
    {
        var damage = Mathf.FloorToInt(effect.Amount * this.Stats.Health.MaxValue);
        this.TakeDamage(null, damage);
        return damage;
    }

    public void ApplyStatusEffects(IReadOnlyList<CharacterStatusEffect> effects)
    {
        if (effects == null || effects.Count == 0)
        {
            return;
        }

        foreach (var fx in effects)
        {
            ApplyStatusEffect(fx);
        }

        UpdateEquipmentEffect();
    }

    public void ApplyStatusEffect(CharacterStatusEffect effect)
    {
        this.statusEffects[effect.Type] = new StatusEffect { Effect = effect };
        statusEffectCount = statusEffects.Count;
        statusEffectsDirty = true;
    }

    internal IReadOnlyList<StatusEffect> GetStatusEffects()
    {
        return statusEffects.Values.AsList();
    }

    public StatsModifiers GetModifiers() => playerStatsModifiers;

    public void RecordLoot(Item item, int amount, int dungeonIndex, int raidIndex)
    {
        var utcNow = DateTime.UtcNow;
        var gameTime = GameTime.time;
        var record = new PlayerLootRecord
        {
            Time = utcNow,
            ItemName = item.Name,
            Amount = amount,
            DungeonIndex = dungeonIndex,
            RaidIndex = raidIndex,
        };

        Loot.Add(record);
    }


    public CharacterFlags GetFlags()
    {
        var flags = CharacterFlags.None;

        try
        {
            if (ferryHandler.OnFerry)
            {
                flags |= CharacterFlags.OnFerry;

                if (ferryHandler.IsCaptain)
                {
                    flags |= CharacterFlags.IsCaptain;
                }

                return flags;
            }

            if (raidHandler.InRaid)
            {
                flags |= CharacterFlags.InRaid;
            }
            if (dungeonHandler.InDungeon)
            {
                flags |= CharacterFlags.InDungeon;
            }
            if (dungeonHandler.Joined)
            {
                flags |= CharacterFlags.InDungeonQueue;
            }
            if (duelHandler.InDuel)
            {
                flags |= CharacterFlags.InDuel;
            }
            if (streamRaidHandler.InWar)
            {
                flags |= CharacterFlags.InStreamRaidWar;
            }

            if (arenaHandler.InArena)
            {
                flags |= CharacterFlags.InArena;
            }

            if (onsenHandler.Resting && !InCombat)
            {
                flags |= CharacterFlags.InOnsen;
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Unable to determine player state, player name: " + Name + ", error: " + exc);
        }

        return flags;
    }

}
