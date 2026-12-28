using System;
using System.Collections.Generic;
using RavenNest.Combat;
using UnityEngine;

/// <summary>
///     A guardian's moves in a fight that is not the tower's climb (a gate's, docs/tower-worlds-proposal.md section
///     16): the slam (a ring filling on the ground, then a blow to everyone in it), the spit at someone not holding it,
///     help called at shares of its health, and the enrage. The same moves and numbers as the tower's guardians
///     (TowerManager.UpdateFight and UpdateKit); the fighters and the chat lines come from whoever runs the fight.
///     The tower's own fight still runs its copy: it moves over here once gates have been played.
/// </summary>
public sealed class BossKit
{
    private readonly EnemyController boss;
    private readonly TowerFloorDefinition def;
    private readonly TowerFloor floor;
    private readonly Func<List<PlayerController>> fighters;
    private readonly Action<string, object[]> announce;

    private readonly EnemyMovementController movement;
    private float started;
    private float nextSlam, slamAt = -1f, slamFrom;
    private bool slamSwung;
    private Vector3 slamCentre;
    private GameObject slamRing, spitRing;
    private Material slamMark, spitMark;
    private float nextSpit, spitAt = -1f, spitFrom;
    private bool spitSwung, spitThrown;
    private Vector3 spitSpot;
    private readonly TowerBossArms arms = new TowerBossArms();
    private readonly TowerBossShades shades = new TowerBossShades();
    private int addsCalled;
    private bool addsSaid;
    private bool enraged;

    /// <param name="fighters">The players in the fight who stand now (not knocked out, in the place).</param>
    /// <param name="announce">A chat line: the message and its values.</param>
    public BossKit(EnemyController boss, TowerFloorDefinition def, TowerFloor floor, Func<List<PlayerController>> fighters, Action<string, object[]> announce)
    {
        this.boss = boss;
        this.def = def;
        this.floor = floor;
        this.fighters = fighters;
        this.announce = announce;
        movement = boss ? boss.GetComponent<EnemyMovementController>() : null;
        started = Time.time;
        nextSlam = Time.time + SlamInterval();
        nextSpit = Time.time + SpitInterval() * 0.5f;
        // a humanoid guardian stands ready for the whole fight
        if (movement) movement.CombatStance = true;
    }

    public float Seconds => Time.time - started;

    private float SlamInterval() => def.Boss.SlamEvery <= 0 ? float.MaxValue : (float)(def.Boss.SlamEvery * Math.Max(0.5, boss.CombatDefinition?.AttackInterval ?? 2));
    private float SpitInterval() => def.Boss.SpitEvery <= 0 ? float.MaxValue : (float)(def.Boss.SpitEvery * Math.Max(0.5, boss.CombatDefinition?.AttackInterval ?? 2));

    /// <summary>One frame of the fight's moves.</summary>
    public void Update()
    {
        if (!boss || boss.Stats == null || boss.Stats.IsDead) { End(); return; }
        var kit = def.Boss;

        // help at shares of its health
        if (kit.AddsAt != null && addsCalled < kit.AddsAt.Length && boss.Stats.HealthPercent <= kit.AddsAt[addsCalled])
        {
            addsCalled++;
            var made = floor ? floor.SpawnAdds(kit.AddsCount) : 0;
            // said the first time only: every call read as the same line over and over (Admiral_Ner on Discord, 2026-12-20)
            if (made > 0 && def.Enemies.Length > 0 && !addsSaid)
            {
                addsSaid = true;
                announce?.Invoke(Localization.MSG_TOWER_BOSS_ADDS, new object[] { kit.Name, made, def.Enemies[0].Name });
            }
        }

        if (!enraged && kit.EnrageSeconds > 0 && Seconds >= kit.EnrageSeconds)
        {
            enraged = true;
            boss.Enrage(kit.EnrageInterval, kit.EnragePower);
            nextSlam = Mathf.Min(nextSlam, Time.time + SlamInterval());
            announce?.Invoke(Localization.MSG_TOWER_BOSS_ENRAGED, new object[] { kit.Name });
        }

        UpdateSpit();
        UpdateSlam();
    }

    private void UpdateSlam()
    {
        var radius = TowerManager.SlamRadius(boss);
        if (slamAt < 0f && spitAt < 0f && !arms.Active && !shades.Active && Time.time >= nextSlam)
        {
            slamAt = Time.time + TowerManager.SlamWarning;
            slamFrom = Time.time;
            slamSwung = false;
            slamCentre = boss.transform.position;
            Clear(ref slamRing, ref slamMark);
            slamRing = TowerBossFx.Telegraph(slamCentre, radius, TowerBossFx.SlamColor, out slamMark);
            boss.StunnedUntil = Mathf.Max(boss.StunnedUntil, slamAt + 0.1f);
            if (movement) movement.Stop();
            return;
        }
        if (slamAt < 0f) return;

        TowerBossFx.Fill(slamMark, (Time.time - slamFrom) / TowerManager.SlamWarning);
        if (!slamSwung && movement && Time.time >= slamAt - movement.SwingLead(true))
        {
            slamSwung = true;
            movement.PlaySwing(true);
        }
        if (Time.time < slamAt) return;

        slamAt = -1f;
        TowerBossFx.Land(slamRing, slamMark);
        slamRing = null;
        slamMark = null;
        TowerBossFx.SlamImpact(slamCentre, radius, TowerBossFx.DustColor(Tower.FloorInfo(def.Floor)?.Biome));
        nextSlam = Time.time + SlamInterval();
        nextSpit = Mathf.Max(nextSpit, Time.time + 1.5f);
        var group = fighters();
        foreach (var p in group)
        {
            if (!p || p.isDestroyed || p.Stats.IsDead) continue;
            var d = p.Position - slamCentre;
            d.y = 0f;
            if (d.magnitude > radius) continue;
            if (Substitutions.TryEscape(p, slamCentre, radius, group, spitAt >= 0f ? spitSpot : (Vector3?)null, TowerManager.SpitRadius)) continue;
            var damage = Mathf.Max(1, (int)(GameMath.CalculateMeleeDamage(boss, p) * (float)def.Boss.SlamShare));
            // at most a share of their (synced) health: a player far below the part no longer falls to two of them
            damage = Mathf.Max(1, (int)RavenNest.Combat.TowerPressure.AreaBlow(damage, p.Stats.Health.MaxValue / p.SyncHealthScale, def.Boss.SlamShare));
            p.TakeDamage(boss, damage);
            if (!p.Stats.IsDead) TowerBossFx.Knock(p, slamCentre, TowerManager.SlamKnockback);
        }
    }

    private void UpdateSpit()
    {
        var kit = def.Boss;
        if (kit.SpitEvery <= 0) return;
        if (kit.Arms > 0) { UpdateArms(); return; }
        if (kit.Shades > 0) { UpdateShades(); return; }
        if (spitAt < 0f && slamAt < 0f && Time.time >= nextSpit)
        {
            var target = SpitTarget();
            if (!target) { nextSpit = Time.time + 2f; return; }
            spitSpot = target.Position;
            spitAt = Time.time + TowerManager.SpitWarning;
            spitFrom = Time.time;
            spitSwung = false;
            spitThrown = false;
            Clear(ref spitRing, ref spitMark);
            spitRing = TowerBossFx.Telegraph(spitSpot, TowerManager.SpitRadius, TowerBossFx.ElementColor(TowerManager.SpitElement(boss)), out spitMark);
            boss.StunnedUntil = Mathf.Max(boss.StunnedUntil, spitAt - TowerManager.SpitFlight + 0.2f);
            if (movement) movement.Stop();
            return;
        }
        if (spitAt < 0f) return;

        if (Time.time < spitAt)
        {
            TowerBossFx.Fill(spitMark, (Time.time - spitFrom) / TowerManager.SpitWarning);
            var launch = spitAt - TowerManager.SpitFlight;
            if (!spitSwung && Time.time >= launch - (movement ? movement.SwingLead(false) : 0f))
            {
                spitSwung = true;
                var face = spitSpot - boss.transform.position;
                face.y = 0f;
                if (face.sqrMagnitude > 0.01f) boss.transform.rotation = Quaternion.LookRotation(face.normalized);
                if (movement && movement.HasAttackClip) movement.PlaySwing(false);
            }
            if (!spitThrown && Time.time >= launch)
            {
                spitThrown = true;
                TowerBossFx.Spit(TowerManager.Mouth(boss, spitSpot), spitSpot, Mathf.Max(0.2f, spitAt - Time.time), TowerBossFx.ElementColor(TowerManager.SpitElement(boss)),
                    Mathf.Clamp(0.3f * boss.transform.localScale.x, 0.5f, 1.4f));
            }
            return;
        }

        spitAt = -1f;
        TowerBossFx.Land(spitRing, spitMark, 0.2f);
        spitRing = null;
        spitMark = null;
        nextSlam = Mathf.Max(nextSlam, Time.time + 1.5f);
        if (!SettingsApplier.BossEffects) TowerBossFx.Splash(spitSpot, TowerManager.SpitRadius, Color.white);
        nextSpit = Time.time + SpitInterval();
        var group = fighters();
        foreach (var p in group)
        {
            if (!p || p.isDestroyed || p.Stats.IsDead) continue;
            var d = p.Position - spitSpot;
            d.y = 0f;
            if (d.magnitude > TowerManager.SpitRadius) continue;
            if (Substitutions.TryEscape(p, spitSpot, TowerManager.SpitRadius, group)) continue;
            var damage = Mathf.Max(1, (int)(GameMath.CalculateMeleeDamage(boss, p) * (float)kit.SpitShare));
            // at most a share of their (synced) health: a player far below the part no longer falls to two of them
            damage = Mathf.Max(1, (int)RavenNest.Combat.TowerPressure.AreaBlow(damage, p.Stats.Health.MaxValue / p.SyncHealthScale, kit.SpitShare));
            p.TakeDamage(boss, damage);
        }
    }

    // arms from below instead of a spit (TowerBossArms), as in the tower's own fight
    private void UpdateArms()
    {
        var kit = def.Boss;
        var group = fighters();
        if (!arms.Active)
        {
            if (slamAt >= 0f || Time.time < nextSpit) return;
            var target = SpitTarget();
            if (!target) target = boss.TargetPlayer;
            if (!target) { nextSpit = Time.time + 2f; return; }
            arms.Begin(boss, floor, kit.Arms, target, group);
            boss.StunnedUntil = Mathf.Max(boss.StunnedUntil, Time.time + 1.2f);
            if (movement) { movement.Stop(); movement.PlaySwing(true); }
            return;
        }
        if (!arms.Update()) return;
        nextSpit = Time.time + SpitInterval();
        nextSlam = Mathf.Max(nextSlam, Time.time + 1.5f);
        foreach (var p in group)
        {
            if (!p || p.isDestroyed || p.Stats.IsDead || !arms.Hits(p.Position, out var under)) continue;
            if (Substitutions.TryEscape(p, under, TowerBossArms.HalfWidth, group)) continue;
            var damage = Mathf.Max(1, (int)(GameMath.CalculateMeleeDamage(boss, p) * (float)kit.SpitShare));
            damage = Mathf.Max(1, (int)RavenNest.Combat.TowerPressure.AreaBlow(damage, p.Stats.Health.MaxValue / p.SyncHealthScale, kit.SpitShare));
            p.TakeDamage(boss, damage);
            if (!p.Stats.IsDead) TowerBossFx.Knock(p, under, TowerManager.SlamKnockback);
        }
    }

    // the sun pulled down on the ring instead of a spit (TowerBossShades), as in the tower's own fight
    private void UpdateShades()
    {
        if (!shades.Active)
        {
            if (slamAt >= 0f || Time.time < nextSpit) return;
            shades.Begin(boss, floor, def.Boss.Shades);
            shades.Send(fighters(), boss.TargetPlayer);
            boss.StunnedUntil = Mathf.Max(boss.StunnedUntil, Time.time + 1.4f);
            if (movement) { movement.Stop(); movement.PlaySwing(true); }
            return;
        }
        if (!shades.Update()) return;
        nextSpit = Time.time + SpitInterval();
        nextSlam = Mathf.Max(nextSlam, Time.time + 2f);
        shades.Burn(boss, fighters(), def.Boss.SpitShare);
    }

    // the one standing farthest from it who is not holding it (healers stand back)
    private PlayerController SpitTarget()
    {
        PlayerController best = null;
        var bestDistance = -1f;
        var holding = boss.TargetPlayer;
        foreach (var p in fighters())
        {
            if (!p || p.isDestroyed || p.Stats.IsDead || p == holding) continue;
            var d = Vector3.Distance(p.Position, boss.transform.position);
            if (d > bestDistance) { bestDistance = d; best = p; }
        }
        return best;
    }

    private static void Clear(ref GameObject mark, ref Material material)
    {
        TowerBossFx.Remove(mark, material);
        mark = null;
        material = null;
    }

    /// <summary>The fight is over: the marks on the ground go.</summary>
    public void End()
    {
        Clear(ref slamRing, ref slamMark);
        Clear(ref spitRing, ref spitMark);
        arms.Clear();
        shades.Clear();
        slamAt = spitAt = -1f;
    }
}
