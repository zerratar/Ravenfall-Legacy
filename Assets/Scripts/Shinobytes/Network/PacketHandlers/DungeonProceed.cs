using Shinobytes.Linq;

public class DungeonProceed : ChatBotCommandHandler
{
    public DungeonProceed(GameManager game, RavenBotConnection server, PlayerManager playerManager) : base(game, server, playerManager)
    {
    }

    public override void Handle(GameMessage gm, GameClient client)
    {
        if (TryGetPlayer(gm, client, out var player))
        {
            // a game administrator's tool for a stuck fight: anyone else was answered with silence
            if (!player.IsGameAdmin)
            {
                client.SendReply(gm, Localization.MSG_ADMIN_ONLY_SKIP);
                return;
            }

            if (Game.Dungeons && Game.Dungeons.Started && player.IsGameAdmin)
            {
                var dungeonManager = Game.Dungeons;
                var players = dungeonManager.GetPlayers();
                // a gate: everything standing but its guardian; the old dungeon: the room's
                System.Collections.Generic.IReadOnlyList<EnemyController> enemies = dungeonManager.Gate != null ? dungeonManager.GetAliveEnemies().AsList(e => e != dungeonManager.BossEnemy) : dungeonManager.Dungeon.Room.Enemies;
                foreach (var enemy in enemies)
                {
                    var randomPlayer = players.Random();
                    if (!enemy.Stats.IsDead)
                    {
                        enemy.TakeDamage(randomPlayer, enemy.Stats.Health.MaxValue);
                    }
                }

                foreach (var plr in players)
                {
                    plr.ClearTarget();
                }

                Shinobytes.Debug.Log(player.Name + " used their admin powers to proceed in the dungeon.");
            }
        }
    }
}
