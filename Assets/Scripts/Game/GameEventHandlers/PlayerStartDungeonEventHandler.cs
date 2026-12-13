using RavenNest.Models;

// the server asks a player's scroll to open a dungeon; a stream with dungeons off now says no (ScrollEventStarter)
public class PlayerStartDungeonEventHandler : GameEventHandler<RavenNest.Models.PlayerId>
{
    public override async void Handle(GameManager gameManager, RavenNest.Models.PlayerId data)
    {
        var player = gameManager.Players.GetPlayerById(data.Id);
        if (!player) return;

        try
        {
            await ScrollEventStarter.StartDungeonAsync(gameManager, player, false, null);
        }
        catch (System.Exception exc)
        {
            Shinobytes.Debug.LogError("PlayerStartDungeonEventHandler.Handle: " + exc);
        }
    }
}
