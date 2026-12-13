public class VillageLevelUpEventHandler : GameEventHandler<VillageLevelUp>
{
    public override void Handle(GameManager gameManager, VillageLevelUp data)
    {
        if (data.Experience > 0)
            gameManager.Village.TownHall.SetExp(data.Experience);

        if (data.LevelDelta > 0)
        {
            Shinobytes.Debug.Log($"Congratulations! Village gained {data.LevelDelta} level(s)!");
            gameManager.Village.SetTierByLevel(data.Level);
            gameManager.Village.SetSlotCount(data.HouseSlots);
        }

        // a milestone past 400: the server paid the village (its VillageInfo brings the amounts) and a decor piece unlocked
        if (data.Milestones != null && data.Milestones.Length > 0)
        {
            foreach (var m in data.Milestones)
            {
                if (m == null) continue;
                gameManager.RavenBot.Announce(Localization.MSG_VILLAGE_MILESTONE, m.Level, StoryLog.Number(m.Coins), StoryLog.Number(m.Resources), m.Name);
            }
            var decor = gameManager.Village ? gameManager.Village.Decor : null;
            if (decor && decor.Loaded) _ = decor.RefreshPiecesAsync();
        }
    }
}
