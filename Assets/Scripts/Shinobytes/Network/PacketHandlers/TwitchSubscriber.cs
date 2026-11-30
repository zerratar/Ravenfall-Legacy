
public class TwitchSubscriber : ChatBotCommandHandler<UserSubscriptionEvent>
{
    public TwitchSubscriber(
        GameManager game,
        RavenBotConnection server,
        PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(UserSubscriptionEvent data, GameMessage gm, GameClient client)
    {
        // for the subscriber's or gifter's loyalty with the streamer, as with cheers (TwitchCheerer); "X is gifting 15
        // subs" is not one more, the 15 gifts come on their own
        if (client != null && client != Game.RavenBot.Remote && data.MassGiftCount <= 0) Game.RavenNest.EnqueueLoyaltyUpdate(data);
        Game.Twitch.OnSubscribe(data);
    }
}