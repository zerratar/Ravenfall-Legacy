using RavenNest.Models;
using System;
using System.Linq;

public class UseFerryBoostScroll : ChatBotCommandHandler
{
    public UseFerryBoostScroll(
       GameManager game,
       RavenBotConnection server,
       PlayerManager playerManager)
    : base(game, server, playerManager)
    {
    }

    public override async void Handle(GameMessage gm, GameClient client)
    {
        var player = PlayerManager.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        try
        {
            var ferryScroll = player.Inventory
                .GetInventoryItemsOfCategory(ItemCategory.Scroll)
                .FirstOrDefault(x => x.Name.Contains("ferry", StringComparison.OrdinalIgnoreCase));

            if (ferryScroll == null)
            {
                client.SendReply(gm, Localization.MSG_FERRY_BOOST_NO_SCROLL);
                return;
            }

            // the same path as !use ferry scroll: a running boost is extended, not reset to 15 minutes (TimedItemUse)
            var outcome = await TimedItemUse.UseAsync(Game, player, ferryScroll);
            client.SendReply(gm, outcome.Message, outcome.Args);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Error using ferry boost scroll: " + exc);
            client.SendReply(gm, Localization.MSG_FERRY_BOOST_ERROR);
            return;
        }
    }
}
