using Assets.Scripts;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;


public class EnemyController : MonoBehaviour, IAttackable, IPollable, IHasEnemyDefinition
{
    /// <summary>
    ///     The kind of enemy this is (combat v2): its levels, style, element, resistances and skills. Its levels replace
    ///     the scene's when it wakes, unless the definition is scaled by its encounter (dungeons, raids).
    /// </summary>
    public EnemyDefinitionAsset Definition;

    public RavenNest.Combat.EnemyDefinition CombatDefinition => RuntimeDefinition ?? (Definition ? Definition.Definition : null);

    /// <summary>A definition made while playing (a tower floor's monsters and bosses), used instead of the asset's.</summary>
    [NonSerialized] public RavenNest.Combat.EnemyDefinition RuntimeDefinition;

    /// <summary>A player's blow landed on this enemy (true: it fell to it). The tower follows its guardians' last blows.</summary>
    [NonSerialized] public Action<EnemyController, PlayerController, bool> Struck;

    /// <summary>
    ///     The damage numbers over this enemy add up into one, as over a dungeon or raid boss (a tower guardian: with
    ///     nine players on it a number each was a cloud nobody could read).
    /// </summary>
    [NonSerialized] public bool MergeDamage;

    /// <summary>They add up into one once <see cref="CrowdAttackers"/> players are on it (a tower part's monsters under a crowd).</summary>
    [NonSerialized] public bool MergeWhenCrowded;

    public const int CrowdAttackers = 5;

    /// <summary>The enemy is about to come back: the tower gives its monsters the numbers the group asks for now.</summary>
    [NonSerialized] public Action<EnemyController> Respawning;

    /// <summary>
    ///     Gives the enemy a definition made while playing (docs/tower-design.md): its levels, gear numbers, element and
    ///     attack speed from it, a name to show, and how long it stays down; full health.
    /// </summary>
    public void ApplyRuntimeDefinition(RavenNest.Combat.EnemyDefinition d, string displayName, float respawnSeconds)
    {
        RuntimeDefinition = d;
        if (d.AttackInterval > 0) attackInterval = (float)d.AttackInterval;
        Stats = EnemyDefinitionAsset.SkillsOf(d);
        EquipmentStats = EnemyDefinitionAsset.EquipmentOf(d);
        if (!string.IsNullOrEmpty(displayName)) _name = displayName;
        if (respawnSeconds > 0) respawnTime = respawnSeconds;
        // levels stop at the level cap; a boss's bigger pool goes on top, the way raid and dungeon bosses get theirs
        Stats.Health.GearHealth = d.Health > Stats.Health.Level ? CombatRules.MaxHealth(d.Health) - CombatRules.MaxHealth(Stats.Health.Level) : 0;
        Stats.Health.Reset();
    }

    /// <summary>
    ///     Raid and dungeon bosses (combat v2): an element for this fight from their asset's definition, or plain physical
    ///     blows (<see cref="RavenNest.Combat.EnemyDefinition.BossElement"/>). Their levels and gear stay their own.
    /// </summary>
    /// <summary>The element a raid or dungeon boss strikes with this time (Physical: plain blows), for the announcement.</summary>
    public RavenNest.Combat.Element BossElement { get; private set; }

    public RavenNest.Combat.Element RollBossElement()
    {
        var basis = Definition ? Definition.Definition : null;
        var element = RavenNest.Combat.EnemyDefinition.BossElement(UnityEngine.Random.value);
        RuntimeDefinition = basis == null || element == RavenNest.Combat.Element.Physical
            ? null
            : basis.WithElement(element, RavenNest.Combat.EnemyDefinition.BossElementShare);
        BossElement = RuntimeDefinition != null ? element : RavenNest.Combat.Element.Physical;
        return BossElement;
    }

    /// <summary>
    ///     A tower boss enrages (docs/tower-design.md, section 3): it swings faster and harder from now on. Its health and
    ///     everything else stay as they are.
    /// </summary>
    public void Enrage(double intervalScale, double powerScale)
    {
        var d = RuntimeDefinition;
        if (d == null) return;
        var enraged = d.Copy();
        enraged.AttackInterval = System.Math.Max(0.4, d.AttackInterval * intervalScale);
        enraged.Power = (int)System.Math.Round(d.Power * powerScale);
        RuntimeDefinition = enraged;
        attackInterval = (float)enraged.AttackInterval;
        EquipmentStats = EnemyDefinitionAsset.EquipmentOf(enraged);
    }

    internal readonly HashSet<string> AttackerNames = new HashSet<string>();
    internal readonly List<IAttackable> Attackers = new List<IAttackable>();
    private readonly Dictionary<string, float> attackerAggro = new Dictionary<string, float>();

    /// <summary>
    ///     Combat v2's threat (docs/combat-v2-design.md, section 4): damage adds threat (a one handed sword 2.5 times),
    ///     healing someone it fights adds half the heal shared over the enemies fighting them, and it switches only to
    ///     someone with 10% more threat (30% for ranged and magic enemies), so targets do not flicker. Battle pets have
    ///     threat of their own (their blows times their species' threat multiplier, their heals, Guard and Moo taunt),
    ///     so an enemy goes for a pet with more threat than its owner (docs/battle-pets-design.md, "Enemies and pets").
    /// </summary>
    private readonly RavenNest.Combat.ThreatTable<UnityEngine.Object> threat = new RavenNest.Combat.ThreatTable<UnityEngine.Object>();

    /// <summary>The battle pet it is attacking, or null; <see cref="TargetPlayer"/> is then the pet's owner (whose fight it is).</summary>
    public BattlePetController TargetPet { get; private set; }

    /// <summary>
    ///     The lost villager of an escort gate it goes for (GateRun), or null; <see cref="TargetPlayer"/> is then the
    ///     gate's player nearest them (whose fight it is), as with a pet and its owner.
    /// </summary>
    public GateEscort TargetEscort { get; private set; }

    /// <summary>It goes for an escort gate's lost villager, who still stands: being hit does not turn it away.</summary>
    private bool HoldsEscort => TargetEscort && TargetEscort.Alive;

    /// <summary>An escort gate: it goes for the lost villager, with <paramref name="guard"/> as the fight's player.</summary>
    public void SetEscortTarget(GateEscort escort, PlayerController guard)
    {
        if (!escort || !escort.Alive || !guard || Stats == null || Stats.IsDead) return;
        TargetPet = null;
        TargetEscort = escort;
        TargetPlayer = guard;
        Target = escort.transform;
        InCombat = true;
        noDamageDropTargetTimer = 0f;
        if (wanderSpeed >= 0f) EndWander();
    }

    /// <summary>A pet's blow in progress: its threat goes to the pet, the kill and the rest to its owner.</summary>
    private BattlePetController petBlow;

    /// <summary>The enemies awake in the scene (lightning jumps between them).</summary>
    internal static readonly HashSet<EnemyController> Active = new HashSet<EnemyController>();

    private void OnEnable() => Active.Add(this);

    private void OnDisable()
    {
        Active.Remove(this);
        CombatEffects.Clear(this);
    }

    private bool RangedStyle => CombatDefinition != null && CombatDefinition.Style != RavenNest.Combat.AttackStyle.Melee;

    private bool ThreatAlive(PlayerController p) => p && !p.Stats.IsDead && !p.isDestroyed && !p.Removed && (Island == p.Island || !IsDungeonEnemy);

    /// <summary>A player who can be attacked, or a battle pet that is out, drawn and standing with its owner able to fight.</summary>
    private bool ThreatAlive(UnityEngine.Object o)
    {
        if (o is PlayerController p) return ThreatAlive(p);
        if (o is BattlePetController pet) return pet && pet.Targetable && !IsDungeonBoss && ThreatAlive(pet.Owner);
        return false;
    }

    /// <summary>Whoever has the most threat now (with the switch margin): a player or a battle pet.</summary>
    private void ChooseByThreat()
    {
        // one that went for an escort gate's lost villager stays on them: the group has to bring it down to save them
        if (HoldsEscort) return;
        var current = TargetPet ? (UnityEngine.Object)TargetPet : TargetPlayer;
        var next = threat.ChooseTarget(current, RangedStyle, ThreatAlive);
        if (!next || next == current) return;
        if (next is BattlePetController pet) SetPetTarget(pet);
        else if (next is PlayerController p) SetTarget(p);
    }

    private void SetPetTarget(BattlePetController pet)
    {
        TargetEscort = null;
        TargetPet = pet;
        TargetPlayer = pet.Owner;
        Target = pet.transform;
    }

    /// <summary>A battle pet's blow: the owner gets the kill and the rest, the pet the threat (its species' multiplier).</summary>
    public bool TakeDamageFromPet(BattlePetController pet, int damage)
    {
        if (!pet || !pet.Owner) return false;
        petBlow = pet;
        try { return TakeDamage(pet.Owner, damage); }
        finally { petBlow = null; }
    }

    /// <summary>A battle pet healed someone this enemy fights: half the heal, shared, as the pet's threat.</summary>
    public void AddPetHealingThreat(BattlePetController pet, double amount)
    {
        if (!CombatRules.Enabled || !pet || Stats.IsDead || amount <= 0) return;
        threat.Add(pet, amount * pet.ThreatMultiplier);
        noDamageDropTargetTimer = 0f; // in a fight, though nobody hit it just now
        ChooseByThreat();
    }

    /// <summary>A battle pet's taunt (Guard, Moo): it attacks the pet for a while, whatever the threat says.</summary>
    public void TauntByPet(BattlePetController pet, float seconds)
    {
        if (!CombatRules.Enabled || !pet || !pet.Targetable || Stats.IsDead || IsDungeonBoss) return;
        threat.Add(pet, 1);
        threat.Taunt(pet, seconds);
        SetPetTarget(pet);
        noDamageDropTargetTimer = 0f;
        InCombat = true;
    }

    /// <summary>Taunt (Bulwark): it attacks <paramref name="player"/> for a while, whatever the threat says.</summary>
    public void Taunt(PlayerController player, float seconds)
    {
        if (!CombatRules.Enabled || !player || Stats.IsDead) return;
        if (AttackerNames.Add(player.Name)) Attackers.Add(player);
        threat.Add(player, 1);
        threat.Taunt(player, seconds);
        SetTarget(player);
        InCombat = true;
    }

    /// <summary>
    ///     A tower part's monster saw <paramref name="player"/> close by (TowerFloor.Notice): it walks over and attacks,
    ///     as dungeon monsters do. A little threat on the player, so a tank's blows pull it as usual.
    /// </summary>
    public void Notice(PlayerController player)
    {
        if (!player || Stats == null || Stats.IsDead || InCombat) return;
        if (AttackerNames.Add(player.Name)) Attackers.Add(player);
        threat.Add(player, 1);
        SetTarget(player);
        InCombat = true;
        noDamageDropTargetTimer = 0f;
        if (wanderSpeed >= 0f) EndWander();
    }

    /// <summary>Its player is out of its fight (a boss attempt, recovering, gone): back to its spot, as after a fight.</summary>
    public void LoseInterest()
    {
        if (Stats == null || Stats.IsDead || !InCombat) return;
        noDamageDropTargetTimer = -1f;
        ClearTarget();
        SetDestination(spawnPoint);
    }

    /// <summary>Someone healed a player this enemy fights: half the heal, shared, as threat (CombatRules.Enabled only).</summary>
    public void AddHealingThreat(PlayerController healer, double amount)
    {
        if (!CombatRules.Enabled || !healer || Stats.IsDead) return;
        threat.Add(healer, amount * CombatRules.ThreatBonus(healer));
        if (AttackerNames.Add(healer.Name)) Attackers.Add(healer);
        ChooseByThreat();
    }
    private static RuntimeAnimatorController humanoidEnemy;

    [SerializeField] private bool positionLocked = true;
    [SerializeField] private Vector3 spawnPoint;
    [SerializeField] private Quaternion spawnRotation;
    [SerializeField] private float respawnTime = 7F;
    [SerializeField] private HealthBarManager healthBarManager;
    [SerializeField] private float healthBarOffset = 0f;
    [SerializeField] private float attackRange = 2.88f;
    //[SerializeField] private double experience;

    [SerializeField] private float attackTimer;
    [SerializeField] private float attackInterval = 0.22f;

    [SerializeField] public EquipmentStats EquipmentStats;
    [SerializeField] public Skills Stats;
    [SerializeField] public DungeonRoomController DungeonRoom;

    public double ExpFactor = 1d;

    public float AggroRange = 7.5f;
    public bool HandleFightBack = true;
    public bool RotationLocked = false;

    public bool AutomaticRespawn = true;

    /// <summary>Seconds it stays down after it falls (a tower part sets it by how fast its monsters fall).</summary>
    public float RespawnTime { get => respawnTime; set => respawnTime = value; }

    private float noDamageDropTargetTimer;
    private float highestAttackerAggroValue;
    private HealthBar healthBar;
    private EnemyMovementController movement;
    private DamageCounterManager damageCounterManager;

    private bool isVisbile = true;
    private bool spawnPositionSet;

    private DungeonBossController dungeonBossController;
    private RaidBossController raidBossController;
    private DungeonController dungeon;
    private SphereCollider hitRangeCollider;

    private GameManager game;

    public IslandController Island;
    /// <summary>The island was given in code before Start (BreakRun): Start keeps it instead of taking its parent's.</summary>
    [NonSerialized] public bool KeepIsland;

    /// <summary>
    ///     A break's guardian: it stands where it came out until it has someone to fight (as the classic raid boss does),
    ///     and it walks at them for longer than 5 seconds before it gives up. It notices raiders 20 m off, and that far
    ///     (or round a pier) took longer: it turned back, noticed them again and set off again, round and round.
    /// </summary>
    [NonSerialized] public bool StandsGuard;
    public IReadOnlyDictionary<string, float> Aggro => attackerAggro;
    [HideInInspector] public bool InCombat { get; set; }

    /// <summary>Stunned by a hero's skill (HeroSkill): it does nothing until then.</summary>
    [NonSerialized] public float StunnedUntil;

    /// <summary>A hero mode wave enemy (WaveRun): it never loses interest in its target.</summary>
    [NonSerialized] public bool Hunting;

    /// <summary>
    ///     One of a tower part's monsters (TowerFloor, not a guardian or its helpers): it has no island, yet it ambles
    ///     about its spot when idle as island enemies do (the owner, 2026-11-26: they stood still until hit).
    /// </summary>
    [NonSerialized] public bool TowerMonster;

    private string _name;

    public string Name => _name ?? (_name = name);
    public float HealthBarOffset => healthBarOffset;
    [HideInInspector] public bool IsRaidBoss;
    [HideInInspector] public bool IsDungeonBoss;

    public bool IsDungeonEnemy;

    private float hitRangeRadius;

    public bool Removed;

    public Vector3 Position => _transform.position;

    float showDebugInfoTime;

    public PlayerController TargetPlayer;
    private StatsModifiers statsModifiers = new StatsModifiers();
    public StatsModifiers GetModifiers() => statsModifiers;

    [Button("Adjust Placement")]
    public void AdjustPlacement()
    {
        PlacementUtility.PlaceOnGround(this.gameObject);
    }

    [Button("Assign Dependencies")]
    public void AssignDependencies()
    {
        AssignManagers();

        if (!this.Island)
        {
            var im = GameObject.FindAnyObjectByType<IslandManager>();
            this.Island = im.FindIsland(this.transform.position);
        }
    }

    private void AssignManagers()
    {
        if (!this.game) this.game = FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        if (!damageCounterManager) damageCounterManager = GameObject.FindAnyObjectByType<DamageCounterManager>(FindObjectsInactive.Include);
        if (!healthBarManager) healthBarManager = GameObject.FindAnyObjectByType<HealthBarManager>(FindObjectsInactive.Include);
        if (!movement) movement = GetComponent<EnemyMovementController>();
    }

    [Button("Rename")]
    public void Rename()
    {
        this.name = "Enemy Lv. " + Stats.CombatLevel;
    }

    [Button("Make into enemy")]
    public void Create()
    {
        AdjustPlacement();

        this.HandleFightBack = true;
        this.healthBarOffset = 0.25f;
        this.attackRange = 5f;
        this.attackTimer = 0f;
        this.attackInterval = 0.75f;
        this.ExpFactor = 1f;
        this.AggroRange = 7.5f;
        this.AutomaticRespawn = true;

        this.gameObject.EnsureComponent<SphereCollider>(x =>
        {
            x.center = new Vector3(0.01979065f, 1.021983f, 0f);
            x.radius = 1.796585f;
        });

        this.gameObject.EnsureComponent<CapsuleCollider>(x =>
        {
            x.center = new Vector3(0, 0.84f, 0);
            x.radius = 0.24f;
            x.height = 1.89f;
        });

        this.gameObject.EnsureComponent<Animator>(x =>
        {
            // set runtime controller to Humanoid Enemy. Unfortunately its not in our resources folder so we cant.
            //x.runtimeAnimatorController = 
            // but! we can find another enemycontroller that has one!

            // default to pick humanoid Enemy, as 90%+ of the enemies are humanoids.
            if (!humanoidEnemy)
            {
                foreach (var enemy in FindObjectsOfType<EnemyController>())
                {
                    var animator = enemy.GetComponent<Animator>();
                    if (!animator) continue;
                    var controller = animator.runtimeAnimatorController;
                    if (controller && controller.name == "Humanoid Enemy")
                    {
                        humanoidEnemy = controller;
                        break;
                    }
                }
            }
            if (!x.runtimeAnimatorController)
                x.runtimeAnimatorController = humanoidEnemy;
        });

        var nma = this.gameObject.EnsureComponent<NavMeshAgent>(x =>
        {
            x.speed = 3.5f;
            x.angularSpeed = 120;
            x.acceleration = 8f;
            x.stoppingDistance = 0;
            x.autoBraking = true;
            x.radius = 0.5f;
            x.height = 2f;
            x.avoidancePriority = 50;
            x.baseOffset = 0;//-0.125f;
        });

        this.gameObject.EnsureComponent<EnemyMovementController>(x =>
        {
            x.minDestinationDistance = 1f;
            x.attackAnimationLength = 0.5f;
            x.deathAnimationLength = 1f;
            x.enemyController = this;
            x.navMeshAgent = nma;
        });

        AssignDependencies();

        // reload all chunks. We may not have the latest one
        this.game.Chunks.Init(true);

        // after finding island, lets compare to other islands with fighting chunks.
        var fightingAreas = this.game.Chunks.GetChunksOfType(TaskType.Fighting).OrderBy(x => x.RequiredCombatLevel + x.RequiredSkilllevel).ToArray();

        // get previous chunk, and not the one owned by this enemy.
        var thisChunk = GetComponentInParent<Chunk>();
        var thisIndex = System.Array.IndexOf(fightingAreas, thisChunk);
        if (thisIndex > 1)
        {
            var strongestEnemies = new List<EnemyController>();
            var levelRequirements = new List<int>();
            for (var i = 0; i < thisIndex; i++)
            {
                var chunk = fightingAreas[i];
                levelRequirements.Add(chunk.RequiredCombatLevel + chunk.RequiredSkilllevel);
                var enemies = chunk.gameObject.GetComponentsInChildren<EnemyController>(true);
                strongestEnemies.Add(enemies.OrderByDescending(x => x.Stats.CombatLevel).FirstOrDefault());
            }

            if (strongestEnemies.Count < 1)
            {
                // didnt work.
                return;
            }

            // lets simplify it, take first and last, delta divided by the count
            var last = strongestEnemies[^1];
            var first = strongestEnemies[0];
            var statsDelta = last.Stats - first.Stats;
            var eqDelta = last.EquipmentStats - first.EquipmentStats;
            var statsAvg = statsDelta / strongestEnemies.Count;
            var eqAvg = eqDelta / strongestEnemies.Count;

            var avgLevelReqJump = levelRequirements.Average();
            var thisLevelReqJump = (thisChunk.RequiredCombatLevel + thisChunk.RequiredSkilllevel) - levelRequirements[^1];

            var boostLvReq = Mathf.Max(1f, (float)thisLevelReqJump / (float)avgLevelReqJump);

            var levelJumpInc = Mathf.Max(1f, 1f - boostLvReq) * 0.25f;

            //this.Stats = ... get stats
            //last.Stats.CopyTo(this.Stats);
            //this.Stats.TakeBestOf(last.Stats);
            this.Stats = new Skills();
            this.Stats += last.Stats + (last.Stats * levelJumpInc);
            this.Stats += (statsAvg * boostLvReq);

            this.EquipmentStats = new EquipmentStats();
            this.EquipmentStats += last.EquipmentStats;
            this.EquipmentStats += (eqAvg * boostLvReq);
        }
        if (this.name.Contains("_") || this.name.Contains(" Lv. ")) // only prefab names should be replaced. so we don't accidently rename Named enemies.
            this.Rename();
    }

    public int GetAttackerCountExcluding(PlayerController player)
    {
        if (AttackerNames.Contains(player.Name))
        {
            return Attackers.Count - 1;
        }
        return Attackers.Count;
    }

    public void OnDrawGizmosSelected()
    {
        try
        {
            showDebugInfoTime = 1f;
            if (this.Target)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(this.transform.position, this.Target.position);
            }

            if (this.movement && this.movement.isMovingInternal)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(this.transform.position, this.movement.Destination);
            }
        }
        catch (System.Exception exc)
        {
            // ignored
        }
    }

    void OnDestroy()
    {
        Removed = true;
        attackerAggro.Clear();
        Attackers.Clear();
        AttackerNames.Clear();

        if (healthBar)
        {
            healthBarManager.Remove(this.healthBar);
            healthBar = null;
            healthBarManager = null;
        }

        EquipmentStats = null;
        Stats = null;
    }

    void Start()
    {

        // an enemy made in code can be given its island before its first frame (a break's guardian and horde,
        // BreakRun.Open, KeepIsland): keep it. Taking the parent's here left them with none, so no raider was a valid
        // target and the guardian ambled about using only its slams (Jchung on Discord, 2026-12-11: break bosses spin
        // in circles, their horde never attacks)
        var parentIsland = GetComponentInParent<IslandController>();
        if (!KeepIsland || !this.Island) this.Island = parentIsland;

        this.dungeonBossController = GetComponent<DungeonBossController>();
        this.raidBossController = GetComponent<RaidBossController>();
        this.dungeon = GetComponentInParent<DungeonController>();

        if (dungeon && !DungeonRoom)
        {
            DungeonRoom = GetComponentInParent<DungeonRoomController>();
        }

        if (!this.game)
            this.game = FindAnyObjectByType<GameManager>();

        this.IsDungeonBoss = !!this.dungeonBossController;
        this.IsRaidBoss = !!raidBossController;

        if (IsDungeonBoss || parentIsland == null || dungeon || DungeonRoom)
        {
            IsDungeonEnemy = true;
        }

        //if (!wander) wander = this.GetComponent<WanderScript>();                
        if (!damageCounterManager) damageCounterManager = GameObject.FindAnyObjectByType<DamageCounterManager>();
        if (!healthBarManager) healthBarManager = GameObject.FindAnyObjectByType<HealthBarManager>();
        if (!movement) movement = GetComponent<EnemyMovementController>();

        if (!spawnPositionSet)
        {
            spawnPoint = Position;
            spawnRotation = transform.rotation;
            spawnPositionSet = true;
        }

        if (/*game.Graphics && GraphicsToggler.GraphicsEnabled && */ healthBarManager && !IsRaidBoss && !IsDungeonBoss)
        {
            healthBar = healthBarManager.Add(this);
        }

        //if (game.Graphics.IsGraphicsEnabled && healthBarManager && !IsRaidBoss && !IsDungeonBoss)
        //{
        //    healthBar = healthBarManager.Add(this);
        //}

        if (EquipmentStats == null)
        {
            EquipmentStats = new EquipmentStats();
        }
        if (Stats == null)
        {
            Stats = new Skills();
        }

        this.hitRangeCollider = GetComponent<SphereCollider>();
        if (hitRangeCollider)
        {
            hitRangeRadius = hitRangeCollider.radius;
        }
    }
    /// <summary>
    ///     Takes the levels, gear numbers and attack speed from the definition. Runs on Awake, so code that spawns an
    ///     enemy and then sets its stats (dungeons, waves, the pirates' raid) still has the last word.
    /// </summary>
    public void ApplyDefinition()
    {
        if (!Definition || Definition.Definition == null) return;
        var d = Definition.Definition;
        if (d.AttackInterval > 0) attackInterval = (float)d.AttackInterval;
        if (d.Scaled) return;
        Stats = Definition.CreateSkills();
        EquipmentStats = Definition.CreateEquipment();
    }

    public float GetHitRange()
    {
        return hitRangeRadius;
    }

    void Awake()
    {
        this._transform = this.transform;
        ApplyDefinition();
        AssignManagers();
        FindFirstObjectByType<EnemyManager>().Register(this);
    }

    public void Poll()
    {
        FreezeChecker.SetCurrentScriptUpdate(this.Name);
        if (GameCache.IsAwaitingGameRestore)
        {
            return;
        }

        //if (SpawnPoint && Mathf.Abs(SpawnPoint.transform.position.y - PositionInternal.y) >= 5)
        //{
        //    SetPosition(SpawnPoint.transform.position);
        //    //this.transform.position = ;
        //}

        if (Removed) //  || !gameObject || gameObject == null
        {
            return;
        }

        movement.Poll();

        if (StunnedUntil > Time.time) return;

        // in a fight but without a target (it died, left, or was never valid): pick the next one by threat before
        // falling back to ambling, so a boss never strolls about in circles while it is being hit
        if (InCombat && !Target) ChooseByThreat();

        if ((!InCombat || !Target) && (!IsDungeonEnemy || TowerMonster))
        {
            Wander();
            return;
        }
        if (wanderSpeed >= 0f) EndWander();

        if (!IsDungeonBoss)
        {
            if (noDamageDropTargetTimer >= 0)
            {
                noDamageDropTargetTimer += GameTime.deltaTime;
            }

            if (noDamageDropTargetTimer >= (StandsGuard ? 15f : 5f) && !Hunting)
            {
                noDamageDropTargetTimer = -1f;
                ClearTarget();
                SetDestination(spawnPoint);
                return;
            }

            if (!TargetPlayer && Target)
            {
                TargetPlayer = Target.GetComponent<PlayerController>();
                if (!TargetPlayer)
                    return;
            }
        }

        if (IsDungeonBoss)
        {
            if (!dungeonBossController.UpdateAction())
            {
                return;
            }

            SetTarget(dungeonBossController.GetAttackableTarget());

            if (!TargetPlayer)
            {
                return;
            }
            //dungeonBossController.UpdateHealthBar();
        }
        else if (TargetEscort && !TargetEscort.Alive)
        {
            // the lost villager fell: the player it stood by, else nobody
            TargetEscort = null;
            Target = TargetPlayer ? TargetPlayer.transform : null;
            if (!HasValidTarget)
            {
                ClearTarget();
                InCombat = false;
                Lock();
                return;
            }
        }
        else if (TargetPet && !ThreatAlive(TargetPet))
        {
            // the pet it fought went down (or out of sight): the next with the most threat, else its owner
            var owner = TargetPlayer;
            TargetPet = null;
            Target = owner ? owner.transform : null;
            ChooseByThreat();
            if (!HasValidTarget)
            {
                ClearTarget();
                InCombat = false;
                Lock();
                return;
            }
        }
        else if (!HasValidTarget)
        {
            ClearTarget();
            InCombat = false;
            Lock();
            return;
        }

        if (!Target) return;
        var dist = Vector3.Distance(Position, Target.position);
        //if (dist >= (attackRange + TargetPlayer.GetAttackRange()) && !IsDungeonEnemy)
        //{
        //    Lock();
        //    return;
        //}

        if (dist <= Reach * 1.05f) // add some margin
        {
            // we can reach our target
            Lock();

            if (HandleFightBack)
            {
                AttackTarget(TargetPlayer);
            }
        }
        else if (Hunting && movement && movement.Swinging)
        {
            // a hunter (hero mode) stands to finish its swing: a hero who steps or rolls away makes it miss
            Lock();
        }
        else if (!CombatEffects.CannotMove(this)) // rooted, stunned or frozen: it stays put
        {
            Chase(Target.position);
        }
    }

    // ---- Reach and chasing ---------------------------------------------------------------------------------------

    private const float ChaseTurn = 720f;
    private const float ChaseAcceleration = 40f;

    /// <summary>
    ///     How far its blows reach from its middle: its attack range, plus how much wider than a person its body is. A
    ///     scaled-up boss had a person's reach, could not get that close through a ring of raiders and slid round its
    ///     target facing it, a literal circle (the owner, 2026-12-13: bosses walk in circles and do not attack).
    /// </summary>
    private float Reach
    {
        get
        {
            var agent = movement ? movement.navMeshAgent : null;
            var scale = transform.lossyScale;
            var body = agent ? agent.radius * Mathf.Max(scale.x, scale.z) : 0.5f;
            return attackRange + Mathf.Max(0f, body - 0.5f);
        }
    }

    /// <summary>Walks at its target: stops once within reach instead of aiming for the target's very middle, and turns at once.</summary>
    public void Chase(Vector3 at)
    {
        Unlock();
        movement.SetDestination(at);
        var agent = movement ? movement.navMeshAgent : null;
        if (!agent) return;
        agent.stoppingDistance = Reach * 0.85f;
        if (agent.angularSpeed < ChaseTurn) agent.angularSpeed = ChaseTurn;
        if (agent.acceleration < ChaseAcceleration) agent.acceleration = ChaseAcceleration;
    }

    // ---- Wandering ---------------------------------------------------------------------------------------------

    private const float WanderRadius = 4f;
    private const float WanderPace = 1.7f; // the Humanoid Enemy's walk clip covers about 1.8 m/s
    private const float WanderSightRange = 150f;
    private const float WanderMinStep = 1.5f;
    private const float WanderTurn = 540f; // at the agents' own 120 degrees a second a short amble curved round
    private float nextWander;
    private float wanderSpeed = -1f; // the agent's own speed while it ambles, -1 when it does not
    private float wanderTurn;
    private float ambleEnds;

    /// <summary>
    /// An idle enemy ambles about its spawn now and then, at a walk, as in RuneScape, rather than standing still. One a
    /// player has picked stops where it is and waits to be reached (AddAttacker), so training goes on as before. None
    /// sets off where nobody would see it: far from the camera, with graphics off or in potato mode. Island enemies and
    /// a tower part's monsters (<see cref="TowerMonster"/>); never dungeon enemies or bosses.
    /// </summary>
    private void Wander()
    {
        // an amble that takes far longer than its length is circling: two enemies after the same spot orbit it
        if (wanderSpeed >= 0f && movement && movement.isMovingInternal && Time.time > ambleEnds) movement.Stop();
        if (Time.time < nextWander) return;
        nextWander = Time.time + UnityEngine.Random.Range(4f, 11f);
        if (Hunting || IsRaidBoss || StandsGuard || Stats == null || Stats.IsDead || !movement || !spawnPositionSet || Sought()) return;
        if (!GraphicsToggler.GraphicsEnabled || (game && game.PotatoMode)) return;
        var cam = Camera.main;
        if (cam && (cam.transform.position - spawnPoint).sqrMagnitude > WanderSightRange * WanderSightRange) return;
        // the agent may be off (HoldStill locks it): SetDestination turns it back on
        var agent = movement.navMeshAgent;
        if (!agent) return;
        var offset = UnityEngine.Random.insideUnitCircle * WanderRadius;
        if (!NavMesh.SamplePosition(spawnPoint + new Vector3(offset.x, 0f, offset.y), out var hit, 1.5f, agent.areaMask)) return;
        // a shuffle of a step or two is all turning and no walking
        if ((hit.position - Position).sqrMagnitude < WanderMinStep * WanderMinStep) return;
        if (wanderSpeed < 0f)
        {
            wanderSpeed = agent.speed;
            wanderTurn = agent.angularSpeed;
        }
        agent.speed = Mathf.Min(wanderSpeed, WanderPace);
        agent.angularSpeed = Mathf.Max(wanderTurn, WanderTurn);
        movement.Ambling = true;
        SetDestination(hit.position);
        ambleEnds = Time.time + Vector3.Distance(Position, hit.position) / agent.speed * 1.5f + 1f;
    }

    /// <summary>A player on its island has it as their target and is on the way.</summary>
    private bool Sought()
    {
        for (var i = 0; i < Attackers.Count; ++i)
        {
            if (Attackers[i] is PlayerController p && p && !p.Removed && p.Island == Island && ReferenceEquals(p.CombatTarget, this))
                return true;
        }
        return false;
    }

    /// <summary>Someone means to fight it: it stops ambling and waits (a while) to be reached.</summary>
    public void HoldStill(float seconds)
    {
        nextWander = Mathf.Max(nextWander, Time.time + seconds);
        StopWandering();
    }

    private void StopWandering()
    {
        if (wanderSpeed < 0f || InCombat) return;
        movement.Lock();
        EndWander();
    }

    /// <summary>A fight: back to its own pace.</summary>
    private void EndWander()
    {
        var agent = movement ? movement.navMeshAgent : null;
        if (agent)
        {
            agent.speed = wanderSpeed;
            agent.angularSpeed = wanderTurn;
        }
        wanderSpeed = -1f;
        if (movement) movement.Ambling = false;
    }

    public bool HasValidTarget
    {
        get
        {
            return TargetPlayer && !TargetPlayer.Stats.IsDead && !TargetPlayer.isDestroyed && !TargetPlayer.Removed && (this.Island == TargetPlayer.Island || !IsDungeonEnemy);
        }
    }

    /// <summary>
    ///     The time to its next swing: its attack interval, but never less than its attack clip, so each swing's blow
    ///     lands before the next swing starts. A clip longer than the interval started every swing over before its
    ///     blow came: fifteen of the tower's monster kinds (every humanoid on a 1.5 s clip with an interval of 1.0 to
    ///     1.4 s: goblins, skeletons, wraiths, pirates, the Dark Fortress dead) and Ravebridge's skeletons never hit
    ///     anyone until 2026-11-30. They strike at their clip's pace now.
    /// </summary>
    private float SwingPaced() => movement ? Mathf.Max(attackInterval, movement.attackAnimationLength + 0.05f) : attackInterval;

    public void AttackTarget(PlayerController targetPlayer)
    {
        if (!targetPlayer) return;
        if (!movement) return;
        if (CombatEffects.CannotAct(this)) return; // stunned or frozen
        threat.Tick(GameTime.deltaTime); // taunts run out
        // a tower monster that went for a player (TowerFloor.Notice) keeps at it while it can reach them, though they
        // fight another one: it only gives up after a while out of reach (a player who walked off)
        if (TowerMonster) noDamageDropTargetTimer = 0f;
        attackTimer -= GameTime.deltaTime * CombatEffects.AttackSpeedFactor(this); // chilled: slower
        if (attackTimer <= 0f)
        {
            var escort = TargetEscort && TargetEscort.Alive ? TargetEscort : null;
            if (escort)
            {
                movement.Attack(() =>
                {
                    if (this == null || Stats.IsDead || !escort || !escort.Alive) return;
                    if (Vector3.Distance(Position, escort.transform.position) > Reach * 1.25f + 0.6f) return;
                    if (escort.TakeBlow()) ClearTarget();
                });
                attackTimer = SwingPaced();
                return;
            }

            var pet = TargetPet && ThreatAlive(TargetPet) ? TargetPet : null;
            if (pet)
            {
                movement.Attack(() =>
                {
                    if (this == null || Stats.IsDead || !pet || !pet.Targetable) return;
                    // as with players: a pet that moved out of reach while it wound up is missed
                    if (Vector3.Distance(Position, pet.transform.position) > Reach * 1.25f + 0.6f) return;
                    var mine = CombatRules.Sheet(this);
                    if (mine == null || pet.Sheet == null) return;
                    var style = CombatDefinition != null ? CombatDefinition.Style : RavenNest.Combat.AttackStyle.Melee;
                    pet.TakeBlow(CombatRules.PetBlow(mine, style, pet.Sheet));
                });
                attackTimer = SwingPaced();
                return;
            }

            var atHero = HeroController.Active && HeroController.Active.Player == targetPlayer;
            if (atHero && UnityEngine.Random.value < 0.4f) GameSounds.Play(SoundKind.GoblinAttack, Position + Vector3.up, 0.55f, 0f, targetPlayer);
            movement.Attack(() =>
            {
                if (this == null)
                {
                    return;
                }

                if (!Target && targetPlayer)
                {
                    SetTarget(targetPlayer);
                }

                if (Stats.IsDead || !Target || !targetPlayer)
                {
                    ClearTarget();
                    return;
                }

                // the blow lands only if the target is still within reach when it comes down: stepping or rolling away
                // while the enemy winds up dodges it
                if (Vector3.Distance(Position, targetPlayer.Position) > Reach * 1.25f + 0.6f)
                {
                    return;
                }

                var style = CombatDefinition != null ? CombatDefinition.Style : RavenNest.Combat.AttackStyle.Melee;
                var damage = style == RavenNest.Combat.AttackStyle.Ranged ? GameMath.CalculateRangedDamage(this, targetPlayer)
                    : style == RavenNest.Combat.AttackStyle.Magic ? GameMath.CalculateMagicDamage(this, targetPlayer)
                    : GameMath.CalculateMeleeDamage(this, targetPlayer);
                if (atHero) GameSounds.Play(SoundKind.HeroStruck, targetPlayer.Position + Vector3.up, 0.6f, 0f, targetPlayer);
                if (targetPlayer.TakeDamage(this, (int)damage))
                {
                    PlayerKillCount++;
                    ClearTarget();
                }
            });

            attackTimer = SwingPaced();
        }
    }

    public void SetTarget(PlayerController targetPlayer)
    {
        TargetPet = null;
        TargetEscort = null;
        TargetPlayer = targetPlayer;
        if (targetPlayer)
        {
            Target = targetPlayer.transform;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ClearTarget()
    {
        TargetPet = null;
        TargetEscort = null;
        TargetPlayer = null;
        Target = null;
        InCombat = false;
    }

    public bool SetDestination(Vector3 position)
    {
        Unlock();
        // anywhere but at a target (home, an amble, a place it is sent): all the way there
        var agent = movement ? movement.navMeshAgent : null;
        if (agent) agent.stoppingDistance = 0f;
        return movement.SetDestination(position);
    }

    private void OnBecameVisible()
    {
        this.isVisbile = true;
    }
    private void OnBecameInvisible()
    {
        this.isVisbile = false;
    }

    public void LatePoll()
    {
        if (!isVisbile)
        {
            return;
        }

        if (positionLocked)
        {
            transform.position = spawnPoint;
            transform.rotation = spawnRotation;
        }

        if (RotationLocked)
        {
            return;
        }

        if (Target)
        {
            transform.LookAt(Target);
            var euler = transform.rotation.eulerAngles;
            transform.rotation = Quaternion.Euler(0, euler.y, euler.z);
        }
    }

    public Transform Transform => _transform;

    public bool IsEnemy => true;
    public bool GivesExperienceWhenKilled { get; set; } = true;

    public Transform Target { get; private set; }
    public bool IsUnreachable { get; set; }
    public int DeathCount;
    public int PlayerKillCount;

    public EnemySpawnPoint SpawnPoint;

    [NonSerialized] public Transform _transform;

    public void ClearAttackers()
    {
        AttackerNames.Clear();
        Attackers.Clear();
        threat.Clear();
        CombatEffects.Clear(this);
    }
    public bool Heal(int damage)
    {
        return false;
    }
    public bool Attack(IAttackable attacker)
    {
        if (this == null || !this || gameObject == null || !gameObject)
        {
            return false;
        }

        if (attacker == null)
        {
            return false;
        }

        if (Stats.IsDead)
        {
            return false;
        }

        if (!(attacker is PlayerController player))
        {
            return false;
        }

        if (!player)
        {
            return false;
        }

        try
        {
            if (Attackers.Count == 0 && !HoldsEscort)
            {
                SetTarget(player);
                transform.LookAt(player.transform);
            }

            var attackerName = attacker.Name;
            if (AttackerNames.Add(attackerName))
            {
                Attackers.Add(attacker);
            }

            if (!damageCounterManager)
                damageCounterManager = GameObject.FindAnyObjectByType<DamageCounterManager>();

            InCombat = true;

            attackerAggro.TryGetValue(attackerName, out var aggro);

            //var aggroMultiplier = 1f;

            var totalAggro = aggro;

            attackerAggro[attackerName] = totalAggro;

            if ((highestAttackerAggroValue <= totalAggro || Target == null) && !HoldsEscort)
            {
                highestAttackerAggroValue = totalAggro;
                SetTarget(attacker as PlayerController);
            }

            // never between the blow and the fall: a health bar that failed here ("Error handling Damage" in the logs
            // of v0.9.7) left a monster at no health that never fell and never came back
            try { UpdateHealthbar(); }
            catch (Exception exc) { Shinobytes.Debug.LogWarning("EnemyController.TakeDamage: the health bar of " + name + " failed: " + exc.Message); }

            if (!Stats.IsDead)
            {
                // when an enemy has been ignored for some time, it will lose its interest
                // to attack its target. this is to avoid having them forever following
                // a player that has stopped training combat.
                noDamageDropTargetTimer = 0f;
                return false;
            }

            noDamageDropTargetTimer = -1f;
            InCombat = false;
            highestAttackerAggroValue = 0;

            ClearTarget();

            Unlock();

            if (movement) movement.Die();
            if (AutomaticRespawn) Respawn();
            return true;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Error handling Damage: " + exc);
            return false;
        }
    }

    public bool TakeDamage(IAttackable attacker, int damage)
    {
        if (this == null || !this || gameObject == null || !gameObject)
        {
            return false;
        }

        if (attacker == null)
        {
            return false;
        }

        if (Stats.IsDead)
        {
            return false;
        }

        if (!(attacker is PlayerController player))
        {
            return false;
        }

        if (!player)
        {
            return false;
        }

        // a helper's blow on a wave enemy counts against the hero's hit (WaveRun, soft capped)
        var run = WaveRun.Current;
        if (run && !run.Finished) damage = run.HelperDamage(player, this, damage);

        try
        {
            if (Attackers.Count == 0 && !HoldsEscort)
            {
                SetTarget(player);
                transform.LookAt(player.transform);
            }

            if (!damageCounterManager)
                damageCounterManager = GameObject.FindAnyObjectByType<DamageCounterManager>(FindObjectsInactive.Include);

            InCombat = true;

            if (damageCounterManager)
                damageCounterManager.Add(transform, damage, false, IsDungeonBoss || IsRaidBoss || MergeDamage || (MergeWhenCrowded && Attackers.Count >= CrowdAttackers));
            //dc.Color = player.PlayerNameHexColor;

            // the helpers' score counts what the blow took, not the overkill (a level 999 one-shotting goblins
            // would otherwise always top it)
            var took = Mathf.Max(0, Mathf.Min(damage, (int)Stats.Health.CurrentValue));
            Stats.Health.Add(-damage);
            HeroHelpers.Damage(player, took);
            // the meters (a dungeon, a tower boss, or the part being trained on): what the blow took, whatever dealt it
            TowerManager.MeterHit(player, this, took);
            Struck?.Invoke(this, player, Stats.IsDead);

            var aggroMultiplier = 1f;
            // a one-handed sword draws attention, for those fighting with it: an archer or mage who still had one on
            // pulled bosses off the tank without knowing why. Not a dagger (docs/daggers-design.md): it is a one-handed
            // sword in the item list, and the quiet weapon
            var sword = player.Inventory.GetMeleeWeapon();
            if (sword != null && sword.Type == RavenNest.Models.ItemType.OneHandedSword && (sword.Item == null || !RavenNest.Combat.Daggers.IsDagger(sword.Item.Id))
                && !player.TrainingRanged && !player.TrainingMagic && !player.TrainingHealing)
                aggroMultiplier = 2.5f;

            float aggro = 0;
            if (attacker != null)
            {
                if (IsRaidBoss)
                {
                    raidBossController.Activate();
                }

                var attackerName = attacker.Name;
                if (AttackerNames.Add(attackerName))
                {
                    Attackers.Add(attacker);
                }

                attackerAggro.TryGetValue(attackerName, out aggro);

                var totalAggro = aggro + (damage * aggroMultiplier);

                attackerAggro[attackerName] = totalAggro;

                if (CombatRules.Enabled)
                {
                    // a pet's blow is the pet's threat (its species' multiplier); the owner's own blows are the owner's
                    if (petBlow) threat.AddDamage(petBlow, damage, petBlow.ThreatMultiplier);
                    else threat.AddDamage(player, damage, aggroMultiplier * CombatRules.ThreatBonus(player));
                    ChooseByThreat();
                }
                else if ((highestAttackerAggroValue <= totalAggro || Target == null) && !HoldsEscort)
                {
                    highestAttackerAggroValue = totalAggro;
                    SetTarget(attacker as PlayerController);
                }
            }


            if (!Stats.IsDead)
            {
                try { UpdateHealthbar(); }
                catch (Exception exc) { Shinobytes.Debug.LogWarning("EnemyController.TakeDamage: the health bar of " + name + " failed: " + exc.Message); }

                // when an enemy has been ignored for some time, it will lose its interest
                // to attack its target. this is to avoid having them forever following
                // a player that has stopped training combat.
                noDamageDropTargetTimer = 0f;
                return false;
            }

            DeathCount++;
            noDamageDropTargetTimer = -1f;
            InCombat = false;
            highestAttackerAggroValue = 0;
            ClearTarget();
            Unlock();

            if (movement) movement.Die();
            if (AutomaticRespawn) Respawn();
            return true;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Error handling Damage: " + exc);
            return false;
        }
    }

    private void UpdateHealthbar()
    {
        if (this.IsRaidBoss || this.IsDungeonBoss)
        {
            return;
        }

        if (!GraphicsToggler.GraphicsEnabled)
        {
            return;
        }

        if (!healthBar)
        {
            AssignManagers();
            if (healthBarManager) healthBar = healthBarManager.Add(this);
        }
        if (healthBar)
        {
            healthBar.UpdateHealth();
        }
    }

    public IReadOnlyList<IAttackable> GetAttackers()
    {
        return Attackers;
    }

    public EquipmentStats GetEquipmentStats()
    {
        return EquipmentStats;
    }

    public Skills GetStats()
    {
        return Stats ?? (Stats = new Skills());
    }
    public int GetCombatStyle()
    {
        return 1;
    }

    public void Respawn(float forcedRespawnTime = -1)
    {
        try
        {
            if (!this.gameObject.activeSelf)
            {
                RespawnImpl();
                return;
            }

            StartCoroutine(_Respawn(forcedRespawnTime));
        }
        catch (Exception exc)
        {
            // do nothing right now
        }
    }

    private IEnumerator _Respawn(float forcedRespawnTime = -1)
    {
        yield return new WaitForSeconds(forcedRespawnTime != -1
            ? forcedRespawnTime
            : respawnTime);
        gameObject.SetActive(true);
        yield return null;
        if (movement) movement.Revive();
        RespawnImpl();
    }

    /// <summary>
    ///     Back now, whatever became of its own return (TowerFloor.Mend: a monster whose return never came). A wait
    ///     that still runs is stopped first, so it does not come back twice.
    /// </summary>
    public void RespawnNow()
    {
        try
        {
            StopAllCoroutines();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (movement) movement.Revive();
            RespawnImpl();
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("EnemyController.RespawnNow: " + name + ": " + exc.Message);
        }
    }

    private void RespawnImpl()
    {
        Lock();
        gameObject.SetActive(true);
        IsUnreachable = false;
        ClearAttackers();
        attackerAggro.Clear();
        transform.position = spawnPoint;
        //transform.rotation = spawnRotation;
        Respawning?.Invoke(this);
        Stats.Health.Reset();
        if (movement) movement.Revive();
        Unlock();
    }

    /// <summary>To life at a place, full health and no attackers (hero mode's waves reuse their fallen).</summary>
    public void SpawnAt(Vector3 position)
    {
        spawnPoint = position;
        spawnPositionSet = true;
        gameObject.SetActive(true);
        if (!movement) movement = GetComponent<EnemyMovementController>();
        ResetState();
        Lock();
        transform.position = position;
        if (movement) movement.Revive();
        Unlock(true);
    }

    internal void ResetState()
    {
        ClearAttackers();
        attackerAggro.Clear();
        Stats.Health.Reset();
        ClearTarget();
        if (movement) movement.ResetVisibility();
    }

    public void Lock()
    {
        if (!movement) movement = GetComponent<EnemyMovementController>();
        if (!movement) return;
        movement.Lock();
    }

    public void Unlock(bool adjustToNavMesh = false)
    {
        if (!movement) movement = GetComponent<EnemyMovementController>();
        if (!movement) return;
        movement.Unlock(adjustToNavMesh);
    }

    internal void SetPosition(Vector3 position)
    {
        if (!movement) movement = GetComponent<EnemyMovementController>();
        if (!movement) return;
        movement.SetPosition(position);
    }

    public void RemoveAttacker(PlayerController player)
    {
        if (AttackerNames.Remove(player.PlayerName))
        {
            Attackers.Remove(player);
            threat.Remove(player);
            var pet = player.BattlePets != null ? player.BattlePets.Controller : null;
            if (pet) threat.Remove(pet);
            if (TargetPet && TargetPet.Owner == player) TargetPet = null;

            if (Attackers.Count == 0 || TargetPlayer == player)
            {
                TargetPlayer = null;
                Target = null;
            }
        }
    }

    public void AddAttacker(PlayerController player)
    {
        if (AttackerNames.Add(player.PlayerName))
        {
            Attackers.Add(player);
        }

        // picked as a target: it stops where it is for the player to reach it
        StopWandering();
    }

    internal void Unstuck()
    {
        if (!movement.navMeshAgent.isOnNavMesh)
        {
            // reset position to spawn position
            // SetPosition(spawnPoint);

            Lock();
            gameObject.SetActive(true);
            ClearAttackers();
            attackerAggro.Clear();
            transform.position = spawnPoint;
            Unlock();
        }
    }
}
