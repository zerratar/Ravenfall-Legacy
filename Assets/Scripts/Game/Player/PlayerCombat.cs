using System;
using System.Collections.Generic;
using RavenNest.Models;
using UnityEngine;
using Skill = RavenNest.Models.Skill;

/// <summary>
/// Executes attacks and heals for a single player: choosing the attack type, driving the swing
/// timing, and applying damage or healing when the animation lands.
///
/// <para>
/// Split out of PlayerController as a plain class, not a component, for the same reason as
/// PlayerProgression and PlayerHealthRegeneration. See docs/player-component-architecture.md.
/// </para>
///
/// <para>
/// The animation timing values deliberately stayed on PlayerController. They are [SerializeField]
/// and are set on the Player prefab, where healingAnimationTime is 2 while the code default is 3.
/// Moving the fields here would have dropped the prefab value and silently made healing half again
/// as slow for every player. They are read through the owner instead.
/// </para>
///
/// <para>
/// actionTimer and lastTrainedSkill are likewise shared with the task system, and
/// chompTreeAnimationTime with woodcutting. Untangling those is a later pass.
/// </para>
/// </summary>
public class PlayerCombat
{
    private readonly PlayerController owner;

    /// <summary>Timestamp of the last heal, used to rate limit healing. Combat only, so it moved.</summary>
    private float lastHeal;

    public PlayerCombat(PlayerController owner)
    {
        this.owner = owner;
    }

    public bool Attack(PlayerController player)
    {
        if (player == owner)
        {
            Shinobytes.Debug.LogError(player.PlayerName + ", You cant fight yourself :o");
            return false;
        }
        if (player == null || !player)
        {
            return false;
        }

        return AttackEntity(player, true);
    }
    public bool Attack(EnemyController enemy)
    {
        if (enemy == null || !enemy) return false;
        return AttackEntity(enemy);
    }

    public bool Heal(PlayerController target)
    {
        if (target == null || !target) return false;
        return AttackEntity(target);
    }

    private bool AttackEntity(IAttackable target, bool damageOnDraw = false)
    {
        owner.LastExecutedTaskTime = Time.time;
        if (target == null)
        {
            return false;
        }

        if (!owner || owner.isDestroyed)
        {
            return false;
        }
        var targetTransform = target.Transform;
        if (!targetTransform || target.Transform == null)
        {
            return false;
        }

        if (owner.Stats.IsDead)
        {
            return true;
        }

        if (CombatEffects.CannotAct(owner))
        {
            return true; // stunned or frozen
        }

        owner.Target = targetTransform;
        var attackType = GetAttackType();
        owner.InCombat = true;
        owner.HealthRegeneration.ResetTimer();
        owner.ActionTimer = GetAttackAnimationTime(attackType);

        var hitTime = owner.ActionTimer / 2;

        if (owner.TrainingHealing)
        {
            if (Time.time - lastHeal < hitTime)
            {
                return true;
            }

            lastHeal = Time.time;
        }

        owner.Movement.Lock();

        owner.Equipment.ShowWeapon(attackType);

        var weapon = owner.Inventory.GetEquipmentOfCategory(ItemCategory.Weapon);
        var weaponAnim = owner.TrainingHealing ? 6 : owner.TrainingMagic ? 4 : owner.TrainingRanged ? 3 : weapon?.GetAnimation() ?? 0;
        var attackAnimation = owner.TrainingHealing || owner.TrainingMagic || owner.TrainingRanged ? 0 : weapon?.GetAnimationCount() ?? 4;
        // a weapon in each hand swings with both (dual wielding)
        if (attackType == AttackType.Melee && weaponAnim == 1 && owner.Equipment.DualWielding)
        {
            weaponAnim = PlayerAnimationController.DualWieldWeapon;
            attackAnimation = PlayerAnimationController.DualWieldAttacks;
        }

        if (!owner.playerAnimations.IsAttacking() || !owner.LastTrainedSkill.IsCombatSkill())
        {
            owner.LastTrainedSkill = owner.ActiveSkill.IsCombatSkill() ? owner.ActiveSkill : Skill.Attack;
            owner.playerAnimations.StartCombat(weaponAnim, owner.Equipment.HasShield);
            if (!damageOnDraw) return true;
        }

        owner.playerAnimations.Attack(weaponAnim, UnityEngine.Random.Range(0, attackAnimation), owner.Equipment.HasShield);

        owner._transform.LookAt(owner.Target);

        var startTime = Time.time;

        if (owner.TrainingHealing)
        {
            ActionSystem.Run(() => HealTarget(target, hitTime, startTime));
            return true;
            //StartCoroutine(HealTarget(target, hitTime, startTime));
        }

        ActionSystem.Run(() => DamageEnemy(target, hitTime, startTime));
        //StartCoroutine(DamageEnemy(target, hitTime, startTime));
        return true;
    }

    // chilled: slower; ATTACK_SPEED gear: faster
    private float GetAttackAnimationTime(AttackType attackType) => GetBaseAttackAnimationTime(attackType) / CombatEffects.AttackSpeedFactor(owner) / CombatRules.AttackSpeed(owner);

    private float GetBaseAttackAnimationTime(AttackType attackType)
    {
        switch (attackType)
        {
            case AttackType.Healing:
                return owner.HealingAnimationTime / owner.GetModifiers().CastSpeedMultiplier / CombatRules.CastSpeed(owner);
            case AttackType.Ranged:
                return owner.RangeAnimationTime / owner.GetModifiers().AttackSpeedMultiplier;
            case AttackType.Magic:
                return owner.MagicAnimationTime / owner.GetModifiers().CastSpeedMultiplier / CombatRules.CastSpeed(owner);
            default:
                return owner.AttackAnimationTime / owner.GetModifiers().AttackSpeedMultiplier;
        }
    }

    public AttackType GetAttackType()
    {
        if (owner.TrainingHealing) return AttackType.Healing;
        if (owner.TrainingRanged) return AttackType.Ranged;
        if (owner.TrainingMagic) return AttackType.Magic;
        return AttackType.Melee;
    }

    public bool HealTarget(IAttackable target, float hitTime, float startTime)
    {
        owner.LastExecutedTaskTime = Time.time;
        var delta = Time.time - startTime;
        if (delta < hitTime) return false;
        try
        {
            if (target == null || !target.Transform || target.GetStats().IsDead)
                return true;

            // an active from the loadout (Mend, Renew, Barrier...) instead of the basic heal, when one fits (combat v2)
            if (owner.SkillRunner.TryUse(owner.Target ? owner.Target.GetComponent<EnemyController>() : null))
                return true;

            // on the same scale as the heal, so the experience bonus below stays what it was
            var maxHeal = CombatRules.MaxHit(owner.Stats.Healing.MaxLevel, owner.EquipmentStats.BaseMagicPower);
            var heal = CalculateDamage(target);
            // on the hero in a wave run: out of what the hero may be healed a second, whoever heals (WaveRun)
            var run = WaveRun.Current;
            if (run && !run.Finished && target is PlayerController onHero && onHero == run.Hero) heal = run.HealOnHero(owner, heal);
            // a healer with nobody to heal heals itself at full health (FightingTask): that heal earns its experience,
            // but makes no threat and strikes nothing, so a healer on a quiet island pulls no monster to itself
            var idleSelfHeal = target is PlayerController self && self == owner && self.Stats.Health.CurrentValue >= self.Stats.Health.MaxValue;
            if (!target.Heal(heal))
                return true;

            owner.SessionStats.AddHealingDealt(heal);
            if (target is PlayerController healed)
            {
                HeroHelpers.Healing(owner, healed, heal);
                if (!idleSelfHeal) AddHealingThreat(healed, heal);
                // Warding Light: the heal also shields
                var shieldShare = CombatRules.Enabled ? owner.EquipmentStats.Gear(RavenNest.Combat.GearStat.HealShield) : 0;
                if (shieldShare > 0) healed.AddShield(Mathf.RoundToInt((float)(heal * shieldShare)), 10f);
            }
            // Holy Fire: the heal also strikes an enemy
            if (!idleSelfHeal) CombatPaths.HealStruck(owner, target, heal);
            if (owner.dungeonHandler != null && owner.dungeonHandler.InDungeon) CombatMeter.Dungeon.AddHealing(owner, heal);
            else TowerManager.MeterOf(owner)?.AddHealing(owner, heal);

            // allow for some variation in gains based on how high you heal.
            var state = ExpGainState.FullGain;
            var factor = (1 + (heal / maxHeal * 0.2)) *
                ((owner.raidHandler.InRaid || owner.IsAway) ? 1.0 : owner.Chunk?.CalculateExpFactor(owner, out state) ?? 1.0);

            owner.SetExpGainState(state, owner.Stats.Healing);

            if (owner.AutoTrainTargetLevel <= 0 || owner.AutoTrainTargetLevel > owner.Stats.Healing.Level)
                owner.AddExp(Skill.Healing, factor);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Unable to heal target: " + exc.Message);
        }
        finally
        {
            owner.InCombat = false;
        }
        return true;
    }

    // combat v2: the enemies fighting the healed player take note of the healer (half the heal, shared)
    private void AddHealingThreat(PlayerController healed, int heal)
    {
        if (!CombatRules.Enabled || heal <= 0) return;
        var fighting = new List<EnemyController>();
        foreach (var e in EnemyController.Active) if (e && e.TargetPlayer == healed && !e.Stats.IsDead) fighting.Add(e);
        if (fighting.Count == 0) return;
        var share = RavenNest.Combat.ThreatTable<PlayerController>.HealingThreat(heal, fighting.Count);
        foreach (var e in fighting) e.AddHealingThreat(owner, share);
    }

    public bool DamageEnemy(IAttackable enemy, float hitTime, float startTime)
    {
        owner.LastExecutedTaskTime = Time.time;
        var delta = Time.time - startTime;
        if (delta < hitTime) return false;
        if (enemy == null) return true;

        if (owner.TrainingRanged)
        {
            owner.effectHandler.DestroyProjectile();
        }

        // an active from the loadout instead of the basic attack, when one is ready and fits (combat v2)
        if (owner.SkillRunner.TryUse(enemy))
        {
            return true;
        }

        var damage = CalculateDamage(enemy);

        owner.SessionStats.AddDamageDealt(damage);
        if (owner.dungeonHandler != null && owner.dungeonHandler.InDungeon) CombatMeter.Dungeon.AddDamage(owner, damage);

        if (enemy == null || !enemy.TakeDamage(owner, damage))
        {
            TwinStrike(enemy);
            return true;
        }

        Defeated(enemy);
        return true;
    }

    /// <summary>
    /// Twin Strike (dual wielding, docs/dual-wield-design.md): a chance that a swing also lands a blow of the off-hand,
    /// at the off-hand's share of a blow.
    /// </summary>
    private void TwinStrike(IAttackable enemy)
    {
        if (enemy == null || !CombatRules.Enabled || owner.TrainingHealing || owner.TrainingMagic || owner.TrainingRanged) return;
        if (!owner.Equipment.DualWielding || enemy.GetStats().IsDead) return;
        var chance = owner.EquipmentStats.Gear(RavenNest.Combat.GearStat.TwinStrike);
        if (!RavenNest.Combat.DualWield.TwinStrikes(chance, UnityEngine.Random.value)) return;
        var share = RavenNest.Combat.DualWield.Share(owner.EquipmentStats.Gear(RavenNest.Combat.GearStat.OffHandShare));
        var damage = Mathf.RoundToInt(CalculateDamage(enemy) * (float)share);
        if (damage <= 0) return;
        owner.SessionStats.AddDamageDealt(damage);
        if (owner.dungeonHandler != null && owner.dungeonHandler.InDungeon) CombatMeter.Dungeon.AddDamage(owner, damage);
        if (enemy.TakeDamage(owner, damage)) Defeated(enemy);
    }

    /// <summary>
    /// An enemy fell to the owner: the statistics, and every attacker's experience for it. Also for hits that are
    /// not a swing (hero mode's skills, HeroController.Hit).
    /// </summary>
    public void Defeated(IAttackable enemy)
    {
        owner.SessionStats.IncrementEnemiesKilled();
        // the capstone paths: a new target when it comes back, Thin the Herd's rush, Wildfire's burn moving on
        CombatPaths.Defeated(owner, enemy);
        // the Legendaries: Soul Harvest heals those who struck it (docs/legendary-design.md)
        CombatLegendary.Defeated(owner, enemy);
        //Statistics.TotalDamageDone += damage;

        var isPlayer = enemy is PlayerController playerController;
        var enemyController = enemy as EnemyController;

        try
        {
            var isMonster = enemyController != null;
            if (isMonster && owner.Island)
            {
                owner.Island.Statistics.MonstersDefeated++;
                // a banana island pirate may carry a treasure map (docs/banana-island.md)
                if (owner.Island.Island == IslandController.MangroveIsland) TreasureHunt.PirateDefeated(owner, enemyController);
            }

            // a tower floor's monster counts for the floor's quests (docs/tower-design.md)
            if (isMonster && owner.towerHandler != null && owner.towerHandler.InTower && TowerManager.Instance) TowerManager.Instance.EnemyDefeated(enemyController, owner);

            // every player who fought it helped defeat it, as every one of them gets its experience (quests count it);
            // a player taming its kind gets a try (docs/battle-pets-design.md)
            if (isMonster)
            {
                foreach (var attacker in enemy.GetAttackers())
                {
                    if (attacker is PlayerController helper && helper && !helper.isDestroyed)
                    {
                        helper.EnemiesDefeated++;
                        if (helper.BattlePets.Taming != null) helper.BattlePets.Defeated(enemyController);
                    }
                }
            }

            if (!enemy.GivesExperienceWhenKilled)
                return;

            // give all attackers exp for the kill, not just the one who gives the killing blow.
            foreach (PlayerController player in enemy.GetAttackers())
            {
                if (player == null || !player || player.isDestroyed)
                    continue;

                //var combatExperience = enemy.GetExperience();
                var activeSkill = player.ActiveSkill;
                if (activeSkill.IsCombatSkill())
                {
                    //activeSkill = Skill.Health; // ALL
                    var state = ExpGainState.FullGain;
                    var factor = owner.IsAway ? 1d : owner.Chunk?.CalculateExpFactor(player, out state) ?? 1d;

                    player.SetExpGainState(state, null);

                    if (isMonster)
                    {
                        factor *= System.Math.Max(1.0d, enemyController.ExpFactor);
                    }

                    if (player.AutoTrainTargetLevel <= 0 || player.AutoTrainTargetLevel > player.GetSkill(activeSkill).Level)
                        player.AddExp(activeSkill, factor);
                }
            }
        }
        finally
        {
            owner.InCombat = false;
        }
    }


    public bool DamageTree(ResourceTarget tree, float startTime)
    {
        try
        {
            owner.LastExecutedTaskTime = Time.time;
            var delta = Time.time - startTime;
            var actionTime = owner.ChompTreeAnimationTime / 2f;
            if (delta < actionTime)
                return false;

            // the axe is in the tree now
            GameSounds.Play(SoundKind.WoodChop, tree.Position, 0.8f, 0f, owner);

            var damage = CalculateDamage(tree);
            if (!tree.DoDamage(owner, damage))
                return true;

            owner.SessionStats.IncrementTreeCutDown();

            if (owner.Island)
                owner.Island.Statistics.TreesCutDown++;

            // give everyone who targeted the tree exp for it, not just the one who gives the killing blow, hit or
            // not: on a crowded server most would otherwise never gain anything. Deliberate.
            var woodcutters = tree.Targeters;
            for (var i = 0; i < woodcutters.Count; ++i)
            {
                var player = woodcutters[i];
                if (player == null || !player || player.isDestroyed)
                {
                    continue;
                }

                //++player.Statistics.TotalTreesCutDown;

                var factor = owner.Chunk.CalculateExpFactor(player, out var state);

                player.SetExpGainState(state, player.Stats.Woodcutting);

                if (player.AutoTrainTargetLevel <= 0 || player.AutoTrainTargetLevel > player.Stats.Woodcutting.Level)
                    player.AddExp(Skill.Woodcutting, factor);// tree.Experience);
                                                             //var amount = (int)(tree.Resource * Mathf.FloorToInt(player.Stats.Woodcutting.CurrentValue / 10f));
                                                             //player.Statistics.TotalWoodCollected += amount;
            }
            return true;
        }
        catch (Exception exc)
        {
            var pos = tree.Position;
            Shinobytes.Debug.LogError($"Unable to damage tree ({tree.Name} at x{pos.x} y{pos.y} z{pos.z}): " + exc.Message);
            return false;
        }
    }

    private int CalculateDamage(IAttackable enemy)
    {
        if (owner == null || enemy == null) return 0;
        if (owner.TrainingHealing)
            return (int)GameMath.CalculateHealing(owner, enemy);

        if (owner.TrainingMagic)
            return (int)GameMath.CalculateMagicDamage(owner, enemy);

        if (owner.TrainingRanged)
            return (int)GameMath.CalculateRangedDamage(owner, enemy);

        return (int)GameMath.CalculateMeleeDamage(owner, enemy);
    }

    private int CalculateDamage(ResourceTarget tree)
    {
        return (int)GameMath.CalculateSkillDamage(owner.Stats.Woodcutting, tree.Level);
    }
}
