using RavenNest.Models;
using System;
using System.Linq;

public class FerryEnter : ChatBotCommandHandler
{
    public FerryEnter(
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

        if (player.InRavebridge)
        {
            client.SendReply(gm, Localization.MSG_RAVEBRIDGE_BLOCKED);
            return;
        }

        if (!player.ferryHandler)
        {
            return;
        }

        // not from the tower or a dungeon, as !travel: it cleared the task and set them waiting for a ferry that
        // cannot come there, and they stood still until they left
        if (player.IsAway)
        {
            client.SendReply(gm, player.AwayReply(Localization.MSG_TRAVEL_DUNGEON));
            return;
        }

        // at anchor on their own boat: weigh anchor and wander on
        if (player.ferryHandler.OnOwnBoat)
        {
            player.ferryHandler.Embark();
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
