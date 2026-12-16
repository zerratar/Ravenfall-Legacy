using RavenNest.Models;
using System;
using System.Linq;

public class FerryTravel : ChatBotCommandHandler<string>
{
    public FerryTravel(
         GameManager game,
         RavenBotConnection server,
         PlayerManager playerManager)
      : base(game, server, playerManager)
    {
    }

    public override void Handle(string data, GameMessage gm, GameClient client)
    {
        var cmdPlayer = PlayerManager.GetPlayer(gm.Sender);
        if (!cmdPlayer)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        IslandController island = null;
        PlayerController player = cmdPlayer;
        var islandName = WithoutFillers(data);

        // check if islandName is a player eg. !sail zerratar, this should enforce zerratar to train sailing

        var playerName = "";
        var otherPlayer = false;

        var targetPlayer = PlayerManager.GetPlayerByName(islandName);
        if (targetPlayer != null)
        {
            if (player.IsGameAdmin || player.IsGameModerator || player.IsBroadcaster || player.IsModerator || targetPlayer.UserId == cmdPlayer.UserId)
            {
                Embark(gm, client, targetPlayer);
                return;
            }

            client.SendReply(gm, Localization.MSG_FERRY_SAIL_NO_PERMISSION);
            return;
        }

        if (islandName.Contains(' '))
        {
            var parts = islandName.Split(' ');
            islandName = parts[0];
            playerName = parts[1];

            island = Game.Islands.Find(islandName);
            if (!island || !island.Sailable)
            {
                playerName = parts[0];
                islandName = parts[1];
                island = Game.Islands.Find(islandName);
            }

            // see if the target islandName is an island, if not switch the islandName and playerName

            // remember we can only do this if we are an administrator.
            if (player.IsGameAdmin || player.IsGameModerator || player.IsBroadcaster || player.IsModerator)
            {
                player = PlayerManager.GetPlayerByName(playerName);
                otherPlayer = true;
            }

            if (!player)
            {
                client.SendReply(gm, Localization.MSG_TRAVEL_NO_SUCH_PLAYER, playerName);
                return;
            }

            player.ResetPlayerControl();
        }

        // if we did not get an island, then we need to find it.
        if (!island || !island.Sailable)
        {
            island = Game.Islands.Find(islandName);
            if (!island && System.Array.Exists(Game.Islands.All, x => x.Locked && x.Identifier.StartsWith(islandName, System.StringComparison.OrdinalIgnoreCase)))
            {
                // the monkeys do not let anyone ashore yet
                client.SendReply(gm, Localization.MSG_TRAVEL_MANGROVE_LOCKED);
                return;
            }
            if (!island || !island.Sailable)
            {
                client.SendReply(gm, Localization.MSG_TRAVEL_NO_SUCH_ISLAND, islandName, string.Join(", ", Game.Islands.All.Where(x => x.Sailable).Select(x => x.Identifier)));
                return;
            }
        }

        if (island == player.Island)
        {
            if (!otherPlayer)
            {
                client.SendReply(gm, Localization.MSG_TRAVEL_ALREADY_ON_ISLAND);
            }
            return;
        }

        if (player.InRavebridge)
        {
            client.SendReply(gm, Localization.MSG_RAVEBRIDGE_BLOCKED);
            return;
        }

        if (player.streamRaidHandler.InWar)
        {
            if (!otherPlayer)
            {
                client.SendReply(gm, Localization.MSG_TRAVEL_WAR);
            }
            return;
        }

        if (player.arenaHandler.InArena && !otherPlayer)
        {
            if (!Game.Arena.Leave(player))
            {
                client.SendReply(gm, Localization.MSG_TRAVEL_ARENA);
                return;
            }
        }

        if (player.duelHandler.InDuel)
        {
            if (!otherPlayer) client.SendReply(gm, Localization.MSG_TRAVEL_DUEL);
            return;
        }

        if (player.IsAway)
        {
            if (!otherPlayer) client.SendReply(gm, player.AwayReply(Localization.MSG_TRAVEL_DUNGEON));
            return;
        }

        if (player.onsenHandler.InOnsen)
        {
            if (!otherPlayer) player.onsenHandler.Exit();
        }

        if (player.raidHandler)
        {
            if (!otherPlayer) Game.Raid.Leave(player);
        }

        player.ferryHandler.Embark(island);
    }

    /// <summary>
    ///     "to eldara" and "to the tower" mean eldara and tower. An island is found by the start of its name, so the "to"
    ///     alone was taken for Tower and sent people there.
    /// </summary>
    public static string WithoutFillers(string destination)
    {
        var words = (destination ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words.Count > 1 && words[0].Equals("to", StringComparison.OrdinalIgnoreCase)) words.RemoveAt(0);
        if (words.Count > 1 && words[0].Equals("the", StringComparison.OrdinalIgnoreCase)) words.RemoveAt(0);
        return string.Join(" ", words);
    }

    private void Embark(GameMessage gm, GameClient client, PlayerController player)
    {
        if (!player.ferryHandler)
        {
            return;
        }

        // away in the tower or a dungeon: the ferry cannot take them from there (it pinned them out at sea while they
        // fought on in the tower)
        if (player.IsAway)
        {
            client.SendReply(gm, player.AwayReply(Localization.MSG_TRAVEL_DUNGEON));
            return;
        }

        if (player.ferryHandler.Embarking)
        {
            client.SendReply(gm, Localization.MSG_FERRY_ALREADY_WAITING);
            return;
        }
        if (player.ferryHandler.OnFerry)
        {
            client.SendReply(gm, Localization.MSG_FERRY_ALREADY_ON);
            return;
        }

        player.ClearTask();
        player.ferryHandler.Embark();

        if (!Game.HasMessageFilter("TrainWarning"))
            client.SendReply(gm, Localization.MSG_FERRY_TRAIN_SAIL);
    }
}
