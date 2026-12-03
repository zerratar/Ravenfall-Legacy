using RavenNest.SDK.Endpoints;
using RavenNest.Models;

/// <summary>
/// A player reached an achievement's tier (the server counts them): the player hears which, and the title it gave.
/// The hidden ones announce themselves as secrets.
/// </summary>
public class AchievementReachedEventHandler : GameEventHandler<AchievementReached>
{
    public override void Handle(GameManager gameManager, AchievementReached data)
    {
        var player = gameManager.Players.GetPlayerById(data.CharacterId);
        if (!player)
        {
            return;
        }

        // the streamer can turn these off (Settings, bot messages): the achievement and its title are earned either way
        if (gameManager.HasMessageFilter("Achievement")) return;

        var secret = data.Key == "wrong" || data.Key == "quitter" || data.Key == "nibbled" || data.Key == "treasure"
            || data.Key == "oddities" || data.Key == "penpal" || data.Key == "legend" || data.Key == "notthebell";
        gameManager.RavenBot.SendReply(player, secret ? Localization.MSG_ACHIEVEMENT_SECRET : Localization.MSG_ACHIEVEMENT_REACHED,
            QuestChat.AchievementName(data.Key), QuestChat.Medal(data.Tier), QuestChat.TitleText(data.Title));
    }
}
