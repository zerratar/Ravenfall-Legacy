using RavenNest.Models;

public class DungeonForce : ChatBotCommandHandler
{
    public DungeonForce(
        GameManager game,
        RavenBotConnection server,
        PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override async void Handle(GameMessage gm, GameClient client)
    {
        try
        {
            var plr = PlayerManager.GetPlayer(gm.Sender);
            if (!plr)
            {
                client.SendReply(gm, Localization.MSG_NOT_PLAYING);
                return;
            }

            // a scroll used by hand skips the event cooldown, so it always goes before auto use (ScrollEventStarter)
            var result = await ScrollEventStarter.StartDungeonAsync(Game, plr, false, joined =>
                client.SendReply(gm, joined ? Localization.MSG_DUNGEON_FORCE_USED_JOINED : Localization.MSG_DUNGEON_FORCE_USED));

            switch (result)
            {
                case ScrollStartResult.Disabled: client.SendReply(gm, Localization.MSG_DUNGEON_FORCE_DISABLED); break;
                case ScrollStartResult.Busy: client.SendReply(gm, Localization.MSG_DUNGEON_FORCE_BUSY); break;
                case ScrollStartResult.AlreadyActive: client.SendReply(gm, Localization.MSG_DUNGEON_FORCE_ALREADY_ACTIVE); break;
                case ScrollStartResult.OtherBusy: client.SendReply(gm, Localization.MSG_DUNGEON_FORCE_RAID_BUSY); break;
                case ScrollStartResult.OtherActive: client.SendReply(gm, Localization.MSG_DUNGEON_START_FAILED_RAID); break;
                case ScrollStartResult.War: client.SendReply(gm, Localization.MSG_DUNGEON_START_FAILED_WAR); break;
                case ScrollStartResult.TryLater: client.SendReply(gm, Localization.MSG_DUNGEON_FORCE_TRY_LATER); break;
                case ScrollStartResult.NoScrolls: client.SendReply(gm, Localization.MSG_DUNGEON_FORCE_NO_SCROLLS); break;
                case ScrollStartResult.ServerError: client.SendReply(gm, Localization.MSG_EVENT_SCROLL_SERVER_ERROR); break;
                case ScrollStartResult.Failed: client.SendReply(gm, Localization.MSG_DUNGEON_FORCE_FAILED); break;
            }
        }
        catch (System.Exception exc)
        {
            Shinobytes.Debug.LogError("DungeonForce.Handle: " + exc);
        }
    }
}
