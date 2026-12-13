using RavenNest.Combat;
using UnityEngine;

/// <summary>
///     Combat v2 in the game (docs/combat-v2-design.md): the shared rules in RavenNest.Combat.dll, fed from what the
///     game already has (skills, equipment and the effect modifiers). GameMath's damage and healing functions come
///     here while <see cref="Enabled"/> is on; with it off they run today's formulas, and the health pool is the
///     Health level again, so the two can be compared in the editor.
/// </summary>
public static class CombatRules
{
    /// <summary>The new combat: the health pool, the new hit chance, armour, crits and the times ten scale.</summary>
    public static bool Enabled = true;

    /// <summary>Health points per Health level: ten with the new combat, one with today's.</summary>
    public static int HealthPerLevel => Enabled ? CombatMath.HealthPerLevel : 1;

    /// <summary>The size of an enemy's health pool for its Health level (with its bonus).</summary>
    public static int MaxHealth(int healthLevel) => Mathf.Max(1, healthLevel * HealthPerLevel);

    /// <summary>
    ///     A player's health per Vitality level (the skill stored as Health): eight with the new combat, the rest from
    ///     armour (CombatMath.HealthPerArmor), one with today's.
    /// </summary>
    public static int PlayerHealthPerLevel => Enabled ? CombatMath.PlayerHealthPerLevel : 1;

    /// <summary>The share of a player's health pool their Vitality level (with its bonus) gives.</summary>
    public static int PlayerMaxHealth(int vitalityLevel) => Mathf.Max(1, vitalityLevel * PlayerHealthPerLevel);

    /// <summary>An enemy's blow on a battle pet, from the two sheets (armour, evasion and crits as for anyone).</summary>
    public static int PetBlow(CombatSheet attacker, AttackStyle style, CombatSheet pet) =>
        attacker == null || pet == null ? 0 : CombatMath.Attack(attacker, style, pet, random).Total;

    /// <summary>The biggest normal hit or heal, on the scale in use (times ten with the new combat).</summary>
    public static int MaxHit(int level, int power) => Enabled ? (int)CombatMath.MaxHit(level, power) : GameMath.MaxHit(level, power);

    private sealed class UnityRandom : ICombatRandom
    {
        public double Next()
        {
            var value = Random.value;
            return value >= 1f ? 0.999999 : value;
        }
    }

    private static readonly ICombatRandom random = new UnityRandom();

    /// <summary>Swing times are divided by this: 1 plus the ATTACK_SPEED gear stat (at most twice as fast), 1 with the old rules.</summary>
    public static float AttackSpeed(IAttackable fighter)
    {
        var eq = Enabled ? fighter?.GetEquipmentStats() : null;
        if (eq == null) return 1f;
        var speed = 1 + eq.Gear(GearStat.AttackSpeed);
        // Flowing Steel: faster with every hit in a row on one target
        var combo = eq.Gear(GearStat.ComboSpeed);
        if (combo > 0 && PathOf != null)
        {
            var state = PathOf(fighter);
            PathRules.Rest(state, Time.time);
            speed += PathRules.ComboSpeed(state, combo);
        }
        return Mathf.Clamp((float)speed, 0.2f, (float)CombatMath.MaxAttackSpeed);
    }

    /// <summary>
    ///     A fighter's capstone path memory (its target, hits in a row, the count to the next Aftershock), or null for
    ///     one whose build has nothing to remember (the game's CombatPaths sets it; docs/capstone-paths-design.md).
    /// </summary>
    public static System.Func<IAttackable, PathState> PathOf;

    /// <summary>A blow whose path set something off (a first hit, Aftershock's burst, Volley's second arrow): CombatPaths carries it out.</summary>
    public static System.Action<IAttackable, IAttackable, AttackStyle, AttackResult, PathBlow> PathBlowLanded;

    /// <summary>A player's blow before it is worked out: what a worn Legendary changes about it (Thunder Shot's blast; the game's CombatLegendary sets it).</summary>
    public static System.Func<IAttackable, AttackStyle, AttackOptions, bool, AttackOptions> LegendaryBefore;

    /// <summary>A player's blow after it is worked out: what a worn Legendary sets off (Dread, Bat Swarm, Iron Aegis, Thunder Shot).</summary>
    public static System.Action<IAttackable, IAttackable, AttackStyle, AttackResult, bool> LegendaryBlowLanded;

    /// <summary>A blow that was worked out against a player: what its awake bonds answer with (the game's CombatBonds sets it).</summary>
    public static System.Action<IAttackable, IAttackable, AttackStyle, AttackResult> PlayerStruck;

    // a blow worked out by the new rules, with what the attacker's capstone path changes about it before and sets off after
    private static AttackResult Resolve(IAttackable attacker, IAttackable defender, AttackStyle style, CombatSheet attackerSheet, CombatSheet defenderSheet, AttackOptions options, bool basic)
    {
        if (LegendaryBefore != null && !attacker.IsEnemy) options = LegendaryBefore(attacker, style, options, basic);
        var state = PathOf != null && !attacker.IsEnemy ? PathOf(attacker) : null;
        if (state != null)
        {
            if (basic) PathRules.Rest(state, Time.time);
            options = PathRules.Before(state, attackerSheet, defender, options, basic, Time.time);
        }
        var result = CombatMath.Attack(attackerSheet, style, defenderSheet, random, options);
        var blow = state != null ? PathRules.After(state, attackerSheet, style, defender, result, basic, Time.time) : default;
        // Retribution: a player who blocked answers with its next hit
        if (result.Blocked && PathOf != null && !defender.IsEnemy && defenderSheet.BlockRetort > 0) PathRules.Blocked(PathOf(defender), defenderSheet);
        BlowLanded?.Invoke(attacker, defender, result, defenderSheet); // burn, chill, shock, poison (CombatEffects)
        if (blow.First || blow.Retorted || blow.Splash > 0 || blow.Second > 0) PathBlowLanded?.Invoke(attacker, defender, style, result, blow);
        if (!attacker.IsEnemy) LegendaryBlowLanded?.Invoke(attacker, defender, style, result, basic);
        if (!defender.IsEnemy && attacker.IsEnemy) PlayerStruck?.Invoke(attacker, defender, style, result);
        return result;
    }

    /// <summary>Heal and spell times are divided by this: 1 plus the CAST_SPEED stat (Quick Hands), 1 with the old rules.</summary>
    public static float CastSpeed(IAttackable fighter)
    {
        var eq = Enabled ? fighter?.GetEquipmentStats() : null;
        return eq == null ? 1f : Mathf.Clamp((float)(1 + eq.Gear(GearStat.CastSpeed)), 0.2f, (float)CombatMath.MaxAttackSpeed);
    }

    /// <summary>
    ///     Level sync (the tower, docs/tower-design.md section 12): the floor a fighter is synced to, or 0. On a floor a
    ///     player's skill levels, health pool and gear count only up to the floor's sync level (TowerManager sets it).
    /// </summary>
    public static System.Func<IAttackable, int> SyncFloor;

    /// <summary>
    ///     Level sync in a gate (docs/tower-worlds-proposal.md section 16): the level a fighter counts at there, or 0. Set
    ///     by the dungeon (DungeonHandler.SyncLevel); the tower's <see cref="SyncFloor"/> comes first.
    /// </summary>
    public static System.Func<IAttackable, int> SyncGateLevel;

    /// <summary>The level a fighter counts at where it is (a tower part or a gate), or 0 where nothing is synced.</summary>
    public static int SyncLevelOf(IAttackable fighter)
    {
        if (fighter == null) return 0;
        var floor = SyncFloor != null ? SyncFloor(fighter) : 0;
        if (floor > 0) return Tower.SyncLevel(floor);
        return SyncGateLevel != null ? SyncGateLevel(fighter) : 0;
    }

    /// <summary>Timed changes to a fighter's sheet (skills' buffs and debuffs; the game's CombatEffects sets it).</summary>
    public static System.Action<IAttackable, CombatSheet> SheetModifiers;

    /// <summary>
    ///     Threat is multiplied by this: 1 plus the THREAT gear stat, never under CombatMath.MinThreatMultiplier (daggers,
    ///     the Rogue line and Gentle Presence together leave half, docs/daggers-design.md), 1 with the old rules.
    /// </summary>
    public static float ThreatBonus(IAttackable fighter)
    {
        var eq = Enabled ? fighter?.GetEquipmentStats() : null;
        return eq == null ? 1f : (float)CombatMath.ThreatMultiplier(eq.Gear(GearStat.Threat));
    }

    /// <summary>Every blow worked out by the new rules, for the status effects (the game's CombatEffects sets it).</summary>
    public static System.Action<IAttackable, IAttackable, AttackResult, CombatSheet> BlowLanded;

    public static float Melee(IAttackable attacker, IAttackable defender) => Blow(attacker, defender, AttackStyle.Melee);
    public static float Ranged(IAttackable attacker, IAttackable defender) => Blow(attacker, defender, AttackStyle.Ranged);
    public static float Magic(IAttackable attacker, IAttackable defender) => Blow(attacker, defender, AttackStyle.Magic);

    public static float Heal(IAttackable healer)
    {
        var sheet = Sheet(healer);
        return sheet == null ? 0 : CombatMath.Heal(sheet, random).Amount;
    }

    /// <summary>
    ///     A skill's blow (combat v2's skill trees): the new rules with the skill's options (multiplier, element, armour
    ///     ignored), its effects reported like a basic blow's. Null with the old rules or without sheets.
    /// </summary>
    public static AttackResult Strike(IAttackable attacker, IAttackable defender, AttackStyle style, AttackOptions options)
    {
        if (!Enabled || attacker == null || defender == null) return null;
        var attackerSheet = Sheet(attacker);
        var defenderSheet = Sheet(defender);
        if (attackerSheet == null || defenderSheet == null) return null;
        return Resolve(attacker, defender, style, attackerSheet, defenderSheet, options, false);
    }

    /// <summary>A skill's heal: the healer's basic heal times <paramref name="multiplier"/>.</summary>
    public static int SkillHeal(IAttackable healer, double multiplier)
    {
        var sheet = Enabled ? Sheet(healer) : null;
        return sheet == null ? 0 : CombatMath.Heal(sheet, random, multiplier).Amount;
    }

    /// <summary>A rough basic hit of a style (70% of the max hit), for damage over time from skills.</summary>
    public static double TypicalHit(IAttackable attacker, AttackStyle style)
    {
        var sheet = Enabled ? Sheet(attacker) : null;
        if (sheet == null) return 0;
        var s = sheet.Style(style);
        return CombatMath.MaxHit(s.DamageLevel, s.EffectivePower) * 0.7 * sheet.DamageMultiplier;
    }

    private static float Blow(IAttackable attacker, IAttackable defender, AttackStyle style)
    {
        if (attacker == null || defender == null) return 0;
        var attackerSheet = Sheet(attacker);
        var defenderSheet = Sheet(defender);
        if (attackerSheet == null || defenderSheet == null) return 0;

        // a dodge (from food and potions) still comes first, as it does today
        var defenderModifiers = defender.GetModifiers();
        if (defenderModifiers != null && defenderModifiers.DodgeChance > 0 && Random.value <= defenderModifiers.DodgeChance)
            return 0;

        return Resolve(attacker, defender, style, attackerSheet, defenderSheet, AttackOptions.Basic, true).Total;
    }

    /// <summary>
    ///     The sheet for a fighter: the style's skills and gear, with the effect modifiers applied the way their names
    ///     say (a hit chance bonus now raises accuracy; today it did nothing).
    /// </summary>
    public static CombatSheet Sheet(IAttackable fighter)
    {
        var stats = fighter?.GetStats();
        var eq = fighter?.GetEquipmentStats();
        if (stats == null || eq == null) return null;
        var mods = fighter.GetModifiers();

        float Mod(float value) => value <= 0 ? 1f : value;
        var strength = mods != null ? Mod(mods.StrengthMultiplier) : 1f;
        var hitChance = mods != null ? Mod(mods.HitChanceMultiplier) : 1f;

        var sheet = new CombatSheet
        {
            CombatLevel = stats.CombatLevel,
            MaxHealth = stats.Health.MaxValue,
            DefenseLevel = (int)(stats.Defense.MaxLevel * (mods != null ? Mod(mods.DefenseMultiplier) : 1f)),
            Armor = eq.ArmorPower,
            IsPlayer = !fighter.IsEnemy,
            CritChance = CombatMath.BaseCritChance + (mods != null ? mods.CriticalHitChance : 0),
            CritDamage = CombatMath.BaseCritDamage + (mods != null ? mods.CriticalHitDamage : 0), // effects add to the base
        };

        sheet.Melee.DamageLevel = (int)(stats.Strength.MaxLevel * strength);
        sheet.Melee.AimLevel = stats.Attack.MaxLevel;
        sheet.Melee.Power = (int)(eq.WeaponPower * (mods != null ? Mod(mods.AttackPowerMultiplier) : 1f));
        sheet.Melee.Accuracy = (int)(eq.WeaponAim * hitChance);
        // a dual wielder: level sync caps its weapons at what two one-handed weapons give (Tower.CapGear)
        sheet.OffHandShare = eq.OffHandShare;
        sheet.Daggers = eq.Daggers;

        sheet.Ranged.DamageLevel = (int)(stats.Ranged.MaxLevel * strength);
        sheet.Ranged.AimLevel = stats.Ranged.MaxLevel;
        sheet.Ranged.Power = (int)(eq.RangedPower * (mods != null ? Mod(mods.RangedPowerMultiplier) : 1f));
        sheet.Ranged.Accuracy = (int)(eq.RangedAim * hitChance);

        sheet.Magic.DamageLevel = (int)(stats.Magic.MaxLevel * strength);
        sheet.Magic.AimLevel = stats.Magic.MaxLevel;
        sheet.Magic.Power = (int)(eq.MagicPower * (mods != null ? Mod(mods.MagicPowerMultiplier) : 1f));
        sheet.Magic.Accuracy = (int)(eq.MagicAim * hitChance);

        // healing weapons carry magic power today; healing has its own multiplier
        sheet.Healing.DamageLevel = stats.Healing.MaxLevel;
        sheet.Healing.AimLevel = stats.Healing.MaxLevel;
        sheet.Healing.Power = (int)(eq.MagicPower * (mods != null ? Mod(mods.HealingPowerMultiplier) : 1f));

        // the accuracy bonus applies to the skill side as well, so it helps fighters without gear accuracy too
        if (hitChance != 1f)
        {
            sheet.Melee.AimLevel = (int)(sheet.Melee.AimLevel * hitChance);
            sheet.Ranged.AimLevel = (int)(sheet.Ranged.AimLevel * hitChance);
            sheet.Magic.AimLevel = (int)(sheet.Magic.AimLevel * hitChance);
        }

        // gear's element damage, resistances, evasion, crits and healing power (MaxHealth is in the Health pool already)
        if (eq.Extras != null) eq.Extras.ApplyExtras(sheet, null);
        if (eq.WeaponExtras != null)
        {
            for (var s = 0; s < eq.WeaponExtras.Length; ++s)
                eq.WeaponExtras[s]?.ApplyExtras(sheet, (AttackStyle)s);
        }
        sheet.MaxHealth = stats.Health.MaxValue;

        // health left, for execute damage and the low health passives
        sheet.CurrentHealthShare = stats.Health.MaxValue > 0 ? Mathf.Clamp01((float)stats.Health.CurrentValue / stats.Health.MaxValue) : 1f;

        // an enemy's element, resistances and boss flag come from its definition
        if (fighter is IHasEnemyDefinition defined && defined.CombatDefinition != null)
            defined.CombatDefinition.ApplyElement(sheet);

        // level sync on a tower floor: levels, health pool and gear capped at the floor's sync level
        if (SyncFloor != null && !fighter.IsEnemy)
        {
            var synced = SyncFloor(fighter);
            if (synced > 0) Tower.Sync(sheet, synced, Tower.SyncGearHealth(stats.Health.GearHealth, stats.Health.ArmorHealth, Tower.SyncLevel(synced)));
        }

        // level sync in a gate: the same caps at the gate's sync level
        if (SyncGateLevel != null && !fighter.IsEnemy && (SyncFloor == null || SyncFloor(fighter) <= 0))
        {
            var level = SyncGateLevel(fighter);
            if (level > 0)
            {
                sheet.CapLevels(level, Tower.SyncGearHealth(stats.Health.GearHealth, stats.Health.ArmorHealth, level));
                Tower.CapGear(sheet, level);
            }
        }

        SheetModifiers?.Invoke(fighter, sheet); // Shield Wall, Expose Weakness, Disarm, Rally, Rapid Fire

        return sheet;
    }
}
