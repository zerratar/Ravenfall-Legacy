public class ChannelStateChanged : ChatBotCommandHandler<Arguments>
{
    public ChannelStateChanged(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(Arguments data, GameMessage gm, GameClient client)
    {
        if (data.Count < 4)
        {
            return;
        }

        var platform = data.GetArg<string>(0);
        var channelName = data.GetArg<string>(1);
        var inChannel = data.GetArg<bool>(2);

        // one state per platform: Kick chat working while the Twitch join fails (a suspended channel) is not "not in chat"
        Game.RavenBotController.SetInChat(platform, inChannel);

        //if (!inChannel)
        //{
        //    Shinobytes.Debug.LogError("Bot left channel (" + channelName + ")");
        //}
        //else
        //{
        //    Shinobytes.Debug.Log("Bot joined channel (" + channelName + ")");
        //}
    }
}
