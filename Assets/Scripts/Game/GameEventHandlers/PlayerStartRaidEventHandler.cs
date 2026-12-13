using RavenNest.Models;

// the server asks a player's scroll to start a raid; a stream with raids off now says no (ScrollEventStarter)
public class PlayerStartRaidEventHandler : GameEventHandler<RavenNest.Models.PlayerId>
{
    public override async void Handle(GameManager Game, RavenNest.Models.PlayerId data)
    {
        var player = Game.Players.GetPlayerById(data.Id);
        if (!player) return;

        try
        {
            await ScrollEventStarter.StartRaidAsync(Game, player, true, null);
        }
        catch (System.Exception exc)
        {
            Shinobytes.Debug.LogError("PlayerStartRaidEventHandler.Handle: " + exc);
        }
    }
}
