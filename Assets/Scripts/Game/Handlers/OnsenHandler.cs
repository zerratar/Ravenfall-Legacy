using RavenNest.Models;
using UnityEngine;

public class OnsenHandler : MonoBehaviour
{
    [SerializeField] private PlayerController player;

    private OnsenController activeOnsen;
    private OnsenPositionType positionType;
    private EntityId onsenParentID;

    public bool InOnsen;
    public Vector3 EntryPoint => activeOnsen.EntryPoint;

    public const double RestedGainFactor = 2.0;
    public const double RestedDrainFactor = 1.0;

    private bool hasSetTransform;
    private Transform transformInternal;

    public bool IsAutoResting { get; set; }

    /// <summary>
    /// Auto rest waits until then (Time.time): it sent players straight back to rest when they left it by hand, came out
    /// of the tower or made a batch of items, so they had to leave again before every batch (Discord 2026-12-14).
    /// </summary>
    private float autoRestHeldUntil;

    /// <summary>Seconds until auto rest may take them again; 0 when nothing holds it.</summary>
    public float AutoRestHeldFor => Mathf.Max(0f, autoRestHeldUntil - Time.time);

    /// <summary>Whether auto rest is on (!auto rest 10 60).</summary>
    public bool AutoRestOn => player.Rested.AutoRestTarget.GetValueOrDefault() > 0 && player.Rested.AutoRestStart.HasValue;

    /// <summary>Gives the player a few minutes to do something else before auto rest takes them again.</summary>
    public void HoldAutoRest(float seconds = 300f) => autoRestHeldUntil = Mathf.Max(autoRestHeldUntil, Time.time + seconds);

    /// <summary>
    ///     Resting in the Onsen or at a tower town's resting place (Mossgate's campfire, !tower rest): the same rest. The
    ///     server counts it by the InOnsen flag.
    /// </summary>
    public bool Resting => InOnsen || TowerResting;

    private bool TowerResting => player && player.towerHandler != null && player.towerHandler.Resting;

    //public int AutoRestCost { get; set; } = 500;

    public bool AutoRestAvailable
    {
        get
        {
            var rested = player.Rested;

            return rested.AutoRestTarget.HasValue &&
            rested.AutoRestStart.HasValue &&
            rested.AutoRestTarget.Value > 0 &&
            // player cannot be on or waiting for the ferry, in dungeon, in raid, duel or arena
            !player.ferryHandler.OnFerry &&
            player.ferryHandler.State != PlayerFerryState.Embarking &&
            !player.IsAway &&
            !player.raidHandler.InRaid &&
            !player.duelHandler.InDuel &&
            !player.arenaHandler.InArena &&
            !player.streamRaidHandler.InWar;
        }
    }

    public bool ShouldAutoRest
    {
        get
        {
            var rested = player.Rested;
            var autoRestStart = rested.AutoRestStart.Value;
            var restedMinutes = rested.RestedTime / 60;
            return restedMinutes <= rested.AutoRestStart
                && !InOnsen // if we are not already resting
                && Time.time >= autoRestHeldUntil
                && player.GameManager.Onsen.RestingAreaAvailable(player.Island) &&
                player.Resources.Coins >= player.GameManager.SessionSettings.AutoRestCost;
        }
    }

    public void Poll()
    {
        var rested = player.Rested;
        if (rested.RestedTime > 0)
        {
            if (rested.ExpBoost == 0)
                rested.ExpBoost = 2;
        }
        else if (rested.ExpBoost > 0)
        {
            rested.ExpBoost = 0;
        }

        // check if we have auto rest on
        if (AutoRestAvailable)
        {
            var restedMinutes = rested.RestedTime / 60;
            if (ShouldAutoRest)
            {
                IsAutoResting = true;
                player.GameManager.Onsen.Join(player);

                return;
            }
            else if (InOnsen && restedMinutes >= rested.AutoRestTarget)
            {
                player.onsenHandler.Exit();
                return;
            }
        }

        if (!InOnsen)
        {
            if (TowerResting)
            {
                rested.AutoRestTime = 0;
                rested.RestedTime = System.Math.Min(CharacterRestedState.RestedTimeMax, rested.RestedTime + GameTime.deltaTime * RestedGainFactor);
                return;
            }

            if (rested.RestedTime > 0)
            {
                rested.RestedTime -= GameTime.deltaTime * RestedDrainFactor;
            }
            return;
        }

        if (!hasSetTransform)
        {
            hasSetTransform = true;
            transformInternal = this.transform;
        }

        var parent = transformInternal.parent;
        if (!parent || activeOnsen == null)
        {
            this.InOnsen = false;
            return;
        }

        if (parent.GetEntityId() != onsenParentID)
        {
            this.InOnsen = false;
            return;
        }

        if (IsAutoResting)
        {
            // the server charges the coins each second (RestedProcessor) and its coin update brings the new amount
            rested.AutoRestTime += GameTime.deltaTime;
        }
        else
        {
            rested.AutoRestTime = 0;
        }

        rested.RestedTime += GameTime.deltaTime * RestedGainFactor;
        if (rested.RestedTime >= CharacterRestedState.RestedTimeMax)
        {
            rested.RestedTime = CharacterRestedState.RestedTimeMax;
        }

        if (this.InOnsen)
        {
            // force player position
            transformInternal.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            player.ClearTarget();
        }
    }

    public void Enter(OnsenController onsen)
    {
        var spot = onsen.GetNextAvailableSpot();
        if (spot == null)
        {
            player.GameManager.RavenBot.SendReply(player, Localization.MSG_ONSEN_FULL);
            return;
        }

        var target = spot.Target;

        player.taskTarget = null;
        player.Movement.Lock();
        // player.teleportHandler.Teleport(target.position);
        player._transform.SetParent(target);
        player._transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

        player.InCombat = false;
        player.ClearAttackers();
        player.ClearTarget();

        player.Island = player.GameManager.Islands.FindPlayerIsland(player);
        if (player.Island != null)
        {
            player.Island.AddPlayer(player);
        }
        // used for determing which animation to use
        this.positionType = spot.Type;
        this.activeOnsen = onsen;
        switch (positionType)
        {
            case OnsenPositionType.Sitting:
                player.Animations.Sit();
                break;

            case OnsenPositionType.Swimming:
                player.Animations.Swim();
                break;

            case OnsenPositionType.Meditating:
                player.Animations.Meditate();
                break;

            case OnsenPositionType.Sleeping:
                player.Animations.Sleep();
                break;
        }

        this.onsenParentID = target.GetEntityId();

        InOnsen = true;
        onsen.UpdateDetailsLabel();
    }

    public void Exit()
    {
        var prevOnsen = activeOnsen;
        activeOnsen = null;

        player.Animations.ClearOnsenAnimations();
        onsenParentID = default;

        if (InOnsen)
        {
            player.transform.SetParent(null);
            player.teleportHandler.Teleport(prevOnsen.EntryPoint, true);
        }

        prevOnsen.UpdateDetailsLabel();
        InOnsen = false;
    }

    internal void ClearAutoRest()
    {
        var rested = player.Rested;
        rested.AutoRestTarget = null;
        rested.AutoRestStart = null;
    }

    internal bool SetAutoRest(int autoRestStart, int autoRestStop)
    {
        // reverse if they are set in the wrong order
        if (autoRestStart > autoRestStop)
        {
            var tmp = autoRestStart;
            autoRestStart = autoRestStop;
            autoRestStop = tmp;
        }

        if (autoRestStart == autoRestStop)
        {
            return false;
        }

        var rested = player.Rested;
        rested.AutoRestStart = autoRestStart;
        rested.AutoRestTarget = autoRestStop;
        autoRestHeldUntil = 0f; // they just asked for it
        return true;
    }
}
