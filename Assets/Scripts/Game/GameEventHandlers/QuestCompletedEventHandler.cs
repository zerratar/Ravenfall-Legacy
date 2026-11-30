using RavenNest.Models;
using RavenNest.SDK.Endpoints;

/// <summary>
/// A player finished a quest (the server counted it and paid the coins): the coins show here too, the experience
/// is added here (the game's skills are what get saved), and the player hears about it in chat. For a chain, every
/// step finished comes here too, with the chain at its next step; the last one pays out, gives the title, and may
/// unlock the chain's decor piece for the village, which the whole chat hears.
/// </summary>
public class QuestCompletedEventHandler : GameEventHandler<QuestCompleted>
{
    public override void Handle(GameManager gameManager, QuestCompleted data)
    {
        var player = gameManager.Players.GetPlayerById(data.CharacterId);
        var quest = data.Quest;
        if (!player || quest == null)
        {
            return;
        }

        var bot = gameManager.RavenBot;
        if (quest.Kind == 3 && quest.State == 1)
        {
            // a chain's step: on to the next
            var story = QuestChat.Story(quest.Key, quest.Step);
            bot.SendReply(player, Localization.MSG_QUEST_STEP_DONE, QuestChat.ChainName(quest.Key), quest.Step + 1, quest.Steps, story, QuestChat.Task(quest));
            QuestChat.Say(gameManager, player, story, quest.Key);
            // the honest woodcutter's questions: the spirit of the spring rises with the next axe
            SpringSpirit.StepBegan(player, quest.Key, quest.Step);
            return;
        }

        // the reward coins: the server's coin update (ResourceUpdate) brings the new amount; changing it here too raced that update
        // the experience: none when the reward skill is at the top level; the server gave experience books for it
        // then (the inventory feed brings them), and the reply says how to read one
        if (quest.RewardExp > 0) player.GetSkill((Skill)quest.RewardSkill)?.AddExp(quest.RewardExp);

        switch (quest.Kind)
        {
            case 3:
                bot.SendReply(player, Localization.MSG_QUEST_CHAIN_COMPLETE, QuestChat.ChainName(quest.Key), QuestChat.Ending(quest.Key),
                    QuestChat.Reward(quest), QuestChat.TitleText(quest.RewardTitle));
                // a chain's ending fills its message: the book's how-to goes in one of its own
                var books = QuestChat.BooksOf(quest);
                if (books != null)
                {
                    var maxed = (Skill)quest.RewardSkill;
                    bot.SendReply(player, Localization.MSG_QUEST_BOOK_HINT, Localization.SkillName(maxed), books.Key, ExperienceBooks.SkillNames(books, maxed));
                }
                QuestChat.Say(gameManager, player, QuestChat.Ending(quest.Key), quest.Key);
                if (quest.Key == SpringSpirit.Chain) SpringSpirit.Honest(player);
                if (!string.IsNullOrEmpty(data.DecorUnlocked))
                {
                    var decor = gameManager.Village ? gameManager.Village.Decor : null;
                    bot.Announce(Localization.MSG_QUEST_DECOR_UNLOCKED, player.PlayerName, QuestChat.ChainName(quest.Key),
                        decor ? decor.NameOf(data.DecorUnlocked) : Localization.DecorName(data.DecorUnlocked, data.DecorUnlocked));
                    if (decor) _ = decor.LoadAsync();
                }
                break;
            case 2:
                bot.SendReply(player, Localization.MSG_QUEST_SEASONAL_COMPLETED, QuestChat.SeasonOf(quest), QuestChat.Text(quest), QuestChat.RewardGiven(quest));
                break;
            case 1:
                bot.SendReply(player, Localization.MSG_QUEST_WEEKLY_COMPLETED, QuestChat.Text(quest), QuestChat.RewardGiven(quest));
                break;
            default:
                bot.SendReply(player, Localization.MSG_QUEST_COMPLETED, QuestChat.Text(quest), QuestChat.RewardGiven(quest), data.Streak);
                break;
        }
    }
}
