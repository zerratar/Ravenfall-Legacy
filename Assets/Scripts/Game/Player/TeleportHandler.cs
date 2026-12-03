using System;
using UnityEngine;
using UnityEngine.AI;

public class TeleportHandler : MonoBehaviour
{
    [SerializeField] public IslandManager islandManager;

    public PlayerController player;

    [NonSerialized] public float LastTeleport;

    public void Start()
    {
        if (!islandManager) islandManager = FindAnyObjectByType<IslandManager>();
        if (!player) player = GetComponent<PlayerController>();
    }

    public void Teleport(Vector3 position, bool ignoreParent)
    {
        if (!ignoreParent)
        {
            Teleport(position);
            return;
        }

        if (!this || this == null)
            return;

        LastTeleport = GameTime.time;
        player.transform.parent = null;
        player.transform.localPosition = Vector3.zero;
        player.SetPosition(position);
    }

    public void Teleport(IslandController targetIsland, bool silent = false)
    {
        Teleport(targetIsland.SpawnPosition);
        // Force player to start "training" the same skill they were training.
        // since this will make them find a target and not randomly "fish" or "mining" in the open.
        var task = player.GetTask();
        if (task != TaskType.None)
        {
            player.SetTask(task, player.taskArgument, silent);
        }
    }

    public void Teleport(Vector3 position)
    {
        // check if player has been removed
        // could have been kicked. *Looks at Solunae*
        if (!this || this == null)
            return;

        player.playerAnimations.ResetAnimationStates();
        // nothing of the old place plays out here: the run starts the moment they move (TeleportHandler is the one
        // way most teleports go: the tower and its towns, raids, dungeons, islands; the ferry's arrival has its own)
        if (!player.Stats.IsDead) player.playerAnimations.SnapToIdle();

        var hasParent = !!player.transform.parent;
        if (player.ferryHandler.OnFerry)
        {
            hasParent = true;
            player.ferryHandler.RemoveFromFerry();
        }

        LastTeleport = GameTime.time;

        if (player.onsenHandler.InOnsen)
        {
            hasParent = true;
            player.onsenHandler.Exit();
        }

        // A teleport always ends unparented at the position asked for. The parent used to be kept in a field and given
        // back on the next teleport that started without one, with the local position zeroed: a way back onto the
        // ferry after a raid (2020). The ferry, own boats, boat guests and the onsen now let go of the player before
        // this point and put them back themselves, so the field only ever held a seat that slipped through, and any
        // later teleport put the player back on that old seat instead of where they were sent.
        if (hasParent)
        {
            player.transform.SetParent(null);
        }

        player.taskTarget = null;

        player.Movement.Lock();
        player.SetPosition(position);

        player.InCombat = false;
        player.ClearAttackers();
        player.Island = islandManager.FindPlayerIsland(player);
        if (player.Island)
        {
            player.Island.AddPlayer(player);
        }
    }

}
