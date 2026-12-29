using RavenNest.Models;

/// <summary>
/// A player joined or left a clan, or got another rank, on the website (or in chat, where the command has done it
/// already and nothing is left to do): their name tag, cape and clan bonuses follow at once.
/// </summary>
public class ClanMembershipChangedEventHandler : GameEventHandler<ClanMembershipChanged>
{
    public override void Handle(GameManager gameManager, ClanMembershipChanged data)
    {
        if (data == null) return;
        var player = gameManager.Players.GetPlayerById(data.CharacterId);
        if (!player || !player.clanHandler) return;

        var clan = player.clanHandler;
        if (data.Clan == null)
        {
            if (clan.InClan) clan.Leave();
            return;
        }

        if (!clan.InClan || clan.ClanInfo == null || clan.ClanInfo.Id != data.Clan.Id) clan.Join(data.Clan, data.Role);
        else if (clan.Role?.Id != data.Role?.Id) clan.SetRole(data.Role);
    }
}
