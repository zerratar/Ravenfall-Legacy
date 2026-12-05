using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     The winter festival's snowball fight (docs/winter-festival-design.md, section 3): "!snowball &lt;name&gt;" (the bot
///     sends it as "!use snowball &lt;name&gt;") throws one of your Snowballs at another player on your island. The server
///     takes the snowball (server authority); the game draws a little arc and a puff of snow and says who got it in the
///     face. No damage, no experience, only the fun. One throw a second per player, so chat is not flooded.
///     Now and then the snowball hits something else (docs/easter-eggs.md).
/// </summary>
public static class SnowballFight
{
    public const string ItemName = "Snowball";
    private const float Wait = 1f;
    private const float MissChance = 0.08f;

    private static readonly Dictionary<Guid, float> lastThrow = new Dictionary<Guid, float>();

    /// <summary>Is this "!use" query a snowball throw: "snowball", "snowball tove", "snowballs @tove".</summary>
    public static bool IsQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return false;
        var first = query.Trim().Split(' ')[0];
        return first.Equals("snowball", StringComparison.OrdinalIgnoreCase) || first.Equals("snowballs", StringComparison.OrdinalIgnoreCase);
    }

    public static async void Throw(GameManager game, PlayerController player, string query, GameMessage gm, GameClient client)
    {
        var parts = query.Trim().Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
        var targetName = parts.Length > 1 ? parts[1].Trim().TrimStart('@') : "";
        if (string.IsNullOrEmpty(targetName))
        {
            client.SendReply(gm, Localization.MSG_SNOWBALL_USAGE);
            return;
        }

        // one a second (a quiet no: chat is not flooded with "wait" lines either)
        var now = Time.time;
        if (lastThrow.TryGetValue(player.Id, out var last) && now - last < Wait) return;

        GameInventoryItem snowball = null;
        foreach (var item in player.Inventory.GetAllItems())
        {
            if (item?.Item != null && string.Equals(item.Item.Name, ItemName, StringComparison.OrdinalIgnoreCase) && item.Amount > 0) { snowball = item; break; }
        }
        if (snowball == null)
        {
            client.SendReply(gm, Localization.MSG_SNOWBALL_NONE);
            return;
        }

        var target = game.Players.GetPlayerByName(targetName);
        if (!target || target.Removed)
        {
            client.SendReply(gm, Localization.MSG_SNOWBALL_NOT_HERE, targetName);
            return;
        }
        var self = target == player;
        if (!self && (player.Island == null || target.Island != player.Island))
        {
            client.SendReply(gm, Localization.MSG_SNOWBALL_TOO_FAR, target.PlayerName);
            return;
        }

        lastThrow[player.Id] = now;
        if (lastThrow.Count > 512) lastThrow.Clear();

        var result = await game.RavenNest.Players.UseItemAsync(player.Id, snowball.InstanceId);
        if (result == null || result.InventoryItemId == Guid.Empty)
        {
            client.SendReply(gm, Localization.MSG_USE_ITEM_NOT_NOW, ItemName);
            return;
        }
        if (!player.Inventory.FedByServer) player.Inventory.UpdateInventoryItem(result.InventoryItemId, result.NewStackAmount); // else the server's feed carries it
        if (!player || !target) return;

        if (self)
        {
            SnowballFlight.Launch(player, player, straightUp: true);
            client.SendReply(gm, Localization.MSG_SNOWBALL_SELF, player.PlayerName);
            return;
        }

        if (UnityEngine.Random.value < MissChance)
        {
            SnowballFlight.Launch(player, target, miss: true);
            client.SendReply(gm, Localization.MSG_SNOWBALL_MISS, player.PlayerName, target.PlayerName);
            return;
        }

        SnowballFlight.Launch(player, target);
        // every hit line names the target first, then the thrower (a reply fills the names in the order they appear)
        var lines = new[] { Localization.MSG_SNOWBALL_HIT_1, Localization.MSG_SNOWBALL_HIT_2, Localization.MSG_SNOWBALL_HIT_3, Localization.MSG_SNOWBALL_HIT_4 };
        client.SendReply(gm, lines[UnityEngine.Random.Range(0, lines.Length)], target.PlayerName, player.PlayerName);
    }
}

/// <summary>A thrown snowball: a little white ball on an arc, a puff of snow where it lands.</summary>
public sealed class SnowballFlight : MonoBehaviour
{
    private const float Seconds = 0.55f;
    private static Material material;

    private Transform from, to;
    private Vector3 start, end;
    private float born, seconds, arc;
    private bool miss, straightUp;

    public static void Launch(PlayerController thrower, PlayerController target, bool miss = false, bool straightUp = false)
    {
        if (!thrower || !target) return;
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Snowball";
        var collider = ball.GetComponent<Collider>();
        if (collider) Destroy(collider);
        ball.transform.localScale = Vector3.one * 0.2f;
        var renderer = ball.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = SnowMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var flight = ball.AddComponent<SnowballFlight>();
        flight.from = thrower.transform;
        flight.to = target.transform;
        flight.miss = miss;
        flight.straightUp = straightUp;
        flight.born = Time.time;
        flight.start = thrower.transform.position + Vector3.up * 1.6f + thrower.transform.forward * 0.3f;
        flight.end = target.transform.position + Vector3.up * 1.65f;
        if (miss) flight.end += (target.transform.right * (UnityEngine.Random.value < 0.5f ? -1f : 1f) * 1.4f) + Vector3.up * 1.2f;
        // a longer throw is a slower, higher lob (across a whole island it would be a rocket otherwise)
        var distance = Vector3.Distance(flight.start, flight.end);
        flight.seconds = straightUp ? Seconds * 2f : Mathf.Clamp(distance / 14f, Seconds, 1.8f);
        flight.arc = Mathf.Clamp(distance * 0.18f, 1.2f, 9f);
        ball.transform.position = flight.start;
    }

    /// <summary>
    ///     A snowball from someone out of sight (the sleigh chain's snowman, when the riddle's answer is wrong): a lob
    ///     from a few meters to one side, into the player's face.
    /// </summary>
    public static void FromAside(PlayerController target)
    {
        if (!target) return;
        var side = UnityEngine.Random.insideUnitCircle.normalized * 9f;
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Snowball";
        var collider = ball.GetComponent<Collider>();
        if (collider) Destroy(collider);
        ball.transform.localScale = Vector3.one * 0.2f;
        var renderer = ball.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = SnowMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var flight = ball.AddComponent<SnowballFlight>();
        flight.to = target.transform;
        flight.born = Time.time;
        flight.start = target.transform.position + new Vector3(side.x, 1.4f, side.y);
        flight.end = target.transform.position + Vector3.up * 1.65f;
        flight.seconds = 0.8f;
        flight.arc = 2f;
        ball.transform.position = flight.start;
    }

    /// <summary>The snow's material (the ball and the puff share it).</summary>
    public static Material SnowMaterial()
    {
        if (material) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        material = new Material(shader) { name = "Snowball", hideFlags = HideFlags.DontSave };
        material.color = new Color(0.95f, 0.97f, 1f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.25f);
        return material;
    }

    private void Update()
    {
        var t = (Time.time - born) / seconds;
        if (straightUp)
        {
            // up three meters and back down onto the thrower's head
            var top = start + Vector3.up * 3f;
            var head = (from ? from.position : start) + Vector3.up * 1.7f;
            transform.position = t < 0.5f ? Vector3.Lerp(start, top, Mathf.Sin(t * Mathf.PI)) : Vector3.Lerp(top, head, (t - 0.5f) * 2f * ((t - 0.5f) * 2f));
        }
        else
        {
            // it follows the target a little as it runs (aimed at where it is)
            var aim = !miss && to ? to.position + Vector3.up * 1.65f : end;
            var p = Vector3.Lerp(start, aim, Mathf.Clamp01(t));
            p.y += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * arc;
            transform.position = p;
        }
        if (t < 1f) return;
        SnowPuff.At(transform.position);
        Destroy(gameObject);
    }
}

/// <summary>The puff where a snowball lands: a few bits of snow that fly apart, fall a little and melt away.</summary>
public sealed class SnowPuff : MonoBehaviour
{
    private const float Seconds = 0.5f;
    private const int Bits = 9;
    private readonly List<Transform> bits = new List<Transform>();
    private readonly List<Vector3> velocities = new List<Vector3>();
    private float born;

    public static void At(Vector3 position)
    {
        var game = GameManager.Instance;
        var go = new GameObject("Snow Puff");
        go.transform.position = position;
        var puff = go.AddComponent<SnowPuff>();
        puff.born = Time.time;
        var count = game && game.PotatoMode ? 4 : Bits;
        for (var i = 0; i < count; i++)
        {
            var bit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var collider = bit.GetComponent<Collider>();
            if (collider) Destroy(collider);
            bit.transform.SetParent(go.transform, false);
            bit.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.06f, 0.12f);
            var renderer = bit.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = SnowballFlight.SnowMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puff.bits.Add(bit.transform);
            puff.velocities.Add(UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(1.5f, 3f) + Vector3.up * 1f);
        }
    }

    private void Update()
    {
        var t = (Time.time - born) / Seconds;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        var dt = Time.deltaTime;
        for (var i = 0; i < bits.Count; i++)
        {
            velocities[i] += Vector3.down * 6f * dt;
            bits[i].position += velocities[i] * dt;
            bits[i].localScale = Vector3.one * Mathf.Lerp(0.1f, 0.01f, t);
        }
    }
}
