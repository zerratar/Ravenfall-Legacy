using System;
using System.Threading.Tasks;
using RavenNest.Models;

public enum ScrollStartResult
{
    /// <summary>Can start (CanStart) or started (Start).</summary>
    Ok,
    Disabled,
    Busy,
    AlreadyActive,
    OtherBusy,
    OtherActive,
    War,
    /// <summary>The raid or dungeon is between states (a boss still standing, not reset yet): nothing is said.</summary>
    NotReady,
    TryLater,
    Cooldown,
    NoScrolls,
    ServerError,
    /// <summary>The scroll was taken but nothing started: it was given back.</summary>
    Failed,
}

/// <summary>
/// Starting a raid or a dungeon with a scroll (v0.9.8.4a): one path for !raid start / !dungeon start (RaidForce,
/// DungeonForce), the server's start events (PlayerStart*EventHandler, which ignored a stream's "no raids" before) and auto
/// use (AutoUseManager). The server takes the scroll; a start that fails after that gives it back.
/// </summary>
public static class ScrollEventStarter
{
    public static ScrollStartResult CanStartRaid(GameManager game, bool respectCooldown)
    {
        if (PlayerSettings.Instance.DisableRaids.GetValueOrDefault()) return ScrollStartResult.Disabled;
        if (game.Raid.IsBusy) return ScrollStartResult.Busy;
        if (game.Raid.IsEventActive) return ScrollStartResult.AlreadyActive;
        if (game.Dungeons.IsBusy) return ScrollStartResult.OtherBusy;
        if (game.Dungeons.Active) return ScrollStartResult.OtherActive;
        if (game.StreamRaid.IsWar) return ScrollStartResult.War;
        if (!game.Raid || game.Raid.Started || game.Raid.BossEnemy) return ScrollStartResult.NotReady;
        if (game.Events.IsActive) return ScrollStartResult.TryLater;
        if (respectCooldown && game.Events.IsEventCooldownActive) return ScrollStartResult.Cooldown;
        return ScrollStartResult.Ok;
    }

    public static ScrollStartResult CanStartDungeon(GameManager game, bool respectCooldown)
    {
        if (PlayerSettings.Instance.DisableDungeons.GetValueOrDefault()) return ScrollStartResult.Disabled;
        if (game.Dungeons.IsBusy) return ScrollStartResult.Busy;
        if (game.Dungeons.Active) return ScrollStartResult.AlreadyActive;
        if (game.Raid.IsBusy) return ScrollStartResult.OtherBusy;
        if (game.Raid.IsEventActive) return ScrollStartResult.OtherActive;
        if (game.StreamRaid.IsWar) return ScrollStartResult.War;
        if (!game.Dungeons || game.Dungeons.Started) return ScrollStartResult.NotReady;
        if (game.Events.IsActive) return ScrollStartResult.TryLater;
        if (respectCooldown && game.Events.IsEventCooldownActive) return ScrollStartResult.Cooldown;
        return ScrollStartResult.Ok;
    }

    /// <param name="onStarted">Called once it runs, with whether the player joined it. Null: the raid announces itself
    /// and the player is not joined (the server's start event).</param>
    public static async Task<ScrollStartResult> StartRaidAsync(GameManager game, PlayerController player, bool respectCooldown, Action<bool> onStarted)
    {
        var can = CanStartRaid(game, respectCooldown);
        if (can != ScrollStartResult.Ok) return can;

        game.Raid.IsBusy = true;
        try
        {
            var result = await game.RavenNest.Game.ActivateRaidAsync(player);
            if (result == ScrollUseResult.InsufficientScrolls) return ScrollStartResult.NoScrolls;
            if (result != ScrollUseResult.Success) return ScrollStartResult.ServerError;

            player.Inventory.RemoveScroll(ScrollType.Raid);
            var started = onStarted == null
                ? game.Raid.StartRaid(player)
                : game.Raid.StartRaid(player, req =>
                {
                    var joined = false;
                    if (game.Raid.CanJoin(player, string.Empty) == RaidJoinResult.CanJoin)
                    {
                        game.Raid.Join(player);
                        joined = true;
                    }
                    onStarted(joined);
                    game.Raid.Announce();
                });

            if (!started)
            {
                await RefundAsync(game, player, "raid");
                return ScrollStartResult.Failed;
            }
            return ScrollStartResult.Ok;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("A raid scroll could not start a raid: " + exc);
            return ScrollStartResult.ServerError;
        }
        finally
        {
            game.Raid.IsBusy = false;
        }
    }

    /// <param name="onStarted">Called once it opens, with whether the player joined it. Null: the dungeon announces
    /// itself (the server's start event).</param>
    public static async Task<ScrollStartResult> StartDungeonAsync(GameManager game, PlayerController player, bool respectCooldown, Action<bool> onStarted)
    {
        var can = CanStartDungeon(game, respectCooldown);
        if (can != ScrollStartResult.Ok) return can;

        game.Dungeons.IsBusy = true;
        try
        {
            var result = await game.RavenNest.Game.ActivateDungeonAsync(player);
            if (result == ScrollUseResult.InsufficientScrolls) return ScrollStartResult.NoScrolls;
            if (result != ScrollUseResult.Success) return ScrollStartResult.ServerError;

            await ExternalResources.ReloadIfModifiedAsync("dungeon.mp3");

            bool started;
            if (onStarted == null)
            {
                started = await game.Dungeons.ActivateDungeon();
                if (started) player.Inventory.RemoveScroll(ScrollType.Dungeon);
            }
            else
            {
                started = await game.Dungeons.ActivateDungeon(player, req =>
                {
                    player.Inventory.RemoveScroll(ScrollType.Dungeon);
                    var joined = false;
                    if (game.Dungeons.CanJoin(player, string.Empty) == DungeonJoinResult.CanJoin)
                    {
                        game.Dungeons.Join(player);
                        joined = true;
                    }
                    onStarted(joined);
                    game.Dungeons.AnnounceDungeon(req);
                });
            }

            if (!started)
            {
                await RefundAsync(game, player, "dungeon");
                return ScrollStartResult.Failed;
            }
            return ScrollStartResult.Ok;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("A dungeon scroll could not open a dungeon: " + exc);
            return ScrollStartResult.ServerError;
        }
        finally
        {
            game.Dungeons.IsBusy = false;
        }
    }

    private static async Task RefundAsync(GameManager game, PlayerController player, string kind)
    {
        var scroll = game.Items.Find(x => x.Name.Contains(kind, StringComparison.OrdinalIgnoreCase) && x.Type == ItemType.Scroll);
        if (scroll == null) return;
        await game.RavenNest.Players.AddItemAsync(player.Id, scroll.Id);
        if (!player.Inventory.FedByServer) player.Inventory.AddToBackpack(scroll);
    }
}
