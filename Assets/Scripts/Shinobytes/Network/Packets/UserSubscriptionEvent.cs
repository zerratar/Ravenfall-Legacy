public class UserSubscriptionEvent
{
    public string Channel { get; }
    public string UserId { get; }
    public string Platform { get; }
    public string ReceiverUserId { get; }
    public bool IsModerator { get; }
    public bool IsSubscriber { get; }
    public string UserName { get; }
    public string DisplayName { get; }
    public int Months { get; }
    public bool IsNew { get; }
    // the notice's id (bots from 2026-11-30)
    public string EventId { get; }
    // more than 0 on "X is gifting N subs": the N gifts come as events of their own (bots from 2026-11-30)
    public int MassGiftCount { get; }

    public UserSubscriptionEvent(
        string platform,
        string channel,
        string userId,
        string userName,
        string displayName,
        string receiverUserId,
        bool isModerator,
        bool isSubscriber,
        int months,
        bool isNew,
        string eventId = null,
        int massGiftCount = 0)
    {
        Platform = platform;
        Channel = channel;
        UserId = userId;
        ReceiverUserId = receiverUserId;
        IsModerator = isModerator;
        IsSubscriber = isSubscriber;
        UserName = userName;
        DisplayName = displayName;
        Months = months;
        IsNew = isNew;
        EventId = eventId;
        MassGiftCount = massGiftCount;
    }
}