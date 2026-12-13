using Shinobytes.Linq;
public class IslandInfo : ChatBotCommandHandler
{
    public IslandInfo(
       GameManager game,
       RavenBotConnection server,
       PlayerManager playerManager)
       : base(game, server, playerManager)
    {
    }

    public override void Handle(GameMessage gm, GameClient client)
    {
        var player = PlayerManager.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        // in the tower: say where in it, not "cannot do that while in the tower" (Lenszel on Twitch, 2026-12-13)
        var tower = player.towerHandler;
        if (tower != null && tower.InTower)
        {
            if (tower.InTown)
            {
                client.SendReply(gm, Localization.MSG_ISLAND_IN_TOWER_TOWN, tower.Town.Town?.Name ?? "");
                return;
            }
            var step = tower.Floor && tower.Floor.Definition != null ? tower.Floor.Definition.Number : 0;
            if (step > 0)
            {
                client.SendReply(gm, Localization.MSG_ISLAND_IN_TOWER, TowerWords.Floor(step), TowerWords.Part(step), TowerWords.FloorName(step));
                return;
            }
        }

        if (player.IsAway)
        {
            client.SendReply(gm, player.AwayReply(Localization.MSG_IN_DUNGEON));
            return;
        }

        if (player.streamRaidHandler.InWar)
        {
            client.SendReply(gm, Localization.MSG_ISLAND_IN_WAR);
            return;
        }

        var islandName = player.Island?.Identifier;
        if (string.IsNullOrEmpty(islandName))
        {
            if (player.ferryHandler.OnFerry)
            {
                var dest = player.ferryHandler.Destination;
                if (dest != null)
                {
                    client.SendReply(gm, Localization.MSG_ISLAND_ON_FERRY_DEST, dest.Identifier);
                }
                else
                {
                    client.SendReply(gm, Localization.MSG_ISLAND_ON_FERRY);
                }
            }
            else
            {

                var moderators = PlayerManager.GetAllModerators();
                if (moderators.Count > 0)
                {
                    var moderator = moderators.Random();
                    client.SendReply(gm, Localization.MSG_ISLAND_STUCK_ASK_MODERATOR, moderator.PlayerName, player.PlayerName);
                }
                else
                {
                    client.SendReply(gm, Localization.MSG_ISLAND_STUCK);
                }
            }
        }
        else
        {
            if (player.IsAway)
            {
                client.SendReply(gm, player.AwayReply(Localization.MSG_ISLAND_INSIDE_DUNGEON));
                return;
            }

            client.SendReply(gm, Localization.MSG_ISLAND, islandName);
        }
    }
}
