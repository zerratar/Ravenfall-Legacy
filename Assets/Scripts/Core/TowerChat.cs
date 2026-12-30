/// <summary>What a tower line in chat is about; the streamer switches each kind on or off (Settings, Bot messages).</summary>
public enum TowerChat
{
    /// <summary>Answers to somebody, votes, a world first, something that went wrong: always said.</summary>
    Always,
    /// <summary>Where the group is and goes: parts, towns, what a floor is weak to.</summary>
    Parts,
    /// <summary>A boss that can be called, its countdown and its start.</summary>
    Boss,
    /// <summary>During the fight: calls for help, rage. Gates and breaks have the same lines.</summary>
    Fight,
    /// <summary>Won or lost, and what it gave.</summary>
    Result,
    Records,
}

/// <summary>
/// The quiet time between the tower's lines in chat (BoomerPlayGame, 2026-12-30: the tower took over the chat). A line
/// inside it is left out, not kept for later: by then it is old. Results come through, so a win is never missed.
/// </summary>
public sealed class TowerChatPace
{
    private double last = double.NegativeInfinity;

    public bool MaySay(TowerChat kind, bool switchedOn, double now, double quietSeconds)
    {
        if (kind == TowerChat.Always) return true;
        if (!switchedOn) return false;
        if (kind != TowerChat.Result && now - last < quietSeconds) return false;
        last = now;
        return true;
    }
}
