public class TwitchCheerer : ChatBotCommandHandler<CheerBitsEvent>
{
    public TwitchCheerer(
       GameManager game,
       RavenBotConnection server,
       PlayerManager playerManager)
       : base(game, server, playerManager)
    {
    }

    public override void Handle(CheerBitsEvent data, GameMessage gm, GameClient client)
    {
        // for the cheerer's loyalty with the streamer: the global bot sends it to RavenNest itself, a local bot can't
        // (RavenNest takes those from its own machine only), so from a local bot it goes with the game's session
        if (client != null && client != Game.RavenBot.Remote) Game.RavenNest.EnqueueLoyaltyUpdate(data);
        Game.Twitch.OnCheer(data);
    }
}
