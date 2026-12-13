// !auto use (v0.9.8.4a, AutoUseManager): open to everyone, the player's own scrolls and potions. The bot sends the words after
// "use" ("raid scroll 50", "strength potion", "stop", "status", "clear"); an old bot sent only a number, which reads as a count.
public class AutoUse : ChatBotCommandHandler<string>
{
    public AutoUse(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(string query, GameMessage gm, GameClient client)
    {
        var plr = PlayerManager.GetPlayer(gm.Sender);
        if (!plr)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        AutoUseManager.Command(Game, plr, query, gm, client);
    }
}

public class AutoUseStop : ChatBotCommandHandler
{
    public AutoUseStop(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(GameMessage gm, GameClient client)
    {
        var plr = PlayerManager.GetPlayer(gm.Sender);
        if (!plr)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        AutoUseManager.Stop(plr, gm, client);
    }
}

public class AutoUseStatus : ChatBotCommandHandler
{
    public AutoUseStatus(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(GameMessage gm, GameClient client)
    {
        var plr = PlayerManager.GetPlayer(gm.Sender);
        if (!plr)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        AutoUseManager.Status(plr, gm, client);
    }
}
