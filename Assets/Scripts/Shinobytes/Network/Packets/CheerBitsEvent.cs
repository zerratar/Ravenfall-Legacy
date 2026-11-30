public class CheerBitsEvent
{
    public string Channel { get; }
    public string UserId { get; }
    public string Platform { get; }
    public string UserName { get; }
    public string DisplayName { get; }
    public bool IsModerator { get; }
    public bool IsSubscriber { get; }
    public bool IsVip { get; }
    public int Bits { get; }
    // the chat message's id (bots from 2026-11-30)
    public string EventId { get; }

    public CheerBitsEvent(
        string platform,
        string channel,
        string userId,
        string userName,
        string displayName,
        bool isModerator,
        bool isSubscriber,
        bool isVip,
        int bits,
        string eventId = null)
    {
        Platform = platform;
        Channel = channel;
        UserId = userId;
        UserName = userName;
        IsModerator = isModerator;
        IsSubscriber = isSubscriber;
        IsVip = isVip;
        DisplayName = displayName;
        Bits = bits;
        EventId = eventId;
    }
}