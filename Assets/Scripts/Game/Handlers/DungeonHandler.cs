using Shinobytes.Linq;
using System;
using Tessera;
using UnityEngine;

public class DungeonHandler : IAwayHandler
{

    private EnemyController enemyTarget;
    private PlayerController healTarget;

    private float waitForDungeon;

    // what the player left for the dungeon, and the way back (shared with the tower)
    private readonly WorldReturn back = new WorldReturn();

    private PlayerController player;
    private DungeonManager dungeon;

    public IslandController PreviousIsland => back.Island;
    public Vector3 PreviousPosition => back.Position;
    public FerryContext Ferry => back.Ferry;
    public bool InDungeon;

    public AwayPlace Place => AwayPlace.Dungeon;
    public bool IsAway => InDungeon;
    public WorldReturn Return => back;
    public int AutoJoinCounter { get; set; }
    public long AutoJoinCount { get; set; }
    //public int AutoJoinCost { get; set; } = 5000;

    public bool Joined => dungeon != null && dungeon.JoinedDungeon(this.player);

    /// <summary>The gate this player is in, or null (not in one, or in the old dungeon).</summary>
    public GateRun Gate => InDungeon && dungeon != null ? dungeon.Gate : null;

    /// <summary>
    ///     The level this player counts at in a gate or as a raider of a break (docs/tower-worlds-proposal.md sections
    ///     16 and 17: looser than on a tower part), or 0 elsewhere.
    /// </summary>
    public int SyncLevel
    {
        get
        {
            var gate = Gate;
            if (gate != null && gate.Phase != GateRun.GatePhase.Loading) return gate.Gate.SyncLevel;
            // a raider of a break counts at its level too (it is a gate's guardian out on an island)
            var raid = player && player.GameManager ? player.GameManager.Raid : null;
            var broke = raid ? raid.Break : null;
            return broke != null && player.raidHandler != null && player.raidHandler.InRaid ? broke.Gate.SyncLevel : 0;
        }
    }

    /// <summary>As the tower's: how much of the real health pool one point of synced health is in a gate. 1 outside.</summary>
    public float SyncHealthScale
    {
        get
        {
            var level = SyncLevel;
            if (level <= 0 || !player || player.Stats?.Health == null) return 1f;
            var real = player.Stats.Health.MaxValue;
            var pool = Mathf.Min(real, CombatRules.PlayerMaxHealth(level) + RavenNest.Combat.Tower.SyncGearHealth(player.Stats.Health.GearHealth, player.Stats.Health.ArmorHealth, level));
            return pool > 0 ? Mathf.Max(1f, real / (float)pool) : 1f;
        }
    }

    //private void Start()
    //{
    //    if (!player) player = GetComponent<PlayerController>();
    //    if (!dungeon) dungeon = FindAnyObjectByType<DungeonManager>();
    //}

    public DungeonHandler(PlayerController player, DungeonManager dungeon)
    {
        this.player = player;
        this.dungeon = dungeon;
    }

    public void Update()
    {
        if (!Overlay.IsGame)
        {
            return;
        }

        if (waitForDungeon > 0f)
        {
            waitForDungeon -= GameTime.deltaTime;
            OnEnter();
            return;
        }

        if (!dungeon.Active)
        {
            return;
        }

        if (!dungeon.Started)
        {
            return;
        }

        if (!InDungeon)
        {
            return;
        }

        // a guardian's sun on its way down (TowerBossShades): into the shade first
        if (player.UpdateShelter()) return;

        if (player.TrainingHealing)
        {
            if (!healTarget || healTarget.Stats.IsDead || healTarget.Id == player.Id || !healTarget.dungeonHandler.InDungeon)
                healTarget = null;

            if (!healTarget || healTarget == null || healTarget.Id == player.Id || healTarget.TrainingHealing || healTarget.Stats.HealthPercent > 0.9 || !healTarget.dungeonHandler.InDungeon)
            {
                var players = dungeon.GetAlivePlayers();
                var healthDif = 100f;
                var healthSmol = int.MaxValue;
                for (var i = 0; i < players.Count; ++i)
                {
                    var x = players[i];

                    if (x.Stats.Health.CurrentValue <= 0 || x.Id == player.Id || !x.dungeonHandler.InDungeon || Mathf.Abs(player.transform.position.y - x.transform.position.y) > 10)
                    {
                        continue;
                    }

                    var hp = x.Stats.HealthPercent;
                    if (hp < healthDif || (x.Stats.Health.CurrentValue < healthSmol && hp < 1))
                    {
                        healthSmol = x.Stats.Health.CurrentValue;
                        healthDif = hp;
                        healTarget = x;
                    }
                }

                if (!healTarget)
                {
                    healTarget = this.player;
                }
            }

            if (!healTarget || healTarget.Stats.IsDead)
            {
                healTarget = null;
                return;
            }

            HealTarget();
            return;
        }

        if (enemyTarget && enemyTarget.Stats.IsDead)
            enemyTarget = null;

        // a gate: the rooms or waves, then the guardian (GateRun says whom)
        var gate = dungeon.Gate;
        if (gate != null)
        {
            if (!enemyTarget || gate.Phase == GateRun.GatePhase.Boss && enemyTarget != gate.NextTarget(player) && !enemyTarget.InCombat)
                enemyTarget = gate.NextTarget(player);
            // an escort: a monster on the lost villager comes before the one this player fights
            var threat = gate.OnEscort(player.Position);
            if (threat && enemyTarget != threat && (!enemyTarget || !enemyTarget.TargetEscort)) enemyTarget = threat;

            // a vault: a shut chest nearer than a monster that is not fighting yet is opened first
            var chest = gate.NearestChest(player.Position);
            if (chest && (!enemyTarget || !enemyTarget.InCombat && (chest.Position - player.Position).sqrMagnitude < (enemyTarget.Position - player.Position).sqrMagnitude))
            {
                OpenChest(gate, chest);
                return;
            }

            if (SetDownFromLedge(gate)) return;

            if (!enemyTarget) return;
            AttackTarget();
            return;
        }

        var room = dungeon.Dungeon.Room;
        var roomType = room.RoomType;
        if (roomType == DungeonRoomType.Start)
            return;

        if (!enemyTarget)
        {
            var possibleTarget = dungeon.GetNextEnemyTarget(player);

            if (possibleTarget)
            {
                if (!enemyTarget)
                {
                    enemyTarget = possibleTarget;
                }
                else if (possibleTarget != enemyTarget)
                {
                    var distA = Vector3.Distance(possibleTarget.transform.position, player.Movement.Position);
                    var distB = Vector3.Distance(enemyTarget.transform.position, player.Movement.Position);
                    if (distA < distB)
                    {
                        enemyTarget = possibleTarget;
                    }
                }
            }
        }

        if (!enemyTarget)
            return;

        AttackTarget();
    }

    private readonly CutOffCheck cutOff = new CutOffCheck();

    // up on a doorway or a ledge no way leads off (a gate's place is a tower's): set down beside it
    private bool SetDownFromLedge(GateRun gate)
    {
        if (!gate.Floor || !cutOff.IsCutOff(player, gate.StartingPoint, enemyTarget ? enemyTarget.Position : (Vector3?)null, out var ground)) return false;
        Shinobytes.Debug.LogWarning("Gate: " + player.Name + " stood cut off at " + (player.Position - gate.StartingPoint).ToString("0.0")
            + " from the arrival, set down at " + (ground - gate.StartingPoint).ToString("0.0") + ".");
        enemyTarget = null;
        player.InterruptAction();
        player.teleportHandler.Teleport(ground, true);
        player.Movement.Unlock();
        return true;
    }

    public void OnEnter()
    {
        enemyTarget = null;
        healTarget = null;

        if (!dungeon || dungeon == null || (dungeon.Gate == null && (dungeon.Dungeon == null || !dungeon.Dungeon)))
        {
            if (waitForDungeon > 0)
            {
                return;
            }

            waitForDungeon = 3f;
            return;
        }

        if (!player || player == null)
        {
            // Player left the game. Ignore.
            return;
        }

        waitForDungeon = 0;
        // a climber who chose the dungeon leaves the tower now, so the way back is from the world, not the tower
        player.LeaveTower();
        InDungeon = true;

        var startingPoint = dungeon.StartingPoint;
        back.Leave(player);

        player.InterruptAction();
        player.teleportHandler.Teleport(startingPoint);
        player.Stats.Health.Reset();

        this.player.Island = null;
        this.player.taskTarget = null;

        if (player.DungeonSkill != null)
        {
            this.player.SetTaskBySkillSilently(player.DungeonSkill.Value);
        }
    }

    public void OnExit()
    {
        if (!InDungeon || !player || !player.Movement)
            return;

        player.Movement.EnableLocalAvoidance();

        Clear();

        back.Back(player, "the dungeon");
    }

    public void Died()
    {
        dungeon.PlayerDied(this.player);
        // a red gate: nobody leaves until its guardian falls; they get back up inside (PlayerController.Respawn)
        var gate = Gate;
        if (gate != null && gate.Gate.Red)
        {
            healTarget = null;
            enemyTarget = null;
            player.ClearTarget();
            return;
        }
        OnExit();

        healTarget = null;
        enemyTarget = null;
        player.ClearTarget();
    }

    /// <summary>A red gate: where a knocked out player gets back up inside it; false outside one.</summary>
    public bool RespawnSpot(out Vector3 spot)
    {
        spot = default;
        var gate = Gate;
        if (gate == null || !gate.Gate.Red || !gate.Floor) return false;
        spot = gate.RespawnSpot();
        return true;
    }

    /// <summary>Back up in a red gate: in the fight again.</summary>
    public void GotUp()
    {
        if (Gate != null && dungeon) dungeon.PlayerBack(player);
    }

    public Vector3 SpawnPosition
    {
        get
        {
            return this.dungeon.StartingPoint;
        }
    }


    // to a vault's chest and stand at it until it opens
    private void OpenChest(GateRun gate, GateChest chest)
    {
        var to = chest.Position - player.Position;
        to.y = 0f;
        if (to.magnitude <= GateChest.Reach)
        {
            player.Movement.Lock();
            gate.WorkChest(chest, player, GameTime.deltaTime);
            return;
        }
        if (!player.SetDestination(chest.Position)) player.Movement.DisableLocalAvoidance();
    }

    private void HealTarget()
    {
        if (!healTarget)
        {
            healTarget = null;
            return;
        }

        var range = player.GetAttackRange();
        var distance = Vector3.Distance(player.transform.position, healTarget.Position);
        if (distance <= range)
        {
            if (healTarget.Stats.IsDead)
            {
                healTarget = null;
                return;
            }

            if (!player.IsReadyForAction)
            {
                player.Movement.Lock();
                return;
            }

            if (player == null || !player || healTarget == null || !healTarget)
                return;

            player.Heal(healTarget);
        }
        else
        {
            if (!player.SetDestination(healTarget.Position))
            {
                player.Movement.DisableLocalAvoidance();
            }

            healTarget = null;
        }
    }

    private void AttackTarget()
    {
        var range = player.GetAttackRange();
        if (!enemyTarget || enemyTarget.Stats.IsDead)
        {
            enemyTarget = null;
            return;
        }

        var targetEnemyPosition = enemyTarget._transform.position;

        var distance = Vector3.Distance(player._transform.position, targetEnemyPosition);
        if (distance <= range)
        {
            if (!player.IsReadyForAction)
            {
                player.Movement.Lock();
                return;
            }

            // Aggro more enemies that are close to the one being attacked if it doesnt have an attacker.

            // Not in a gate: its place notices players the tower's way, a few monsters on a player at most
            // (TowerFloor.Notice); pulling every one near a blow in put five or more on one player in a pack.
            var enemies = dungeon.Gate != null ? (System.Collections.Generic.IReadOnlyList<EnemyController>)System.Array.Empty<EnemyController>() : dungeon.GetEnemies();
            for (var i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];
                if (enemy.Stats.IsDead || enemy.Attackers.Count > 0 || enemy == enemyTarget)
                {
                    continue;
                }

                if (Vector3.Distance(targetEnemyPosition, enemy._transform.position) > enemy.AggroRange)
                {
                    continue;
                }

                enemy.Attack(this.player);
            }


            player.Attack(enemyTarget);
        }
        else
        {
            // Charge or Lunge: a dash to it when it is out of reach
            if (player.Combat.CloseGap(targetEnemyPosition, range)) return;
            if (!player.SetDestination(targetEnemyPosition))
            {
                player.Movement.DisableLocalAvoidance();

                // unreachable enemy in dungeon (never a gate's guardian: its room opens, the way is there)
                enemyTarget.IsUnreachable = true;
                var gate = dungeon.Gate;
                if (gate == null || enemyTarget != gate.Boss)
                    enemyTarget.TakeDamage(player, enemyTarget.Stats.Health.MaxValue);
            }

            enemyTarget = null;
        }
    }

    /// <summary>
    /// Clears the dungeon state
    /// </summary>
    internal void Clear()
    {
        enemyTarget = null;
        healTarget = null;
        InDungeon = false;
        player.attackTarget = null;
        player.taskTarget = null;
    }

    public bool SetSkill(RavenNest.Models.Skill? value)
    {
        player.DungeonSkill = value;

        if (InDungeon && player.DungeonSkill != null)
        {
            this.player.SetTaskBySkillSilently(player.DungeonSkill.Value);
            return true;
        }

        return false;
    }
}

public struct FerryContext
{
    public bool OnFerry;
    public bool HasDestination;
    public bool HasReturned;
    public PlayerFerryState State;
    public IslandController Destination;
}