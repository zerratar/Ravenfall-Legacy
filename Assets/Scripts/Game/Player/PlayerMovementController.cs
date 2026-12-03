using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;

public class PlayerMovementController : MonoBehaviour
{
    [SerializeField] private NavMeshAgent navMeshAgent;
    [SerializeField] private PlayerAnimationController playerAnimations;

    [HideInInspector] public Vector3 Position;

    public float IdleTime;
    public float MovementTime;
    public bool IsMoving;

    public bool HasIncompletePath;
    public NavMeshPathStatus PathStatus;

    public Vector3 Destination;

    private Vector3 lastPosition;

    private float defaultSpeed;
    private float defaultAngularSpeed;
    private MovementLockState movementLockState;
    private bool firstUnlock = true;
    public float MovementSpeedMultiplier = 1;


    public NavMeshPath CurrentPath;
    private float last_speed;
    private float last_angularSpeed;
    private Transform internalTransform;
    private bool hasInternalTransform;
    private int navmeshErrorCount;
    private float nextNavmeshError;
    private NavMeshPath strandedPath;
    private float strandedCheckTime = float.MinValue;
    private bool stranded;
    // how far off the walkable mesh a destination may be (within the stations' reach) and where it was moved to
    private const float SnapDistance = 1.5f;
    private Vector3 snappedTo;

    //private NavigationAgent navAgentState;

    public enum MovementLockState
    {
        None,
        Locked,
        Unlocked
    }


    void Start()
    {
        if (!navMeshAgent) navMeshAgent = GetComponent<NavMeshAgent>();
        if (!playerAnimations) playerAnimations = GetComponent<PlayerAnimationController>();
        SetupNavigationAgent();
    }


    // Update is called once per frame
    public void Poll()
    {
        if (!hasInternalTransform)
        {
            internalTransform = transform;
            hasInternalTransform = true;
        }

        Position = internalTransform.position;
        if (defaultSpeed > 0 && MovementSpeedMultiplier > 0)
        {
            var speed = MovementSpeedMultiplier * defaultSpeed;
            if (last_speed != speed)
            {
                this.navMeshAgent.speed = speed;
                last_speed = speed;
            }
        }

        if (defaultAngularSpeed > 0 && MovementSpeedMultiplier > 0)
        {
            var angularSpeed = MovementSpeedMultiplier * defaultAngularSpeed;
            if (last_angularSpeed != angularSpeed)
            {
                this.navMeshAgent.angularSpeed = angularSpeed;
                last_angularSpeed = angularSpeed;
            }
        }
    }

    internal void UpdateMovement()
    {
        IsMoving = (movementLockState == MovementLockState.Unlocked) && MovementTime > 0.05f && GetAgentVelocity().sqrMagnitude >= 0.01f;

        if (!IsMoving && this.playerAnimations.IsMoving)
        {
            this.playerAnimations.StopMoving();
        }
        else if (IsMoving && !this.playerAnimations.IsMoving)
        {
            this.playerAnimations.StartMoving();
        }
    }

    private void SetupNavigationAgent()
    {
        this.defaultSpeed = this.navMeshAgent.speed;
        this.defaultAngularSpeed = this.navMeshAgent.angularSpeed;
    }

    internal Vector3 GetAgentVelocity()
    {
        return navMeshAgent.velocity;
    }

    internal void UpdateIdle(bool onFerry)
    {
        var a = Position;
        var b = lastPosition;
        var x = a.x - b.x;
        var y = a.y - b.y;
        var z = a.z - b.z;

        if (onFerry || System.Math.Sqrt(x * x + y * y + z * z) < 0.01f)
        {
            IdleTime += GameTime.deltaTime;
            MovementTime = 0;
        }
        else
        {
            IdleTime = 0;
            MovementTime += GameTime.deltaTime;
        }

        lastPosition = Position;
    }

    internal void ResetTimers()
    {
        MovementTime = 0;
        IdleTime = 0;
    }

    internal bool SetDestination(Vector3 pos)
    {
        if (Destination == pos && (navMeshAgent.destination == pos || navMeshAgent.destination == snappedTo))
        {
            return true;
        }

        Unlock();

        if (!navMeshAgent.isActiveAndEnabled
            // || !navMeshAgent.isOnNavMesh
            )
        {
            return true;
        }

        if (CurrentPath == null)
            CurrentPath = new NavMeshPath();

        HasIncompletePath = false;

        // a target just off the walkable mesh (a station's pivot inside the hole its stall carves, as the mangrove
        // island's alchemy table) has no path to it: go to the nearest walkable point beside it instead, or the player
        // drops it as unreachable, picks it again and stands still for good
        var found = navMeshAgent.isOnNavMesh && navMeshAgent.CalculatePath(pos, CurrentPath);
        snappedTo = pos;
        if (navMeshAgent.isOnNavMesh && (!found || CurrentPath.status == NavMeshPathStatus.PathInvalid)
            && NavMesh.SamplePosition(pos, out var near, SnapDistance, navMeshAgent.areaMask))
        {
            snappedTo = near.position;
            found = navMeshAgent.CalculatePath(snappedTo, CurrentPath);
        }

        if (found)
        {
            navmeshErrorCount = 0;
            Destination = pos;

            if (CurrentPath.status != NavMeshPathStatus.PathComplete)
            {
                this.HasIncompletePath = true;
            }

            navMeshAgent.SetPath(CurrentPath);
        }

        this.PathStatus = CurrentPath.status;

        return !HasIncompletePath;
    }

    public void Lock()
    {
        //agent.Stop();
        var agent = this.navMeshAgent;

        if (playerAnimations)
            playerAnimations.StopMoving();

        IsMoving = false;
        MovementTime = 0;

        if (!agent.enabled)
        {
            return;
        }

        var currentPosition = Position;
        agent.velocity = Vector3.zero;
        if (agent.isOnNavMesh)
        {
            agent.SetDestination(currentPosition);
            agent.isStopped = true;
            agent.ResetPath();
        }
        agent.enabled = false;

        Destination = currentPosition;

        this.movementLockState = MovementLockState.Locked;
    }

    public void Unlock()
    {
        NavMeshHelper.UseAreasAt(navMeshAgent, transform.position);
        if (!navMeshAgent.isOnNavMesh)
        {
            AdjustPlayerPositionToNavmesh(0.5f);
        }

        navMeshAgent.enabled = true;

        // a spot the enabled agent would not take (beside the polygon's height on a slope): placed again, now with
        // the agent to warp, or it stands there trying every frame
        if (!navMeshAgent.isOnNavMesh)
        {
            AdjustPlayerPositionToNavmesh(0.5f);
        }

        movementLockState = MovementLockState.Unlocked;
    }

    internal void SetPosition(Vector3 position)
    {
        // Warp snaps to the nearest navmesh, which can be the seabed far below a dock or pier.
        // Pick navmesh close to the requested height first so teleports land where they were aimed.
        var areas = NavMeshHelper.AreaMaskAt(position);
        if (navMeshAgent.enabled && NavMeshHelper.SampleNearHeight(position, 1f, 3f, areas, out var onNavMesh))
        {
            position = onNavMesh;
        }

        SetPositionImpl(position, areas);
        AdjustPlayerPositionToNavmesh(0.5f);
    }

    /// <summary>
    /// Puts the player at a point, the agent walking the given areas. The areas are always those the point was searched
    /// with: an agent only takes a spot on a polygon of its own areas, so a point found with one mask and an agent given
    /// another (the areas of where the point lies, across the edge of an island with a navmesh of its own) was refused
    /// on every try.
    /// </summary>
    private bool SetPositionImpl(Vector3 position, int areaMask)
    {
        var success = true;
        var agent = navMeshAgent;
        agent.areaMask = areaMask;
        if (agent.isActiveAndEnabled)
        {
            success = agent.Warp(position);
        }
        else
        {
            // switched off, or switched on in an object that is not active: no agent to warp yet, it is made where
            // the transform stands when it comes on (Warp on such an agent always fails)
            transform.position = position;
        }

        Position = success ? position : transform.position;
        return success;
    }

    /// <summary>
    /// True when the player stands on a patch of navmesh with no path to the given point, such as the
    /// sea floor or a ledge cut off from the island. Cached for a few seconds, since a path check per
    /// player adds up on a busy stream.
    /// </summary>
    internal bool IsStrandedFrom(Vector3 point)
    {
        var now = GameTime.time;
        if (now - strandedCheckTime < 5f)
        {
            return stranded;
        }

        strandedCheckTime = now;
        if (!navMeshAgent.isActiveAndEnabled || !navMeshAgent.isOnNavMesh)
        {
            stranded = true;
            return stranded;
        }

        if (!NavMeshHelper.SampleNearHeight(point, 1f, 3f, out var onNavMesh))
        {
            if (!NavMesh.SamplePosition(point, out var hit, 10f, NavMesh.AllAreas))
            {
                // nothing to measure against, so do not claim the player is stranded
                stranded = false;
                return stranded;
            }

            onNavMesh = hit.position;
        }

        if (strandedPath == null)
            strandedPath = new NavMeshPath();

        stranded = !navMeshAgent.CalculatePath(onNavMesh, strandedPath) || strandedPath.status != NavMeshPathStatus.PathComplete;
        return stranded;
    }

    public void AdjustPlayerPositionToNavmesh(float maxDistance = 20f)
    {
        var agent = navMeshAgent;
        if (agent.isOnNavMesh) return;
        var currentPosition = gameObject.transform.position;

        // one set of areas for the search and the agent both: those of where the player stands
        var areas = NavMeshHelper.AreaMaskAt(currentPosition);

        // the navmesh's polygons are coarser than the ground: on a slope (Away's beach) the walkable surface can sit
        // half a metre above the terrain a player stands on, and a search from the feet misses it. Look from a
        // little higher too, then rings around at the same height.
        if (!NavMeshHelper.SamplePosition(currentPosition, maxDistance, areas, out var pos)
            && !NavMeshHelper.SampleNearHeight(currentPosition + Vector3.up * 0.5f, Mathf.Max(1f, maxDistance), 3f, areas, out pos))
        {
            NavmeshError("Could not find a valid position on the navmesh for " + name + " at " + currentPosition);
            return;
        }

        if (SetPositionImpl(pos, areas)) return;

        // the agent only takes a spot within its small reach of the polygon's own height (measured: from about 0.3 m
        // below to 0.4 m above it), which a point on the detailed surface can be outside of: lifted a little it is inside
        if (SetPositionImpl(pos + Vector3.up * 0.3f, areas) || SetPositionImpl(pos + Vector3.up * 0.6f, areas) || SetPositionImpl(pos - Vector3.up * 0.3f, areas)) return;

        // a fresh agent at the spot: switched off, moved there and switched on, it finds its polygon itself
        if (agent.isActiveAndEnabled)
        {
            agent.enabled = false;
            transform.position = pos;
            agent.enabled = true;
            Position = transform.position;
            if (agent.isOnNavMesh) return;
        }

        // No random nudge any more: warped to a point nobody searched for, the agent refused it and a failed warp
        // also takes an agent off the navmesh it stood on. It stays where it is and is placed again next time.
        NavmeshError(name + " could not be placed on the navmesh at " + pos + " (areas " + areas + ", agent "
            + (agent.isActiveAndEnabled ? "on" : agent.enabled ? "on in an inactive object" : "off") + ").");
    }

    /// <summary>A placement failure, at most every few seconds: a player stuck off the navmesh tries every frame.</summary>
    private void NavmeshError(string message)
    {
#if DEBUG
        if (GameTime.time < nextNavmeshError) return;
        nextNavmeshError = GameTime.time + 5f;
        Shinobytes.Debug.LogError(message);
#endif
    }

    public void SetAvoidancePriority(int v)
    {
        if (navMeshAgent)
            navMeshAgent.avoidancePriority = v;
    }

    public void EnableLocalAvoidance()
    {
        try
        {
            if (navMeshAgent)
                navMeshAgent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.Log(this.gameObject?.name + ": navMeshAgent has not been initialized properly before calling EnableLocalAvoidance: " + exc);
        }
    }

    public void DisableLocalAvoidance()
    {
        try
        {
            if (navMeshAgent)
                navMeshAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.Log(this.gameObject?.name + ": navMeshAgent has not been initialized properly before calling DisableLocalAvoidance: " + exc);
        }
    }
}

