using System.Collections.Generic;
using RavenNest.Combat;
using RavenNest.Models;
using UnityEngine;

/// <summary>
///     A battle pet in the world (docs/battle-pets-design.md): follows its owner, joins the owner's fights on the
///     owner's target, and uses its skills by themselves. How its attacks look comes from its species' strike style,
///     so every model can fight: Bite plays the model's attack clip, Pounce is a leap done in code (crouch, jump in,
///     squash on the hit, hop back), Bolt stays back and fires a bolt of its element. Its blows are worked out with
///     the shared combat rules from the species' sheet and land as its owner's (threat, kills and experience go to the
///     owner; status effects too). A tank pet takes a share of the blows on its owner (all of them while it guards); at
///     0 health a pet is knocked out for 30 s, with no penalty.
///     Its owner's Beastmaster tree (docs/combat-skills-design.md) makes it stronger, tougher and quicker back up,
///     gives it a skill slot, lets its owner command it (Sic 'Em, Mend Pet, Call of the Wild), and at the top brings a
///     packmate: a second controller for the same pet at half strength (<see cref="IsTwin"/>).
/// </summary>
public sealed class BattlePetController : MonoBehaviour
{
    private const float SnapDistance = 14f;
    private const float FollowSlack = 0.6f;
    private const float RunSpeed = 4.5f;
    private const float FightGrace = 2.5f;      // seconds it waits where an enemy fell for the next one
    private const float LeaveFightBeyond = 22f;  // a target this far from the owner is not the pet's business

    public PlayerController Owner { get; private set; }
    public BattlePet Data { get; private set; }
    public PetSpecies Species { get; private set; }
    public int Health { get; private set; }
    public int MaxHealth { get; private set; }
    public bool KnockedOut => Time.time < knockedUntil;

    /// <summary>
    ///     Pack Leader's packmate: the same pet a second time at half strength, on its owner's other side. It fights
    ///     and uses the pet's skills, but it is nobody's target, guards nobody and earns nothing: the pet in the stable
    ///     is the one that counts.
    /// </summary>
    public bool IsTwin { get; private set; }
    public const float TwinStrength = 0.5f;

    // from its owner's skill tree (Beastmaster), read whenever the pet or the build changes
    private float bondPower = 1f, bondRecovery, bondGuard, bondAlpha;
    private int bondSlots;
    private bool bondShared, bondSafe;
    // the model's own size, before a packmate's or an Alpha's
    private Vector3 rawScale = Vector3.one;
    private float rawHeight = 0.6f;

    /// <summary>Trailblazer: while its owner gathers, the pet is never knocked out (and one that is gets up).</summary>
    private bool SafeNow
    {
        get
        {
            if (!bondSafe || !Owner) return false;
            switch (Owner.ActiveSkill)
            {
                case Skill.Woodcutting: case Skill.Mining: case Skill.Fishing: case Skill.Farming: case Skill.Gathering: return true;
                default: return false;
            }
        }
    }
    // Call of the Wild: more damage for a while
    private float commandDamageUntil, commandDamage;

    /// <summary>How much harder it hits and heals than its sheet says: Fang and Claw, a command, half for a packmate.</summary>
    private float Power => bondPower * (IsTwin ? TwinStrength : 1f) * (Time.time < commandDamageUntil ? 1f + commandDamage : 1f);

    /// <summary>
    ///     Enemies can go for it (docs/battle-pets-design.md, "Enemies and pets"): out, drawn and standing with its
    ///     owner. Unseen pets (the setting off, potato mode) still fight but are never attacked, so no enemy swings
    ///     at nothing; their tank share of the owner's blows stays.
    /// </summary>
    public bool Targetable => this && !IsTwin && !KnockedOut && placed && Shown && Owner && !Owner.isDestroyed && Owner.Stats != null && !Owner.Stats.IsDead;

    /// <summary>How much threat its blows and heals make: its species' multiplier (tanks 2.5).</summary>
    public double ThreatMultiplier => sheet != null && sheet.ThreatMultiplier > 0 ? sheet.ThreatMultiplier : 1;

    /// <summary>Its combat sheet, for enemies working out a blow on it.</summary>
    public CombatSheet Sheet => sheet;
    public float Height => model != null ? model.Height : 0.6f;

    /// <summary>Whether battle pets are drawn (Settings > Battle pets, never in potato mode). Unseen, they still fight.</summary>
    public static bool Shown
    {
        get
        {
            if (shownFrame == Time.frameCount) return shown;
            shownFrame = Time.frameCount;
            var game = GameManager.Instance;
            shown = SettingsApplier.BattlePets && !(game && game.PotatoMode);
            return shown;
        }
    }
    private static bool shown = true;
    private static int shownFrame = -1;

    private PetModels.Model model;
    private PetClipPlayer clips;
    private CombatSheet sheet;
    private readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();
    private readonly List<IAttackable> targets = new List<IAttackable>();
    private static readonly PetRandom random = new PetRandom();
    private static Shinobytes.UI.FloatingTextView floating;
    private static DamageCounterManager counters;

    private float knockedUntil, nextAttack, guardUntil, lastFight, nextRegen, nextGround, groundY, skillPauseUntil;
    private float hardenUntil, hardenAmount, frenzyUntil, frenzyAmount;
    private Vector3 position;
    private Quaternion rotation;
    private float speed;
    private bool placed;

    // the strike being played: a pounce's leap, a bite's wait for the clip's hit, a bolt's hop
    private enum Move { None, Windup, Leap, Land, Back, BiteWait, Hop }
    private Move move;
    private float moveStarted, moveLength;
    private Vector3 moveFrom, moveTo;
    private EnemyController moveTarget;
    private System.Action moveHit;
    private Vector3 baseScale = Vector3.one;

    public static BattlePetController Spawn(PlayerController owner, BattlePet data, bool twin = false)
    {
        var species = BattlePets.GetSpecies(data?.Species);
        if (!owner || species == null) return null;
        var go = new GameObject("Battle pet: " + owner.PlayerName + "'s " + data.Name + (twin ? " (packmate)" : ""));
        var pet = go.AddComponent<BattlePetController>();
        pet.IsTwin = twin;
        pet.Setup(owner, data, species);
        return pet;
    }

    /// <summary>The model for its stage; a packmate's is a little smaller than the pet's own.</summary>
    private void MakeModel()
    {
        model = PetModels.Create(Species, Data.Stage, Data.Prefab);
        if (model == null) return;
        model.Root.transform.SetParent(transform, false);
        model.Root.transform.localPosition = Vector3.zero;
        model.Root.transform.localRotation = Quaternion.identity;
        rawScale = model.Root.transform.localScale;
        rawHeight = model.Height;
        Size();
        clips = new PetClipPlayer(model.Animator, model.Clips, Species.Strike == PetStrike.Bolt);
    }

    /// <summary>The model's size: a packmate a little smaller than the pet, an Alpha's pet larger (its owner's capstone).</summary>
    private void Size()
    {
        if (model == null || !model.Root) return;
        var size = (IsTwin ? 0.85f : 1f) * (1f + bondAlpha);
        model.Root.transform.localScale = rawScale * size;
        model.Height = rawHeight * size;
        baseScale = model.Root.transform.localScale;
    }

    private void Setup(PlayerController owner, BattlePet data, PetSpecies species)
    {
        Owner = owner;
        Data = data;
        Species = species;
        MakeModel();
        Refresh(data);
        Health = MaxHealth;
    }

    /// <summary>New numbers from the server (a level, an evolution, other slots).</summary>
    public void Refresh(BattlePet data)
    {
        var stageChanged = Data != null && data != null && Data.Stage != data.Stage;
        Data = data ?? Data;
        syncedTo = SyncLevel();
        sheet = Species.Sheet(EffectiveLevel(syncedTo), Data.Stage);
        // its owner's skill tree (Beastmaster): Fang and Claw, Thick Hide, Back on Its Feet, Guardian's Oath, Trick
        // Training, Shared Mending
        var build = Owner ? Owner.SkillBuild : null;
        var bond = build != null && CombatRules.Enabled ? build.Passives() : new GearStats();
        // and what its owner wears (the Beastmaster line): the same stats, added to the tree's
        float Gear(GearStat stat) => Owner && CombatRules.Enabled && Owner.EquipmentStats != null ? (float)Owner.EquipmentStats.Pet(stat) : 0f;
        bondPower = 1f + Mathf.Max(0f, (float)bond[GearStat.PetPower] + Gear(GearStat.PetPower));
        bondRecovery = Mathf.Clamp((float)bond[GearStat.PetRecovery] + Gear(GearStat.PetRecovery), 0f, 0.75f);
        bondGuard = Mathf.Max(0f, (float)bond[GearStat.PetGuard] + Gear(GearStat.PetGuard));
        bondSlots = build != null && CombatRules.Enabled ? build.ExtraPetSkillSlots : 0;
        bondShared = build != null && CombatRules.Enabled && build.HealsReachPet;
        bondSafe = bond[GearStat.PetSafeGathering] > 0;
        // Alpha: one larger pet (the size changes at once when the ending is learned or taken back)
        var alpha = Mathf.Clamp((float)bond[GearStat.PetAlpha], 0f, 1f);
        if (!Mathf.Approximately(alpha, bondAlpha))
        {
            var grew = alpha > bondAlpha;
            bondAlpha = alpha;
            if (move == Move.None) Size();
            if (grew && placed && Shown) PetFx.Burst(transform.position, Mathf.Max(0.6f, Height), PetFx.ElementColor(Species.Element));
        }
        var share = MaxHealth > 0 ? (float)Health / MaxHealth : 1f;
        MaxHealth = Mathf.Max(1, Mathf.RoundToInt(sheet.MaxHealth * (1f + Mathf.Max(0f, (float)bond[GearStat.PetHealth] + Gear(GearStat.PetHealth))) * (IsTwin ? TwinStrength : 1f)));
        Health = Mathf.Clamp(Mathf.RoundToInt(MaxHealth * share), 1, MaxHealth);
        if (stageChanged)
        {
            // the next model (or the same one bigger)
            if (model != null && model.Root) Destroy(model.Root);
            clips?.Dispose();
            MakeModel();
            PetFx.Burst(transform.position, Mathf.Max(0.6f, Height), PetFx.ElementColor(Species.Element));
        }
    }

    private void OnDestroy() => clips?.Dispose();

    // ---------------------------------------------------------------- every frame

    private void Update()
    {
        if (!Owner || Owner.isDestroyed) { Destroy(gameObject); return; }

        var hidden = Owner.ferryHandler.OnFerry || Owner.ferryHandler.Active || Owner.onsenHandler.InOnsen || Owner.Stats == null || Owner.Stats.IsDead;
        var drawn = !hidden && Shown;
        if (model != null && model.Root && model.Root.activeSelf != drawn) model.Root.SetActive(drawn);
        if (drawn) clips?.Tick();
        if (hidden) { placed = false; move = Move.None; return; }

        if (KnockedOut && SafeNow) GetUp(); // Trailblazer: on its feet while its owner gathers
        if (KnockedOut) { Lie(); return; }
        if (knockedUntil > 0f) GetUp();

        var target = FightTarget();
        if (target) lastFight = Time.time;
        Regenerate();

        if (move != Move.None) { Strike(); return; }

        Vector3 goal;
        float slack;
        if (target)
        {
            var standoff = Standoff(target);
            var from = target.Position;
            var away = position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Owner.Position - from;
            // a packmate takes the enemy from another side than the pet, so the two do not stand in each other
            var first = IsTwin ? Owner.BattlePets.Controller : null;
            if (first) away = Quaternion.Euler(0f, 55f, 0f) * (first.transform.position - from);
            away.y = 0f;
            goal = from + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.forward) * standoff;
            slack = 0.4f;
        }
        else if (Time.time - lastFight < FightGrace && (position - Owner.Position).sqrMagnitude < LeaveFightBeyond * LeaveFightBeyond)
        {
            // the enemy just fell: wait where it is for the owner's next one instead of running back to heel and out
            // again (fast kills left a melee pet walking all the time, Admiral_Ner on Discord 2026-12-18)
            goal = position;
            slack = FollowSlack;
        }
        else
        {
            goal = Owner.transform.TransformPoint(Heel);
            slack = FollowSlack;
        }

        Walk(goal, slack, target);

        if (target && Time.time >= nextAttack)
        {
            var reach = Standoff(target) + 0.8f;
            var d = position - target.Position;
            d.y = 0f;
            if (d.magnitude <= reach) Attack(target);
        }
    }

    /// <summary>Where it walks beside its owner: behind and to the left, a packmate to the right.</summary>
    private Vector3 Heel => new Vector3(IsTwin ? 0.9f : -0.9f, 0f, IsTwin ? -1.1f : -0.8f);

    // the enemy its owner swings at in a gate, break or the tower: those set the owner's Target (a transform, through
    // PlayerCombat.AttackEntity), not the island task's target that CombatTarget reads, so until 2026-12-18 pets only
    // fought on islands and stood at heel everywhere else, with their skills never used (Spade, mikdawg on Discord)
    private Transform swungAt;
    private EnemyController swungAtEnemy;

    private EnemyController FightTarget()
    {
        if (Owner.Stats.IsDead) return null;
        var e = Owner.CombatTarget as EnemyController;
        if (!e)
        {
            var t = Owner.Target;
            if (t != swungAt)
            {
                swungAt = t;
                swungAtEnemy = t ? t.GetComponent<EnemyController>() : null;
            }
            e = swungAtEnemy;
        }
        if (!e || e.Stats == null || e.Stats.IsDead || e.Removed) return null;
        if ((e.Position - Owner.Position).sqrMagnitude > LeaveFightBeyond * LeaveFightBeyond) return null;
        return e;
    }

    private float Standoff(EnemyController target)
    {
        if (Species.Strike == PetStrike.Bolt) return 5f;
        return Mathf.Max(0.8f, target.GetHitRange() * 0.8f + Height * 0.4f);
    }

    private void Walk(Vector3 goal, float slack, EnemyController facing)
    {
        var dt = Mathf.Max(Time.deltaTime, 0.0001f);
        // far from where it should be and from its owner (the owner warped to another floor or island): it comes along.
        // Measured from the goal alone, a ranged owner's target (15 m off) put the goal past it and snapped the pet back
        // to heel every frame.
        if (!placed || ((goal - position).sqrMagnitude > SnapDistance * SnapDistance && (Owner.Position - position).sqrMagnitude > SnapDistance * SnapDistance))
        {
            position = Owner.transform.TransformPoint(Heel);
            rotation = Owner.transform.rotation;
            groundY = Owner.Position.y;
            placed = true;
            speed = 0f;
        }

        var to = goal - position;
        to.y = 0f;
        var distance = to.magnitude;
        var wanted = distance <= slack ? 0f : RunSpeed * (distance > 3f ? 1.6f : 1f);
        speed = Mathf.MoveTowards(speed, wanted, 14f * dt);
        if (distance > 0.001f) position += to / distance * Mathf.Min(distance, speed * dt);

        if (Time.time >= nextGround)
        {
            nextGround = Time.time + 0.25f;
            groundY = PetGround.Find(position + Vector3.up * 3f, 8f, out var y) ? y : Owner.Position.y;
        }
        position.y = Mathf.Lerp(position.y, groundY, 10f * dt);

        var look = facing ? facing.Position - position : speed > 0.3f ? to : Owner.Position - position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.0001f) rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(look), 480f * dt);
        transform.SetPositionAndRotation(position, rotation);

        clips?.Play(speed > 0.3f ? PetClipPlayer.Kind.Move : PetClipPlayer.Kind.Idle);
        Bob(dt);
    }

    private float bobPhase;

    /// <summary>
    ///     A model with no walk of its own (the Gingerbread Man is one rigid piece) hops along while it moves, so it never
    ///     slides over the ground; one with a walk clip is left to it.
    /// </summary>
    private void Bob(float dt)
    {
        if (model == null || !model.Root || (clips != null && clips.Has(PetClipPlayer.Kind.Move))) return;
        var root = model.Root.transform;
        var y = 0f;
        if (speed > 0.3f)
        {
            bobPhase += dt * Mathf.Lerp(9f, 14f, Mathf.Clamp01(speed / (RunSpeed * 1.6f)));
            y = Mathf.Abs(Mathf.Sin(bobPhase)) * Mathf.Clamp(Height * 0.12f, 0.03f, 0.15f);
        }
        else
        {
            bobPhase = 0f;
        }
        var p = root.localPosition;
        p.y = Mathf.Lerp(p.y, y, Mathf.Min(1f, 20f * dt));
        root.localPosition = p;
    }

    private void Regenerate()
    {
        if (Time.time < nextRegen || Health >= MaxHealth) return;
        nextRegen = Time.time + 1f;
        if (Time.time - lastFight < 5f) return;
        Health = Mathf.Min(MaxHealth, Health + Mathf.Max(1, MaxHealth / 20));
    }

    // ---------------------------------------------------------------- attacking

    private float AttackInterval()
    {
        var faster = Time.time < frenzyUntil ? frenzyAmount : 0f;
        // Shared Mending: what quickens its owner (Rapid Fire, a Howl) quickens it too
        var shared = bondShared && Owner ? Mathf.Max(1f, CombatEffects.AttackSpeedFactor(Owner)) : 1f;
        return (float)Species.Stats.AttackInterval / ((1f + faster) * shared);
    }

    // level sync on a tower part or in a gate (docs/tower-design.md): a pet fights at most at its owner's synced level, as the owner does
    private int syncedTo;
    // (it took the part's step for a level until 2026-11-30: a level 40 pet fought at level 5 on part 5)
    private int SyncLevel() => Owner ? Mathf.Max(0, CombatRules.SyncLevelOf(Owner)) : 0;
    private int EffectiveLevel(int synced) => synced > 0 ? Mathf.Clamp(Data.Level, 1, synced) : Mathf.Max(1, Data.Level);

    private void Attack(EnemyController target)
    {
        var synced = SyncLevel();
        if (synced != syncedTo) Refresh(Data);
        nextAttack = Time.time + AttackInterval();
        if (Time.time >= skillPauseUntil && UseSkill(target)) return;
        Play(target, () => Hit(target, 1, null));
    }

    /// <summary>Plays the species' strike at the target; <paramref name="hit"/> runs at the moment it lands.</summary>
    private void Play(EnemyController target, System.Action hit)
    {
        moveTarget = target;
        moveHit = hit;
        moveStarted = Time.time;
        if (!Shown)
        {
            // unseen: the blow lands at once, no leap or bolt to watch
            RunHit();
            return;
        }
        switch (Species.Strike)
        {
            case PetStrike.Bite:
                // the model's own attack clip, the hit a little before its middle
                if (clips != null && clips.PlayOnce(PetClipPlayer.Kind.Attack, PetClipPlayer.Kind.Idle))
                {
                    move = Move.BiteWait;
                    moveLength = Mathf.Min(0.5f, clips.Length(PetClipPlayer.Kind.Attack) * 0.4f);
                }
                else
                {
                    // no clip after all: pounce
                    move = Move.Windup;
                    moveLength = 0.12f;
                }
                break;
            case PetStrike.Pounce:
                move = Move.Windup;
                moveLength = 0.12f;
                break;
            default:
                move = Move.Hop;
                moveLength = 0.28f;
                clips?.PlayOnce(PetClipPlayer.Kind.Attack, PetClipPlayer.Kind.Idle);
                var from = position + Vector3.up * Height * 0.7f + rotation * Vector3.forward * 0.2f;
                var h = moveHit;
                moveHit = null;
                PetFx.Bolt(from, target.transform, Vector3.up * Mathf.Max(0.5f, target.HealthBarOffset * 0.5f), PetFx.ElementColor(Species.Element), Mathf.Clamp(Height * 0.25f, 0.12f, 0.35f), h);
                break;
        }
    }

    private void Strike()
    {
        var dt = Time.deltaTime;
        var t = moveLength > 0 ? Mathf.Clamp01((Time.time - moveStarted) / moveLength) : 1f;
        var root = model != null && model.Root ? model.Root.transform : null;
        switch (move)
        {
            case Move.Windup:
                if (root) root.localScale = new Vector3(baseScale.x * 1.08f, baseScale.y * 0.82f, baseScale.z * 1.08f);
                if (t >= 1f)
                {
                    move = Move.Leap;
                    moveStarted = Time.time;
                    moveLength = 0.22f;
                    moveFrom = position;
                    var tp = moveTarget ? moveTarget.Position : position + rotation * Vector3.forward;
                    var dir = tp - position;
                    dir.y = 0f;
                    var reach = moveTarget ? Mathf.Max(0.5f, moveTarget.GetHitRange() * 0.6f + Height * 0.2f) : 0.5f;
                    moveTo = tp - (dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward) * reach;
                    moveTo.y = position.y;
                    clips?.Play(PetClipPlayer.Kind.Move, 0.05f, true);
                    if (root) root.localScale = new Vector3(baseScale.x * 0.92f, baseScale.y * 1.12f, baseScale.z * 0.92f);
                }
                break;
            case Move.Leap:
                {
                    var p = Vector3.Lerp(moveFrom, moveTo, t);
                    p.y += Mathf.Sin(t * Mathf.PI) * Mathf.Max(0.3f, Height * 0.6f);
                    transform.position = p;
                    if (t >= 1f)
                    {
                        position = moveTo;
                        RunHit();
                        move = Move.Land;
                        moveStarted = Time.time;
                        moveLength = 0.12f;
                        if (root) root.localScale = new Vector3(baseScale.x * 1.2f, baseScale.y * 0.7f, baseScale.z * 1.2f);
                    }
                    break;
                }
            case Move.Land:
                if (root) root.localScale = Vector3.Lerp(new Vector3(baseScale.x * 1.2f, baseScale.y * 0.7f, baseScale.z * 1.2f), baseScale, t);
                if (t >= 1f)
                {
                    move = Move.Back;
                    moveStarted = Time.time;
                    moveLength = 0.25f;
                    moveFrom = position;
                    var back = moveTarget ? position - moveTarget.Position : -(rotation * Vector3.forward);
                    back.y = 0f;
                    moveTo = position + (back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.back) * 0.6f;
                }
                break;
            case Move.Back:
                {
                    var p = Vector3.Lerp(moveFrom, moveTo, t);
                    p.y += Mathf.Sin(t * Mathf.PI) * 0.15f;
                    transform.position = p;
                    if (t >= 1f) { position = moveTo; End(); }
                    break;
                }
            case Move.BiteWait:
                if (t >= 1f) { RunHit(); End(); }
                break;
            case Move.Hop:
                {
                    var p = position;
                    p.y += Mathf.Sin(t * Mathf.PI) * Mathf.Max(0.12f, Height * 0.25f);
                    transform.position = p;
                    if (t >= 1f) { transform.position = position; End(); }
                    break;
                }
        }
        if (moveTarget)
        {
            var look = moveTarget.Position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.0001f) { rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(look), 720f * dt); transform.rotation = rotation; }
        }
    }

    private void RunHit()
    {
        var h = moveHit;
        moveHit = null;
        try { h?.Invoke(); } catch (System.Exception exc) { Shinobytes.Debug.LogError("Battle pet hit: " + exc); }
    }

    private static bool IsBoss(EnemyController e) => e && (e.IsRaidBoss || e.IsDungeonBoss || (e.CombatDefinition != null && e.CombatDefinition.IsBoss));

    private void End()
    {
        move = Move.None;
        if (model != null && model.Root) model.Root.transform.localScale = baseScale;
    }

    /// <summary>One blow on an enemy, worked out from the pet's sheet, landing as its owner's.</summary>
    private void Hit(EnemyController e, double multiplier, Element? element, double armorIgnored = 0)
    {
        if (!e || e.Stats == null || e.Stats.IsDead || !Owner) return;
        var defender = CombatRules.Sheet(e);
        if (defender == null) return;
        var result = CombatMath.Attack(sheet, Species.Stats.Style, defender, random, new AttackOptions { Multiplier = multiplier * Power, Element = element, ArmorIgnored = armorIgnored });
        CombatRules.BlowLanded?.Invoke(Owner, e, result, defender);
        Owner.SessionStats.AddDamageDealt(result.Total);
        if (e.TakeDamageFromPet(this, result.Total)) Owner.Combat.Defeated(e);
    }

    // ---------------------------------------------------------------- skills

    private bool UseSkill(EnemyController target)
    {
        var slots = (Data.Slots ?? "").Split(',');
        // as many slots as its owner's Taming, its stage and Trick Training give (a slot taken back by a respec is
        // not used, whatever the pet still has in it)
        var allowed = BattlePets.SkillSlots(Owner.Stats?.Taming != null ? (int)Owner.Stats.Taming.Level : 1, Data.Stage) + bondSlots;
        for (var slot = 0; slot < slots.Length && slot < allowed; ++slot)
        {
            var id = slots[slot];
            var skill = BattlePets.GetSkill(id);
            if (skill == null || !skill.IsActive) continue;
            // a packmate guards nobody: no taunts from it
            if (IsTwin && System.Array.Exists(skill.Active.Effects, e => e.Kind == SkillEffectKind.Taunt)) continue;
            if (readyAt.TryGetValue(skill.Id, out var ready) && Time.time < ready) continue;
            var active = skill.Active;
            if (!Fits(active, target)) continue;
            Resolve(active, target);
            if (targets.Count == 0) continue;

            readyAt[skill.Id] = Time.time + (float)active.Cooldown;
            skillPauseUntil = Time.time + 1.5f;
            ShowText(skill.Name);
            Cast(skill, active, target);
            return true;
        }
        return false;
    }

    private static float Share(IAttackable f)
    {
        var s = f?.GetStats();
        return s == null || s.Health.MaxValue <= 0 ? 1f : (float)s.Health.CurrentValue / s.Health.MaxValue;
    }

    private bool Fits(ActiveSkill active, EnemyController target)
    {
        var radius = active.Radius > 0 ? (float)active.Radius : 6f;
        switch (active.Use)
        {
            case SkillUse.InFight: return target;
            case SkillUse.OnBoss: return target && IsBoss(target);
            case SkillUse.TargetLow: return target && Share(target) < 0.2f;
            case SkillUse.SelfHurt: return MaxHealth > 0 && Health < MaxHealth / 2;
            case SkillUse.EnemiesNear: return target && CountEnemies(target.Position, Mathf.Max(radius, 4f)) >= 2;
            case SkillUse.AllyHurt:
                foreach (var ally in Allies(radius)) if (Share(ally) < 0.6f) return true;
                return false;
            case SkillUse.AllyHarmed:
                foreach (var ally in Allies(radius)) if (CombatEffects.HasHarmful(ally)) return true;
                return false;
            case SkillUse.EnemyOnAlly:
                foreach (var e in EnemyController.Active)
                    if (Near(e, position, radius) && e.TargetPlayer == Owner && e.TargetPet != this) return true;
                return false;
            default: return false;
        }
    }

    private bool Near(EnemyController e, Vector3 center, float radius) =>
        e && e.Stats != null && !e.Stats.IsDead && e.Island == Owner.Island && (e.Position - center).sqrMagnitude <= radius * radius;

    private int CountEnemies(Vector3 center, float radius)
    {
        var n = 0;
        foreach (var e in EnemyController.Active) if (Near(e, center, radius)) n++;
        return n;
    }

    private IEnumerable<PlayerController> Allies(float radius)
    {
        yield return Owner;
        var game = Owner.GameManager;
        if (!game || game.Players == null) yield break;
        foreach (var p in game.Players.GetAllPlayers())
        {
            if (!p || p == Owner || p.Stats == null || p.Stats.IsDead || p.Island != Owner.Island) continue;
            if ((p.Position - position).sqrMagnitude > radius * radius) continue;
            yield return p;
        }
    }

    private void Resolve(ActiveSkill active, EnemyController target)
    {
        targets.Clear();
        var radius = active.Radius > 0 ? (float)active.Radius : 6f;
        var max = Mathf.Max(1, active.MaxTargets);
        switch (active.Targeting)
        {
            case SkillTargeting.Self:
                targets.Add(Owner); // a stand in: Self effects are the pet's own (Cast)
                break;
            case SkillTargeting.Target:
                if (target) targets.Add(target);
                break;
            case SkillTargeting.LowestAlly:
                {
                    PlayerController lowest = null;
                    var least = 2f;
                    foreach (var ally in Allies(radius))
                    {
                        var share = Share(ally);
                        if (active.Use == SkillUse.AllyHarmed ? CombatEffects.HasHarmful(ally) && share < least : share < least) { least = share; lowest = ally; }
                    }
                    if (lowest) targets.Add(lowest);
                    break;
                }
            case SkillTargeting.Allies:
                foreach (var ally in Allies(radius)) { if (targets.Count >= max) break; targets.Add(ally); }
                break;
            case SkillTargeting.Cone:
            case SkillTargeting.Around:
                if (target) targets.Add(target);
                foreach (var e in EnemyController.Active)
                {
                    if (targets.Count >= max) break;
                    if (Near(e, active.Targeting == SkillTargeting.Around ? position : (target ? target.Position : position), radius) && !targets.Contains(e)) targets.Add(e);
                }
                break;
            case SkillTargeting.AroundTarget:
            case SkillTargeting.Chain:
            case SkillTargeting.FarthestEnemy:
                if (!target) break;
                targets.Add(target);
                foreach (var e in EnemyController.Active)
                {
                    if (targets.Count >= max) break;
                    if (Near(e, target.Position, radius) && !targets.Contains(e)) targets.Add(e);
                }
                break;
        }
    }

    private void Cast(PetSkill skill, ActiveSkill active, EnemyController target)
    {
        var self = active.Targeting == SkillTargeting.Self;
        var toAllies = active.Targeting == SkillTargeting.Allies || active.Targeting == SkillTargeting.LowestAlly;
        var color = toAllies ? PetFx.HealColor : PetFx.ElementColor(Species.Element);
        var hasDamage = false;
        foreach (var e in active.Effects) if (e.Kind == SkillEffectKind.Damage) hasDamage = true;

        if (self || toAllies || !hasDamage)
        {
            PetFx.Ring(self || toAllies ? position : (target ? target.Position : position), active.Radius > 0 ? (float)active.Radius * 0.6f : 1.5f, color);
            clips?.PlayOnce(PetClipPlayer.Kind.Attack, PetClipPlayer.Kind.Idle);
            Apply(active, self);
        }
        else
        {
            // damage: the strike carries it, so it lands with the pounce, the bite or the bolt
            var list = new List<IAttackable>(targets);
            Play(target, () => { targets.Clear(); targets.AddRange(list); Apply(active, false); });
            if (active.Targeting == SkillTargeting.Cone || active.Targeting == SkillTargeting.Around) PetFx.Ring(target ? target.Position : position, 2f, color);
        }
    }

    private void Apply(ActiveSkill active, bool self)
    {
        foreach (var effect in active.Effects)
        {
            var seconds = (float)effect.Seconds;
            if (self)
            {
                switch (effect.Kind)
                {
                    case SkillEffectKind.DamageTaken: hardenUntil = Time.time + seconds; hardenAmount = (float)effect.Amount; break;
                    case SkillEffectKind.AttackSpeed: frenzyUntil = Time.time + seconds; frenzyAmount = (float)effect.Amount; break;
                    case SkillEffectKind.HealPercent: Health = Mathf.Min(MaxHealth, Health + Mathf.RoundToInt(MaxHealth * (float)effect.Amount)); break;
                }
                continue;
            }
            foreach (var t in targets)
            {
                if (t == null || (t is Object o && !o)) continue;
                switch (effect.Kind)
                {
                    case SkillEffectKind.Damage:
                        if (t is EnemyController de) for (var i = 0; i < Mathf.Max(1, effect.Hits); ++i) Hit(de, effect.Amount, effect.Element, effect.ArmorIgnored);
                        break;
                    case SkillEffectKind.DamageOverTime:
                        CombatEffects.AddDamageOverTime(Owner, t, effect.Element, TypicalHit() * effect.Amount, seconds);
                        break;
                    case SkillEffectKind.Heal:
                        { var amount = HealAmount(effect.Amount); if (t.Heal(amount)) Owner.Combat.CountHealing(amount); HealingThreat(t, amount); }
                        break;
                    case SkillEffectKind.HealOverTime:
                        CombatEffects.AddHealOverTime(Owner, t, HealAmount(effect.Amount), seconds);
                        break;
                    case SkillEffectKind.HealPercent:
                        {
                            var s = t.GetStats();
                            if (s == null) break;
                            var amount = Mathf.RoundToInt((float)(s.Health.MaxValue * effect.Amount));
                            if (t.Heal(amount)) Owner.Combat.CountHealing(amount);
                        }
                        break;
                    case SkillEffectKind.Shield:
                        if (t is PlayerController shielded) shielded.AddShield(HealAmount(effect.Amount), seconds);
                        break;
                    case SkillEffectKind.DamageTaken:
                        CombatEffects.AddModifier(t, CombatEffects.ModifierKind.DamageTaken, effect.Amount, seconds);
                        break;
                    case SkillEffectKind.DamageDealt:
                        CombatEffects.AddModifier(t, CombatEffects.ModifierKind.DamageDealt, effect.Amount, seconds);
                        break;
                    case SkillEffectKind.AttackSpeed:
                        // Winter's Breath slows a boss less (SkillEffect.BossAmount)
                        CombatEffects.AddModifier(t, CombatEffects.ModifierKind.AttackSpeed, effect.AmountOn(t is EnemyController be && IsBoss(be)), seconds);
                        break;
                    case SkillEffectKind.Taunt:
                        // a pet's taunt: the enemies on its owner turn on it for the time (a drawn pet), and it takes
                        // every blow still aimed at its owner (its guard, also when unseen)
                        guardUntil = Mathf.Max(guardUntil, Time.time + seconds);
                        if (t is EnemyController taunted) taunted.TauntByPet(this, seconds);
                        break;
                    case SkillEffectKind.Stun:
                        CombatEffects.CrowdControl(Owner, t, StatusEffectKind.Stun, seconds);
                        break;
                    case SkillEffectKind.Freeze:
                        CombatEffects.CrowdControl(Owner, t, StatusEffectKind.Freeze, seconds);
                        break;
                    case SkillEffectKind.Root:
                        CombatEffects.CrowdControl(Owner, t, StatusEffectKind.Root, seconds);
                        break;
                    case SkillEffectKind.Cleanse:
                        CombatEffects.Cleanse(t);
                        break;
                    case SkillEffectKind.CrowdControlImmunity:
                        CombatEffects.ImmuneToCrowdControl(t, seconds);
                        break;
                }
            }
        }
    }

    private double TypicalHit()
    {
        var s = sheet.Style(Species.Stats.Style);
        return CombatMath.MaxHit(s.DamageLevel, s.EffectivePower) * 0.7 * sheet.DamageMultiplier * Power;
    }

    private int HealAmount(double multiplier) => Mathf.Max(1, CombatMath.Heal(sheet, random, multiplier * bondPower * (IsTwin ? TwinStrength : 1f)).Amount);

    // ---------------------------------------------------------------- its owner's commands (Beastmaster's actives)

    /// <summary>
    ///     One effect of an active its owner used on it (CombatSkillRunner, SkillTargeting.Pet): damage is its own blow
    ///     on the owner's target, a heal gets it back up when it is knocked out, the rest is a buff for a while.
    /// </summary>
    public void Command(SkillEffect effect, EnemyController target)
    {
        if (effect == null) return;
        var seconds = (float)effect.Seconds;
        switch (effect.Kind)
        {
            case SkillEffectKind.Damage:
                if (KnockedOut || !target || target.Stats == null || target.Stats.IsDead) return;
                // with its strike when it is free and shown, at once when it is in the middle of one
                if (move == Move.None && placed) Play(target, () => Hit(target, effect.Amount, effect.Element, effect.ArmorIgnored));
                else Hit(target, effect.Amount, effect.Element, effect.ArmorIgnored);
                nextAttack = Mathf.Max(nextAttack, Time.time + 0.6f);
                break;
            case SkillEffectKind.HealPercent:
                {
                    var amount = Mathf.Max(1, Mathf.RoundToInt(MaxHealth * (float)effect.Amount));
                    if (KnockedOut)
                    {
                        GetUp();
                        Health = Mathf.Min(MaxHealth, amount);
                    }
                    else Health = Mathf.Min(MaxHealth, Health + amount);
                    if (Shown && placed) PetFx.Ring(position, Mathf.Max(0.6f, Height), PetFx.HealColor);
                    break;
                }
            case SkillEffectKind.AttackSpeed:
                frenzyUntil = Mathf.Max(frenzyUntil, Time.time + seconds);
                frenzyAmount = Mathf.Max(Time.time < frenzyUntil ? frenzyAmount : 0f, (float)effect.Amount);
                if (Shown && placed) PetFx.Ring(position, Mathf.Max(0.6f, Height), PetFx.ElementColor(Species.Element));
                break;
            case SkillEffectKind.DamageDealt:
                commandDamageUntil = Time.time + seconds;
                commandDamage = (float)effect.Amount;
                break;
            case SkillEffectKind.DamageTaken:
                hardenUntil = Time.time + seconds;
                hardenAmount = (float)effect.Amount;
                break;
        }
    }

    /// <summary>Shared Mending: its owner was healed by this share of the owner's health, and so is the pet.</summary>
    public void HealShare(float share)
    {
        if (!bondShared || KnockedOut || share <= 0f || Health >= MaxHealth) return;
        Health = Mathf.Min(MaxHealth, Health + Mathf.Max(1, Mathf.RoundToInt(MaxHealth * Mathf.Min(1f, share))));
    }

    /// <summary>For tests and the details window: what its owner's skill tree gives it now.</summary>
    /// <summary>What its owner's tree and gear add to its blows and heals (1 is nothing), for the details window.</summary>
    public float BondPower => bondPower;

    /// <summary>How long a knockout keeps it down, in seconds, after its owner's tree and gear.</summary>
    public float KnockoutTime => (float)BattlePets.KnockoutSeconds * (1f - bondRecovery);

    public string BondText => "power x" + Power.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ", up after " + ((float)BattlePets.KnockoutSeconds * (1f - bondRecovery)).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
        + " s, guard +" + bondGuard.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ", slots +" + bondSlots + (bondShared ? ", shared mending" : "") + (IsTwin ? ", packmate" : "");

    /// <summary>Enemies fighting the one it healed take note of the pet: half the heal, shared, as a player healer's.</summary>
    private void HealingThreat(IAttackable healed, int amount)
    {
        if (!CombatRules.Enabled || amount <= 0 || !(healed is PlayerController p) || !p) return;
        var fighting = new List<EnemyController>();
        foreach (var e in EnemyController.Active) if (e && e.TargetPlayer == p && !e.Stats.IsDead) fighting.Add(e);
        if (fighting.Count == 0) return;
        var share = ThreatTable<Object>.HealingThreat(amount, fighting.Count);
        foreach (var e in fighting) e.AddPetHealingThreat(this, share);
    }

    // ---------------------------------------------------------------- taking blows for its owner

    /// <summary>The share of a blow on its owner this pet takes: a tank takes half, all while it guards; others none.</summary>
    public float GuardShare()
    {
        if (IsTwin || KnockedOut || Species.Role != PetRole.Tank || !placed) return 0f;
        if ((position - Owner.Position).sqrMagnitude > 8f * 8f) return 0f;
        // half, and Guardian's Oath's share on top (never all of them without a guard)
        return Time.time < guardUntil ? 1f : Mathf.Min(0.9f, 0.5f + bondGuard);
    }

    /// <summary>
    ///     Its share of a blow meant for its owner (worked out against the owner): its own armour takes its cut, and the
    ///     pet takes what is left. Until 2026-11-21 it took the cut instead of what was left (the "1 -" was missing):
    ///     a level 30 tank took 7% of its share where it should take 93%, and tank pets were almost never knocked out
    ///     while halving every blow on their owner. A tank's armour grows with its level (1.4 a level, more with each
    ///     evolution), so it takes 93% of its share at level 30, 78% at 100, 54% at 300 and 26% at 999, on a health
    ///     pool that grows too: at its owner's level a tank pet still outlasts its owner.
    /// </summary>
    public void TakeHit(int damage)
    {
        if (KnockedOut || damage <= 0) return;
        TakeBlow(Mathf.Max(0, Mathf.RoundToInt(damage * (1f - (float)CombatMath.ArmorReduction(sheet.Armor)))));
    }

    /// <summary>An enemy's blow on the pet itself, worked out against its sheet (armour already counted).</summary>
    public void TakeBlow(int damage)
    {
        if (KnockedOut || damage <= 0) return;
        if (Time.time < hardenUntil) damage = Mathf.Max(0, Mathf.RoundToInt(damage * (1f + hardenAmount)));
        // Shared Mending: what makes its owner take less (Shield Wall, a Rally) does the same for it
        if (bondShared && Owner)
        {
            var owners = CombatRules.Sheet(Owner);
            if (owners != null && owners.DamageTakenMultiplier < 1) damage = Mathf.Max(0, Mathf.RoundToInt(damage * (float)owners.DamageTakenMultiplier));
        }
        lastFight = Time.time;
        Health -= damage;
        if (GraphicsToggler.GraphicsEnabled)
        {
            if (!counters) counters = FindAnyObjectByType<DamageCounterManager>(FindObjectsInactive.Include);
            if (counters) counters.Add(transform, damage);
        }
        if (Health <= 0) KnockOut();
        else if (clips != null && move == Move.None) clips.PlayOnce(PetClipPlayer.Kind.Hit, PetClipPlayer.Kind.Idle);
    }

    private void KnockOut()
    {
        if (SafeNow) { Health = 1; return; } // Trailblazer: never knocked out while its owner gathers
        Health = 0;
        knockedUntil = Time.time + (float)BattlePets.KnockoutSeconds * (1f - bondRecovery); // sooner with Back on Its Feet
        move = Move.None;
        End();
        if (!IsTwin && Owner) Owner.BattlePets.PetStateChanged();
        if (clips == null || !clips.Hold(PetClipPlayer.Kind.Down))
        {
            // no clip for it: it lies on its side
            if (model != null && model.Root) model.Root.transform.localRotation = Quaternion.Euler(0f, 0f, 80f);
        }
        ShowText(Localization.MSG_PET_KNOCKED_OUT_SHORT);
    }

    private void Lie()
    {
        // stays where it fell; snaps along if its owner goes far away
        if ((Owner.Position - position).sqrMagnitude > SnapDistance * SnapDistance)
        {
            position = Owner.transform.TransformPoint(new Vector3(-0.9f, 0f, -0.8f));
            transform.position = position;
        }
    }

    private void GetUp()
    {
        knockedUntil = 0f;
        Health = MaxHealth;
        if (model != null && model.Root) model.Root.transform.localRotation = Quaternion.identity;
        clips?.Release(PetClipPlayer.Kind.Idle);
        PetFx.Ring(position, Mathf.Max(0.6f, Height), PetFx.HealColor);
        if (!IsTwin && Owner) Owner.BattlePets.PetStateChanged();
    }

    // ---------------------------------------------------------------- words over it

    public void ShowText(string text)
    {
        if (!GraphicsToggler.GraphicsEnabled || string.IsNullOrEmpty(text)) return;
        if (!floating) floating = FindAnyObjectByType<Shinobytes.UI.FloatingTextView>();
        if (floating) floating.AddText(transform, text);
    }

    private sealed class PetRandom : ICombatRandom
    {
        public double Next() => Random.value * 0.999999;
    }
}
