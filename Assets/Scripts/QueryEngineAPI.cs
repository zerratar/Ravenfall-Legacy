using Assets.Scripts;
using RavenfallDataPipe;
using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.Linq;

public class QueryEngineAPI
{
    private static QueryEngineContext Context;
    private static QueryEngineWebAPIServer Server;


    public static void OnGameManagerAwake(GameManager gm)
    {
        if (!Overlay.IsGame)
        {
            return;
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
#endif

        // Rebuild Context
        Context = RebuildDataContext(gm);

        // Dispose existing pipe server
        if (Server != null)
        {
            OnExit();
        }

        if (PlayerSettings.Instance.QueryEngineEnabled.GetValueOrDefault())
        {
            // queries run on the main thread (Awake is on it): the tables read game objects and timers
            Server = new QueryEngineWebAPIServer(Context,
                () => PlayerSettings.Instance.QueryEngineAlwaysReturnArray.GetValueOrDefault(),
                System.Threading.SynchronizationContext.Current);
            Server.Start(PlayerSettings.Instance.QueryEngineApiPrefix);
        }
    }

#if UNITY_EDITOR
    private static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange change)
    {
        if (change == UnityEditor.PlayModeStateChange.ExitingPlayMode ||
            change == UnityEditor.PlayModeStateChange.EnteredEditMode)
        {
            OnExit();
        }
    }
#endif

    private static QueryEngineContext RebuildDataContext(GameManager gm)
    {
        var context = new QueryEngineContext();
        var gameVersion = GameVersion.GetApplicationVersion().ToString();
        var started = DateTime.Now;


        context.Register("items", gm.Items.GetItems,
            QueryEngineContext.Column<RavenNest.Models.Item, Guid>("Id", x => x.Id).MakePrimaryKey(),
            QueryEngineContext.Column<RavenNest.Models.Item, string>("Name", x => x.Name),
            QueryEngineContext.Column<RavenNest.Models.Item, string>("Description", x => x.Description),
            QueryEngineContext.Column<RavenNest.Models.Item, string>("Category", x => x.Category.ToString()),
            QueryEngineContext.Column<RavenNest.Models.Item, string>("Type", x => x.Type.ToString()),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("WeaponAim", x => x.WeaponAim),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("WeaponPower", x => x.WeaponPower),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("RangedAim", x => x.RangedAim),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("RangedPower", x => x.RangedPower),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("MagicAim", x => x.MagicAim),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("MagicPower", x => x.MagicPower),

            QueryEngineContext.Column<RavenNest.Models.Item, int>("RequiredAttackLevel", x => x.RequiredAttackLevel),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("RequiredDefenseLevel", x => x.RequiredDefenseLevel),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("RequiredMagicLevel", x => x.RequiredMagicLevel),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("RequiredRangedLevel", x => x.RequiredRangedLevel),
            QueryEngineContext.Column<RavenNest.Models.Item, int>("RequiredSlayerLevel", x => x.RequiredSlayerLevel),
            QueryEngineContext.Column<RavenNest.Models.Item, bool>("Soulbound", x => x.Soulbound)
        );

        context.Register("redeemables", gm.Items.GetRedeemables,
            QueryEngineContext.Column<RedeemableItem, Guid>("ItemId", x => x.ItemId).MakePrimaryKey(),
            QueryEngineContext.Column<RedeemableItem, string>("Name", x => x.Name),
            QueryEngineContext.Column<RedeemableItem, string>("Description", x => gm.Items.Get(x.ItemId).Description),
            QueryEngineContext.Column<RedeemableItem, string>("Currency", x => x.Currency),
            QueryEngineContext.Column<RedeemableItem, int>("Cost", x => x.Cost)
        );

        var playerColumns = new List<SqlPipeDataContextRowColumn<PlayerController>>
        {
            QueryEngineContext.Column<PlayerController, Guid>("Id", x => x.Id).MakePrimaryKey(),
            QueryEngineContext.Column<PlayerController, string>("Name", x => x.Name),
            QueryEngineContext.Column<PlayerController, string>("Training", x => x.ActiveSkill.ToString()),
            QueryEngineContext.Column<PlayerController, string>("TaskArgument", x => x.taskArgument),
            QueryEngineContext.Column<PlayerController, string>("Island", x => x.Island?.Identifier ?? ""),
            QueryEngineContext.Column<PlayerController, bool>("Sailing", x => x.ferryHandler.OnFerry),
            QueryEngineContext.Column<PlayerController, bool>("Resting", x => x.onsenHandler.InOnsen),
            QueryEngineContext.Column<PlayerController, double>("RestedTime", x => x.Rested.RestedTime),
            QueryEngineContext.Column<PlayerController, bool>("InArena", x => x.arenaHandler.InArena),
            QueryEngineContext.Column<PlayerController, bool>("InDuel", x => x.duelHandler.InDuel),
            QueryEngineContext.Column<PlayerController, bool>("InDungeon", x => x.dungeonHandler.InDungeon),
            QueryEngineContext.Column<PlayerController, bool>("InRaid", x => x.raidHandler.InRaid),
            QueryEngineContext.Column<PlayerController, long>("Coins", x => (long)x.Resources.Coins),
            QueryEngineContext.Column<PlayerController, double>("CommandIdleTime", x => x.TimeSinceLastChatCommandUtc.TotalSeconds),
            QueryEngineContext.Column<PlayerController, int>("Stats.CombatLevel", x => x.Stats.CombatLevel),

            // v0.9.6 to v0.9.8: where the character is, its title, clan and battle pet
            QueryEngineContext.Column<PlayerController, string>("Away", x => x.IsAway ? x.Away.ToString() : ""),
            QueryEngineContext.Column<PlayerController, bool>("InTower", x => x.towerHandler != null && x.towerHandler.InTower),
            QueryEngineContext.Column<PlayerController, bool>("InTowerTown", x => x.towerHandler != null && x.towerHandler.InTown),
            QueryEngineContext.Column<PlayerController, int>("TowerFloor", x => x.towerHandler != null && x.towerHandler.InTower && x.towerHandler.Floor && x.towerHandler.Floor.Definition != null ? x.towerHandler.Floor.Definition.Floor : 0),
            // v0.9.8.4: where in the tower, and what the character joins by itself (abrokecube on Discord, 2026-12-12)
            QueryEngineContext.Column<PlayerController, int>("TowerPart", x => TowerPartOf(x)?.Part ?? 0),
            QueryEngineContext.Column<PlayerController, int>("TowerStep", x => TowerPartOf(x)?.Number ?? 0),
            QueryEngineContext.Column<PlayerController, string>("TowerTown", x => TowerTownOf(x)?.Name ?? ""),
            QueryEngineContext.Column<PlayerController, int>("TowerTownFloor", x => TowerTownOf(x)?.Band ?? 0),
            QueryEngineContext.Column<PlayerController, int>("AutoJoin.Dungeon", x => AutoCount(x.dungeonHandler.AutoJoinCounter)),
            QueryEngineContext.Column<PlayerController, int>("AutoJoin.Raid", x => AutoCount(x.raidHandler.AutoJoinCounter)),
            QueryEngineContext.Column<PlayerController, bool>("AutoJoin.Tower", x => TowerManager.Instance && TowerManager.Instance.AutoJoins(x)),
            QueryEngineContext.Column<PlayerController, bool>("AutoJoin.Rest", x => x.Rested.AutoRestTarget.HasValue && x.Rested.AutoRestTarget.Value > 0 && x.Rested.AutoRestStart.HasValue),
            QueryEngineContext.Column<PlayerController, bool>("InRavebridge", x => x.InRavebridge),
            QueryEngineContext.Column<PlayerController, string>("Title", x => QuestTitles.TextFor(x.Id) ?? ""),
            QueryEngineContext.Column<PlayerController, string>("Clan", x => x.clanHandler && x.clanHandler.InClan ? x.clanHandler.ClanInfo?.Name ?? "" : ""),
            QueryEngineContext.Column<PlayerController, string>("Pet.Name", x => ActivePet(x)?.Name ?? ""),
            QueryEngineContext.Column<PlayerController, string>("Pet.Species", x => ActivePet(x)?.Species ?? ""),
            QueryEngineContext.Column<PlayerController, int>("Pet.Level", x => ActivePet(x)?.Level ?? 0),
            QueryEngineContext.Column<PlayerController, int>("Pets", x => x.BattlePets.Stable.Count),

            // v0.9.8.3: how hard the character hits and heals (abrokecube on Discord, 2026-12-06): per second now (0 once
            // it has done nothing for 10 seconds), and over the session
            QueryEngineContext.Column<PlayerController, float>("Combat.DPS", x => x.SessionStats.CurrentDPS),
            QueryEngineContext.Column<PlayerController, float>("Combat.HPS", x => x.SessionStats.CurrentHPS),
            QueryEngineContext.Column<PlayerController, long>("Combat.TotalDamage", x => x.SessionStats.TotalDamageDealt),
            QueryEngineContext.Column<PlayerController, long>("Combat.TotalHealing", x => x.SessionStats.TotalHealthHealed),
            QueryEngineContext.Column<PlayerController, int>("Combat.BiggestHit", x => x.SessionStats.HighestDamage),
            QueryEngineContext.Column<PlayerController, int>("Combat.BiggestHeal", x => x.SessionStats.HighestHeal),
            QueryEngineContext.Column<PlayerController, int>("Combat.Kills", x => x.SessionStats.TotalEnemiesKilled),
        };

        foreach (var skill in SkillUtilities.Skills)
        {
            if (skill == Skill.Melee || skill == Skill.None) continue;
            playerColumns.Add(QueryEngineContext.Column<PlayerController, int>("Stats." + skill + ".Level", x => x.Stats.GetSkill(skill).Level));
            playerColumns.Add(QueryEngineContext.Column<PlayerController, int>("Stats." + skill + ".CurrentValue", x => x.Stats.GetSkill(skill).CurrentValue));
            playerColumns.Add(QueryEngineContext.Column<PlayerController, int>("Stats." + skill + ".MaxLevel", x => x.Stats.GetSkill(skill).MaxLevel));
            playerColumns.Add(QueryEngineContext.Column<PlayerController, double>("Stats." + skill + ".Experience", x => x.Stats.GetSkill(skill).Experience));
        }

        context.Register("players", gm.Players.GetAllPlayers, playerColumns.ToArray());

        context.Register("observed", () => new[] { gm.ObservedPlayerDetails.ObservedPlayer }, playerColumns.ToArray()).HasOnlyOneRow();

        //context.Register("island", () => new[] { gm.ObservedIslandDetails })

        context.Register("session", () => new[] { gm },
            QueryEngineContext.Column<GameManager, bool>("Authenticated", x => x.RavenNest.Authenticated),
            QueryEngineContext.Column<GameManager, bool>("SessionStarted", x => x.RavenNest.SessionStarted),
            QueryEngineContext.Column<GameManager, string>("TwitchUserName", x => x.RavenNest.TwitchUserName),
            QueryEngineContext.Column<GameManager, int>("Players", x => x.Players.GetPlayerCount()),
            QueryEngineContext.Column<GameManager, string>("GameVersion", x => gameVersion),
            QueryEngineContext.Column<GameManager, double>("SecondsSinceStart", x => (DateTime.Now - started).TotalSeconds)
        ).HasOnlyOneRow();

        context.Register("ferry", () => new[] { gm.Ferry },
            QueryEngineContext.Column<FerryController, string>("Destination", x => x.GetDestination()),
            QueryEngineContext.Column<FerryController, bool>("Boost.IsActive", x => x.IsFerryBoostActive),
            QueryEngineContext.Column<FerryController, double>("Boost.RemainingTime", x => x.GetFerryBoostDuration()),
            QueryEngineContext.Column<FerryController, int>("Players", x => x.GetPlayerCount()),
            QueryEngineContext.Column<FerryController, string>("Captain.Name", x => x.Captain?.Name ?? ""),
            QueryEngineContext.Column<FerryController, int>("Captain.SailingLevel", x => x.Captain?.Stats.Sailing.MaxLevel ?? 0)
        ).HasOnlyOneRow();

        context.Register("village", () => new[] { gm.Village },
            QueryEngineContext.Column<VillageManager, string>("Name", x => "My Village"),
            QueryEngineContext.Column<VillageManager, int>("Level", x => x.TownHall.Level),
            QueryEngineContext.Column<VillageManager, int>("Tier", x => x.TownHall.Tier),
            QueryEngineContext.Column<VillageManager, string>("Boost", x => gm.GetVillageBoostString())
        ).HasOnlyOneRow();

        context.Register("multiplier", () => new[] { gm.GetExpMultiplierStats() },
            QueryEngineContext.Column<ExpBoostEvent, string>("EventName", x => x.EventName),
            QueryEngineContext.Column<ExpBoostEvent, bool>("Active", x => x.Active),
            QueryEngineContext.Column<ExpBoostEvent, float>("Multiplier", x => x.Multiplier),
            QueryEngineContext.Column<ExpBoostEvent, double>("Elapsed", x => x.Elapsed.TotalSeconds),
            QueryEngineContext.Column<ExpBoostEvent, double>("Duration", x => x.Duration.TotalSeconds),
            QueryEngineContext.Column<ExpBoostEvent, double>("TimeLeft", x => x.TimeLeft.TotalSeconds),
            QueryEngineContext.Column<ExpBoostEvent, string>("StartTime", x => x.StartTime.ToString()),
            QueryEngineContext.Column<ExpBoostEvent, string>("EndTime", x => x.EndTime.ToString())
        ).HasOnlyOneRow();

        context.Register("dungeon", () => new[] { gm.Dungeons },
            QueryEngineContext.Column<DungeonManager, bool>("Started", x => x.Started),
            QueryEngineContext.Column<DungeonManager, float>("SecondsUntilStart", x => x.SecondsUntilStart),
            QueryEngineContext.Column<DungeonManager, string>("Name", x => x.PlaceName ?? ""),
            QueryEngineContext.Column<DungeonManager, int>("Room", x => GateRoom(x)),
            QueryEngineContext.Column<DungeonManager, int>("Players", x => x.GetPlayerCount()),
            QueryEngineContext.Column<DungeonManager, int>("PlayersAlive", x => x.GetAlivePlayerCount()),
            QueryEngineContext.Column<DungeonManager, int>("Enemies", x => x.GetEnemyCount()),
            QueryEngineContext.Column<DungeonManager, int>("EnemiesAlive", x => x.GetAliveEnemyCount()),
            QueryEngineContext.Column<DungeonManager, double>("Elapsed", x => x.Started ? x.Elapsed.TotalSeconds : 0),
            QueryEngineContext.Column<DungeonManager, int>("Count", x => x.Counter),
            // the gate's guardian or the old dungeon's boss (the old Boss is empty in a gate)
            QueryEngineContext.Column<DungeonManager, string>("Boss.Name", x => x.Gate != null ? x.Gate.BossName : x.BossEnemy ? x.BossEnemy.Name : ""),
            QueryEngineContext.Column<DungeonManager, int>("Boss.Health", x => x.BossEnemy ? x.BossEnemy.Stats.Health.CurrentValue : 0),
            QueryEngineContext.Column<DungeonManager, int>("Boss.MaxHealth", x => x.BossEnemy ? x.BossEnemy.Stats.Health.MaxValue : 0),
            QueryEngineContext.Column<DungeonManager, float>("Boss.HealthPercent", x => x.BossEnemy ? x.BossEnemy.Stats.HealthPercent : 0f),
            QueryEngineContext.Column<DungeonManager, int>("Boss.CombatLevel", x => x.BossLevel),
            QueryEngineContext.Column<DungeonManager, bool>("InBossFight", x => x.InBossFight),

            // v0.9.8: dungeons are tower gates
            QueryEngineContext.Column<DungeonManager, bool>("IsGate", x => x.Gate != null),
            QueryEngineContext.Column<DungeonManager, string>("Gate.Rank", x => x.Gate?.Gate.RankName ?? ""),
            QueryEngineContext.Column<DungeonManager, string>("Gate.Goal", x => x.Gate?.Gate.Goal.ToString() ?? ""),
            QueryEngineContext.Column<DungeonManager, bool>("Gate.Red", x => x.Gate != null && x.Gate.Gate.Red),
            QueryEngineContext.Column<DungeonManager, int>("Gate.Level", x => x.Gate?.Gate.Level ?? 0),
            QueryEngineContext.Column<DungeonManager, string>("Gate.Phase", x => x.Gate?.Phase.ToString() ?? ""),
            QueryEngineContext.Column<DungeonManager, int>("Gate.Wave", x => x.Gate?.Wave ?? 0),
            QueryEngineContext.Column<DungeonManager, int>("Gate.Waves", x => x.Gate?.Waves ?? 0),
            QueryEngineContext.Column<DungeonManager, int>("Gate.ChestsOpened", x => x.Gate?.ChestsOpened ?? 0),
            QueryEngineContext.Column<DungeonManager, int>("Gate.Chests", x => x.Gate?.ChestCount ?? 0),
            QueryEngineContext.Column<DungeonManager, float>("Gate.RaceSecondsLeft", x => x.Gate?.RaceSecondsLeft ?? 0f),
            QueryEngineContext.Column<DungeonManager, float>("Gate.RedSecondsLeft", x => x.Gate?.RedSecondsLeft ?? 0f),
            QueryEngineContext.Column<DungeonManager, string>("Progress", x => x.Gate?.Progress ?? "")
        ).HasOnlyOneRow();

        context.Register("raid", () => new[] { gm.Raid },
            QueryEngineContext.Column<RaidManager, bool>("Started", x => x.Started),
            QueryEngineContext.Column<RaidManager, int>("Players", x => x.GetPlayerCount()),
            QueryEngineContext.Column<RaidManager, float>("TimeLeft", x => x.Started ? x.SecondsLeft : 0f),
            QueryEngineContext.Column<RaidManager, int>("Count", x => x.Counter),
            QueryEngineContext.Column<RaidManager, string>("Name", x => x.Started || x.BossEnemy ? x.EventName ?? "" : ""),

            // the break's guardian or the classic raid boss (the old Boss is empty in a break)
            QueryEngineContext.Column<RaidManager, string>("Boss.Name", x => x.BossEnemy ? x.BossEnemy.Name : ""),
            QueryEngineContext.Column<RaidManager, int>("Boss.Health", x => x.BossEnemy ? x.BossEnemy.Stats.Health.CurrentValue : 0),
            QueryEngineContext.Column<RaidManager, int>("Boss.MaxHealth", x => x.BossEnemy ? x.BossEnemy.Stats.Health.MaxValue : 0),
            QueryEngineContext.Column<RaidManager, float>("Boss.HealthPercent", x => x.BossEnemy ? x.BossEnemy.Stats.HealthPercent : 0f),
            QueryEngineContext.Column<RaidManager, int>("Boss.CombatLevel", x => x.BossLevel),
            QueryEngineContext.Column<RaidManager, string>("Boss.Island", x => x.BossIsland ? x.BossIsland.Identifier : ""),

            // v0.9.8: raids are breaks from the tower
            QueryEngineContext.Column<RaidManager, bool>("IsBreak", x => x.Break != null),
            QueryEngineContext.Column<RaidManager, string>("Break.Rank", x => x.Break?.Gate.RankName ?? ""),
            QueryEngineContext.Column<RaidManager, int>("Break.Stage", x => x.Break?.Stage ?? 0),
            QueryEngineContext.Column<RaidManager, bool>("Break.Calm", x => x.Break != null && x.Break.Calm),
            QueryEngineContext.Column<RaidManager, string>("Break.SpreadIsland", x => x.Break != null && x.Break.SpreadIsland ? x.Break.SpreadIsland.Identifier : ""),
            QueryEngineContext.Column<RaidManager, double>("Break.Elapsed", x => x.Break?.Seconds ?? 0)
        ).HasOnlyOneRow();

        // v0.9.8: the tower climb, its town and the sigils gates bring for it
        context.Register("tower", () => TowerManager.Instance ? new[] { TowerManager.Instance } : Array.Empty<TowerManager>(),
            QueryEngineContext.Column<TowerManager, string>("Phase", x => x.Phase.ToString()),
            QueryEngineContext.Column<TowerManager, int>("Floor", x => TowerDef(x)?.Floor ?? 0),
            QueryEngineContext.Column<TowerManager, int>("Part", x => TowerDef(x)?.Part ?? 0),
            QueryEngineContext.Column<TowerManager, int>("Step", x => x.StreamFloor),
            QueryEngineContext.Column<TowerManager, int>("Steps", x => RavenNest.Combat.Tower.TopFloor),
            QueryEngineContext.Column<TowerManager, string>("Label", x => TowerDef(x)?.Label ?? ""),
            QueryEngineContext.Column<TowerManager, string>("Name", x => TowerDef(x)?.Name ?? ""),
            QueryEngineContext.Column<TowerManager, int>("Level", x => TowerDef(x)?.Level ?? 0),
            QueryEngineContext.Column<TowerManager, bool>("IsFloorBoss", x => TowerDef(x)?.IsFloorBoss ?? false),
            QueryEngineContext.Column<TowerManager, bool>("AllCleared", x => x.AllCleared),
            QueryEngineContext.Column<TowerManager, float>("SecondsLeft", x => x.Phase == TowerManager.TowerPhase.Countdown || x.Phase == TowerManager.TowerPhase.Fight ? x.PhaseSecondsLeft : 0f),
            QueryEngineContext.Column<TowerManager, int>("PlayersOnFloors", x => x.FightingPlayers().Count),
            QueryEngineContext.Column<TowerManager, int>("PlayersInTown", x => x.TownPlayers().Count),
            QueryEngineContext.Column<TowerManager, string>("Town", x => x.StreamTown?.Name ?? ""),
            QueryEngineContext.Column<TowerManager, int>("Sigils.Have", x => { x.NeedsSigils(out var have, out _); return have; }),
            QueryEngineContext.Column<TowerManager, int>("Sigils.Need", x => { x.NeedsSigils(out _, out var need); return need; }),
            QueryEngineContext.Column<TowerManager, string>("Boss.Name", x => TowerDef(x)?.Boss?.Name ?? ""),
            QueryEngineContext.Column<TowerManager, int>("Boss.Health", x => x.FightBoss ? x.FightBoss.Stats.Health.CurrentValue : 0),
            QueryEngineContext.Column<TowerManager, int>("Boss.MaxHealth", x => x.FightBoss ? x.FightBoss.Stats.Health.MaxValue : 0),
            QueryEngineContext.Column<TowerManager, float>("Boss.HealthPercent", x => x.FightBoss ? x.FightBoss.Stats.HealthPercent : 0f),
            QueryEngineContext.Column<TowerManager, int>("Boss.CombatLevel", x => x.FightBoss ? x.FightBoss.Stats.CombatLevel : 0)
        ).HasOnlyOneRow();

        // v0.9.6: Ravebridge, the event island
        context.Register("ravebridge", () => RavebridgeManager.Instance ? new[] { RavebridgeManager.Instance } : Array.Empty<RavebridgeManager>(),
            QueryEngineContext.Column<RavebridgeManager, bool>("Active", x => x.Active),
            QueryEngineContext.Column<RavebridgeManager, bool>("Unlocked", x => RavebridgeManager.Unlocked),
            QueryEngineContext.Column<RavebridgeManager, int>("Players", x => x.Active ? x.PlayerCount : 0),
            QueryEngineContext.Column<RavebridgeManager, string>("Hero", x => x.Active && x.Hero ? x.Hero.Name : ""),
            QueryEngineContext.Column<RavebridgeManager, float>("SecondsLeft", x => x.Active ? x.SecondsLeft : -1f)
        ).HasOnlyOneRow();

        // v0.9.7/v0.9.8: battle pets that are out, one row each
        context.Register("pets", () => gm.Players.GetAllPlayers().Select(p => p ? p.BattlePets.Controller : null).Where(c => c && c.Data != null).ToList(),
            QueryEngineContext.Column<BattlePetController, Guid>("Id", x => x.Data.Id).MakePrimaryKey(),
            QueryEngineContext.Column<BattlePetController, Guid>("OwnerId", x => x.Owner ? x.Owner.Id : Guid.Empty),
            QueryEngineContext.Column<BattlePetController, string>("Owner", x => x.Owner ? x.Owner.Name : ""),
            QueryEngineContext.Column<BattlePetController, string>("Name", x => x.Data.Name ?? ""),
            QueryEngineContext.Column<BattlePetController, string>("Species", x => x.Species?.NameAt(x.Data.Stage) ?? x.Data.Species ?? ""),
            QueryEngineContext.Column<BattlePetController, int>("Stage", x => x.Data.Stage),
            QueryEngineContext.Column<BattlePetController, string>("Role", x => x.Species?.Role.ToString() ?? ""),
            QueryEngineContext.Column<BattlePetController, string>("Element", x => x.Species?.Element.ToString() ?? ""),
            QueryEngineContext.Column<BattlePetController, string>("Tier", x => x.Data.Tier.ToString()),
            QueryEngineContext.Column<BattlePetController, int>("Level", x => x.Data.Level),
            QueryEngineContext.Column<BattlePetController, long>("Experience", x => x.Data.Experience),
            QueryEngineContext.Column<BattlePetController, int>("Health", x => x.Health),
            QueryEngineContext.Column<BattlePetController, int>("MaxHealth", x => x.MaxHealth),
            QueryEngineContext.Column<BattlePetController, bool>("KnockedOut", x => x.KnockedOut)
        );

        // what every character wears, one row per item
        context.Register("equipment", () => gm.Players.GetAllPlayers().Where(p => p && p.Inventory != null).SelectMany(p => p.Inventory.Equipped.Where(i => i != null && i.Item != null)).ToList(),
            QueryEngineContext.Column<GameInventoryItem, Guid>("Id", x => x.InventoryItem != null ? x.InventoryItem.Id : Guid.Empty).MakePrimaryKey(),
            QueryEngineContext.Column<GameInventoryItem, Guid>("PlayerId", x => x.Player ? x.Player.Id : Guid.Empty),
            QueryEngineContext.Column<GameInventoryItem, string>("Player", x => x.Player ? x.Player.Name : ""),
            QueryEngineContext.Column<GameInventoryItem, Guid>("ItemId", x => x.Item.Id),
            QueryEngineContext.Column<GameInventoryItem, string>("Name", x => x.Name ?? x.Item.Name),
            QueryEngineContext.Column<GameInventoryItem, string>("Type", x => x.Item.Type.ToString()),
            QueryEngineContext.Column<GameInventoryItem, string>("Category", x => x.Item.Category.ToString()),
            QueryEngineContext.Column<GameInventoryItem, string>("Skin", x => x.SkinItem != null ? x.SkinItem.Name : ""),
            QueryEngineContext.Column<GameInventoryItem, bool>("Enchanted", x => x.Enchantments != null && x.Enchantments.Count > 0)
        );

        // v0.9.6: the stream's quest (one row while it runs) and the streamer's bounties
        context.Register("streamquest", () => StreamQuests.Active != null ? new[] { StreamQuests.Active } : Array.Empty<StreamQuestInfo>(),
            QueryEngineContext.Column<StreamQuestInfo, string>("Text", x => StreamQuests.Text(x)),
            QueryEngineContext.Column<StreamQuestInfo, string>("Objective", x => x.Objective ?? ""),
            QueryEngineContext.Column<StreamQuestInfo, long>("Amount", x => x.Amount),
            QueryEngineContext.Column<StreamQuestInfo, long>("Progress", x => x.Progress),
            QueryEngineContext.Column<StreamQuestInfo, float>("Percent", x => x.Amount > 0 ? (float)Math.Min(1.0, (double)x.Progress / x.Amount) : 0f),
            QueryEngineContext.Column<StreamQuestInfo, int>("MinutesLeft", x => StreamQuests.MinutesLeft(x)),
            QueryEngineContext.Column<StreamQuestInfo, string>("TimeLeft", x => StreamQuests.TimeLeft(x)),
            QueryEngineContext.Column<StreamQuestInfo, int>("Helpers", x => x.Helpers),
            QueryEngineContext.Column<StreamQuestInfo, string>("TopHelper", x => x.TopHelpers != null && x.TopHelpers.Length > 0 ? x.TopHelpers[0].Name ?? "" : ""),
            QueryEngineContext.Column<StreamQuestInfo, string>("Reward", x => StreamQuests.Reward(x))
        ).HasOnlyOneRow();

        context.Register("bounties", () => StreamerQuests.Latest?.Quests?.Where(q => q != null && q.State == 1).ToList() ?? new List<StreamerQuestInfo>(),
            QueryEngineContext.Column<StreamerQuestInfo, Guid>("Id", x => x.Id).MakePrimaryKey(),
            QueryEngineContext.Column<StreamerQuestInfo, string>("Name", x => StreamerQuests.Title(x)),
            QueryEngineContext.Column<StreamerQuestInfo, string>("Text", x => StreamerQuests.Text(x)),
            QueryEngineContext.Column<StreamerQuestInfo, long>("Amount", x => x.Amount),
            QueryEngineContext.Column<StreamerQuestInfo, long>("Progress", x => x.Progress),
            QueryEngineContext.Column<StreamerQuestInfo, int>("Winners", x => x.Winners),
            QueryEngineContext.Column<StreamerQuestInfo, int>("Claimed", x => x.Claimed),
            QueryEngineContext.Column<StreamerQuestInfo, int>("Helpers", x => x.Helpers),
            QueryEngineContext.Column<StreamerQuestInfo, string>("Reward", x => StreamerQuests.Reward(x))
        );

        // v0.9.8.4: the banana island (abrokecube on Discord, 2026-12-12): the pile, a pirate raid and a treasure hunt
        context.Register("mangrove", () => new[] { gm },
            QueryEngineContext.Column<GameManager, int>("Bananas", x => UnityEngine.Mathf.FloorToInt(BananaPile.Amount)),
            QueryEngineContext.Column<GameManager, int>("BananasMost", x => (int)BananaPile.Most),
            QueryEngineContext.Column<GameManager, string>("BananaMood", x => BananaPile.Current.ToString()),
            QueryEngineContext.Column<GameManager, bool>("Pirates.Running", x => PirateRaid.Running),
            QueryEngineContext.Column<GameManager, string>("Pirates.Phase", x => PirateRaid.Running ? PirateRaid.CurrentPhase.ToString() : ""),
            QueryEngineContext.Column<GameManager, int>("Pirates.Wave", x => PirateRaid.Running ? PirateRaid.CurrentWave : 0),
            QueryEngineContext.Column<GameManager, int>("Pirates.Waves", x => PirateRaid.Waves),
            QueryEngineContext.Column<GameManager, int>("Pirates.Left", x => PirateRaid.Running ? PirateRaid.PiratesLeft : 0),
            QueryEngineContext.Column<GameManager, int>("Pirates.Kills", x => PirateRaid.Running ? PirateRaid.Kills : 0),
            QueryEngineContext.Column<GameManager, int>("Pirates.Through", x => PirateRaid.Running ? PirateRaid.Through : 0),
            QueryEngineContext.Column<GameManager, int>("Pirates.ThroughToLose", x => PirateRaid.ThroughToLose),
            QueryEngineContext.Column<GameManager, float>("Pirates.SecondsLeft", x => PirateRaid.Running ? PirateRaid.PhaseSecondsLeft : 0f),
            QueryEngineContext.Column<GameManager, string>("Pirates.Hero", x => PirateRaid.Running ? PirateRaid.HeroName : ""),
            QueryEngineContext.Column<GameManager, bool>("Treasure.Running", x => TreasureHunt.Running),
            QueryEngineContext.Column<GameManager, string>("Treasure.Finder", x => TreasureHunt.Running ? TreasureHunt.FinderName : ""),
            QueryEngineContext.Column<GameManager, int>("Treasure.Diggers", x => TreasureHunt.Running ? TreasureHunt.Diggers : 0),
            QueryEngineContext.Column<GameManager, int>("Treasure.Digging", x => TreasureHunt.Running ? TreasureHunt.Digging : 0),
            QueryEngineContext.Column<GameManager, float>("Treasure.Progress", x => TreasureHunt.Running ? TreasureHunt.Progress : 0f)
        ).HasOnlyOneRow();

        // v0.9.6: the weather over the islands
        context.Register("weather", () => new[] { gm },
            QueryEngineContext.Column<GameManager, string>("Current", x => Weather.Current.ToString()),
            QueryEngineContext.Column<GameManager, string>("Coming", x => Weather.Coming.ToString()),
            QueryEngineContext.Column<GameManager, bool>("Enabled", x => Weather.Enabled && !Weather.Suppressed),
            QueryEngineContext.Column<GameManager, float>("Rain", x => Weather.Rain),
            QueryEngineContext.Column<GameManager, float>("Storm", x => Weather.Storm),
            QueryEngineContext.Column<GameManager, float>("Wetness", x => Weather.Wetness),
            // v0.9.8.3: the winter festival's snow
            QueryEngineContext.Column<GameManager, float>("Snowfall", x => Weather.Snowfall),
            QueryEngineContext.Column<GameManager, float>("SnowCover", x => Weather.SnowCover)
        ).HasOnlyOneRow();

        context.Register("settings", () => new[] { PlayerSettings.Instance },
            QueryEngineContext.Column<PlayerSettings, int>("Game.PlayerCacheExpiryTimeIndex", x => x.PlayerCacheExpiryTime.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, float>("Game.CameraRotationSpeed", x => x.CameraRotationSpeed.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, float>("Game.DayNightTime", x => x.DayNightTime.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Game.DayNightCycleEnabled", x => x.DayNightCycleEnabled.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Game.RealTimeDayNightCycle", x => x.RealTimeDayNightCycle.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Game.AutoKickAfkPlayers", x => x.AutoKickAfkPlayers.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Game.LocalBotServerDisabled", x => x.LocalBotServerDisabled.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Game.AlertExpiredStateCacheInChat", x => x.AlertExpiredStateCacheInChat.GetValueOrDefault()),

            QueryEngineContext.Column<PlayerSettings, bool>("Game.CanObserveEmptyIslands", x => x.CanObserveEmptyIslands.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, int>("Game.PlayerBoostRequirement", x => x.PlayerBoostRequirement.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, int>("Game.ItemDropMessageType", x => x.ItemDropMessageType.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, int>("Game.PathfindingQualitySettings", x => x.PathfindingQualitySettings.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, int>("Game.LocalBotPort", x => x.LocalBotPort.GetValueOrDefault()),

            QueryEngineContext.Column<PlayerSettings, float>("Game.IslandObserveSeconds", x => x.IslandObserveSeconds),

            QueryEngineContext.Column<PlayerSettings, float>("Sound.MusicVolume", x => x.MusicVolume.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, float>("Sound.RaidHornVolume", x => x.RaidHornVolume.GetValueOrDefault()),

            QueryEngineContext.Column<PlayerSettings, bool>("UI.PlayerNamesVisible", x => x.PlayerNamesVisible.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, float>("UI.PlayerListSize", x => x.PlayerListSize.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, float>("UI.PlayerListScale", x => x.PlayerListScale.GetValueOrDefault()),

            QueryEngineContext.Column<PlayerSettings, int>("Graphics.QualityLevel", x => x.QualityLevel.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, float>("Graphics.DPIScale", x => x.DPIScale.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Graphics.PotatoMode", x => x.PotatoMode.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Graphics.AutoPotatoMode", x => x.AutoPotatoMode.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("Graphics.PostProcessing", x => x.PostProcessing.GetValueOrDefault()),

            QueryEngineContext.Column<PlayerSettings, bool>("QueryEngine.Enabled", x => x.QueryEngineEnabled.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, bool>("QueryEngine.AlwaysReturnArray", x => x.QueryEngineAlwaysReturnArray.GetValueOrDefault()),
            QueryEngineContext.Column<PlayerSettings, string>("QueryEngine.ApiPrefix", x => x.QueryEngineApiPrefix),

            QueryEngineContext.Column<PlayerSettings, bool>("StreamLabels.Enabled", x => x.StreamLabels.Enabled),
            QueryEngineContext.Column<PlayerSettings, bool>("StreamLabels.SaveTextFiles", x => x.StreamLabels.SaveTextFiles),
            QueryEngineContext.Column<PlayerSettings, bool>("StreamLabels.SaveJsonFiles", x => x.StreamLabels.SaveJsonFiles),

            QueryEngineContext.Column<PlayerSettings, float>("PlayerObserveSeconds.Default", x => x.PlayerObserveSeconds.Default),
            QueryEngineContext.Column<PlayerSettings, float>("PlayerObserveSeconds.Subscriber", x => x.PlayerObserveSeconds.Subscriber),
            QueryEngineContext.Column<PlayerSettings, float>("PlayerObserveSeconds.Moderator", x => x.PlayerObserveSeconds.Moderator),
            QueryEngineContext.Column<PlayerSettings, float>("PlayerObserveSeconds.Vip", x => x.PlayerObserveSeconds.Vip),

            QueryEngineContext.Column<PlayerSettings, float>("PlayerObserveSeconds.Broadcaster", x => x.PlayerObserveSeconds.Broadcaster),
            QueryEngineContext.Column<PlayerSettings, float>("PlayerObserveSeconds.OnSubcription", x => x.PlayerObserveSeconds.OnSubcription),
            QueryEngineContext.Column<PlayerSettings, float>("PlayerObserveSeconds.OnCheeredBits", x => x.PlayerObserveSeconds.OnCheeredBits),
            QueryEngineContext.Column<PlayerSettings, bool>("Loot.IncludeOrigin", x => x.Loot.IncludeOrigin)

        ).HasOnlyOneRow();


        gm.Islands.EnsureIslands();

        var islandColumns = new List<SqlPipeDataContextRowColumn<IslandController>>
        {
            QueryEngineContext.Column<IslandController, string>("Name", x => x.Identifier).MakePrimaryKey(),
            QueryEngineContext.Column<IslandController, int>("Players", x => x.GetPlayerCount()),
            QueryEngineContext.Column<IslandController, int>("Level.Skill", x => {
                if (x.Island == Island.Home) return 1;
                var chunks = gm.Chunks.GetChunks(x);
                if (chunks.Count == 0) return -1;
                return chunks.Max(x => x.RequiredSkilllevel);
            }),
            QueryEngineContext.Column<IslandController, int>("Level.Combat", x => {
                var chunks = gm.Chunks.GetChunks(x);
                if (x.Island == Island.Home) return 1;
                if (chunks.Count == 0) return -1;
                return chunks.Max(x => x.RequiredCombatLevel);
            }),
            // SqlPipeDataContext.Column<IslandController, int>("Level.Skill", x => x.),
        };

        //var requirements = gm.GetLevelRequirements();
        //foreach (var req in requirements)
        //{
        //    req.Skills
        //}

        context.Register("islands", () => gm.Islands.All, islandColumns.ToArray());
        // v0.9.8.3: the meters of the current or last dungeon run (a gate) and tower boss fight, one row per player who
        // did something in it, as the meters window shows them (abrokecube on Discord, 2026-12-06)
        context.Register("meters", MeterRows,
            QueryEngineContext.Column<MeterRow, string>("Fight", x => x.Fight),
            QueryEngineContext.Column<MeterRow, string>("Title", x => x.Meter.Title ?? ""),
            QueryEngineContext.Column<MeterRow, bool>("Running", x => x.Meter.Running),
            QueryEngineContext.Column<MeterRow, double>("Seconds", x => System.Math.Round(x.Meter.Duration, 1)),
            QueryEngineContext.Column<MeterRow, Guid>("PlayerId", x => x.Entry.PlayerId),
            QueryEngineContext.Column<MeterRow, string>("Player", x => x.Entry.Name ?? ""),
            QueryEngineContext.Column<MeterRow, string>("Style", x => x.Entry.Style.ToString()),
            QueryEngineContext.Column<MeterRow, long>("Damage", x => x.Entry.Damage),
            QueryEngineContext.Column<MeterRow, long>("Healing", x => x.Entry.Healing),
            QueryEngineContext.Column<MeterRow, long>("Taken", x => x.Entry.Taken),
            QueryEngineContext.Column<MeterRow, double>("DPS", x => PerSecond(x.Entry.Damage, x.Meter)),
            QueryEngineContext.Column<MeterRow, double>("HPS", x => PerSecond(x.Entry.Healing, x.Meter)),
            QueryEngineContext.Column<MeterRow, double>("DamageShare", x => x.Meter.TotalDamage > 0 ? System.Math.Round(100.0 * x.Entry.Damage / x.Meter.TotalDamage, 1) : 0.0)
        );

        context.Register("tables", context.GetTables, context.GetColumns());

        return context;
    }

    /// <summary>One player's line on a fight's meter (the meters table).</summary>
    private sealed class MeterRow
    {
        public string Fight;
        public CombatMeter Meter;
        public CombatMeter.Entry Entry;
    }

    // the dungeon run's meter first, then the tower boss fight's; a meter that never ran has no rows
    private static IEnumerable<MeterRow> MeterRows()
    {
        var rows = new List<MeterRow>();
        void Add(string fight, CombatMeter meter)
        {
            if (meter.RunId == 0) return;
            foreach (var e in meter.Entries) if (e != null) rows.Add(new MeterRow { Fight = fight, Meter = meter, Entry = e });
        }
        Add("dungeon", CombatMeter.Dungeon);
        Add("tower", CombatMeter.Tower);
        return rows;
    }

    private static double PerSecond(long amount, CombatMeter meter)
    {
        var seconds = meter.Duration;
        return seconds >= 1f ? System.Math.Round(amount / seconds, 1) : 0.0;
    }

    private static BattlePet ActivePet(PlayerController player)
    {
        var pet = player.BattlePets.Controller;
        return pet && pet.Data != null ? pet.Data : null;
    }

    /// <summary>The tower part the character is on, none in a tower town or outside.</summary>
    private static RavenNest.Combat.TowerFloorDefinition TowerPartOf(PlayerController p) =>
        p.towerHandler != null && p.towerHandler.InTower && p.towerHandler.Floor ? p.towerHandler.Floor.Definition : null;

    /// <summary>The tower town the character is in, none elsewhere.</summary>
    private static RavenNest.Combat.TowerTownDefinition TowerTownOf(PlayerController p) =>
        p.towerHandler != null && p.towerHandler.InTown ? p.towerHandler.Town.Town : null;

    /// <summary>Auto joins left: -1 for always (!auto ... on), 0 for off.</summary>
    private static int AutoCount(int counter) => counter == int.MaxValue ? -1 : System.Math.Max(0, counter);

    /// <summary>The climb's part now: the loaded one, or the stream's next when none is.</summary>
    private static RavenNest.Combat.TowerFloorDefinition TowerDef(TowerManager tower) =>
        tower.CurrentFloor > 0 ? tower.Definition : tower.State != null && !tower.AllCleared ? RavenNest.Combat.Tower.Get(tower.StreamFloor) : null;

    /// <summary>The room a gate's group is in (its route), or the old dungeon's room.</summary>
    private static int GateRoom(DungeonManager dungeons)
    {
        var gate = dungeons.Gate;
        if (gate == null) return dungeons.Dungeon ? dungeons.Dungeon.CurrentRoomIndex : 0;
        var floor = gate.Floor;
        var route = floor && floor.Route && floor.Route.Valid ? floor.Route : null;
        return route ? UnityEngine.Mathf.Min(route.Active + 1, route.FightingRooms) : 0;
    }

    public static void OnExit()
    {

#if UNITY_EDITOR
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
#endif

        if (Server != null)
        {
            Server.Dispose();
            Shinobytes.Debug.Log("PipeSQL Stopped");
        }
    }
}
