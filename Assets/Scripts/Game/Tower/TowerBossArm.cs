using UnityEngine;

/// <summary>
///     One arm of the kraken (<see cref="TowerBossArms"/>): a straight mesh, bent every frame along a curve. It grows out
///     of the sand at the ring's edge, stands over it, whips down along its line (the root first, the tip last), lies
///     there a moment and slides back into the hole it came from.
/// </summary>
public sealed class TowerBossArm : MonoBehaviour
{
    // its times: standing up, the whip down (ends as the blow lands), lying, sliding back
    private const float Up = 1.15f, Down = 0.42f, Lie = 0.55f, Back = 1.1f;
    private const int Joints = 40;

    private static Mesh source;
    private static Vector3[] restVertices, restNormals;
    private static float restLength;

    private Mesh mesh;
    private Vector3[] vertices, normals;
    private readonly Vector3[] at = new Vector3[Joints + 1], up = new Vector3[Joints + 1], along = new Vector3[Joints + 1];
    private float started, landAt, length, scale, phase;
    private float sinkAt = -1f;
    private bool burst;

    /// <summary>An arm comes up at <paramref name="from"/> and lands along the line to <paramref name="to"/> after <paramref name="warning"/> seconds.</summary>
    public static TowerBossArm Rise(Mesh rest, Material material, Vector3 from, Vector3 to, float warning, int index)
    {
        if (!Read(rest)) return null;
        var dir = to - from;
        dir.y = 0f;
        var go = new GameObject("Kraken Arm");
        go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir.normalized));
        var arm = go.AddComponent<TowerBossArm>();
        arm.length = dir.magnitude;
        // a short one is a thinner one too, but not by as much
        arm.scale = Mathf.Lerp(1f, arm.length / restLength, 0.5f);
        arm.phase = index * 2.1f;
        arm.started = Time.time + index * 0.12f;
        arm.landAt = Time.time + warning;
        arm.vertices = new Vector3[restVertices.Length];
        arm.normals = new Vector3[restNormals.Length];
        arm.mesh = Instantiate(rest);
        arm.mesh.name = "Kraken Arm";
        arm.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = arm.mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        arm.Pose();
        return arm;
    }

    /// <summary>Back under the sand from wherever it is.</summary>
    public void Sink()
    {
        if (sinkAt < 0f) sinkAt = Time.time;
    }

    // the mesh as it was made: straight, away from the root along +z (however the import turned it)
    private static bool Read(Mesh rest)
    {
        if (source == rest && restVertices != null) return true;
        if (!rest || !rest.isReadable) return false;
        restVertices = rest.vertices;
        restNormals = rest.normals;
        if (restNormals.Length != restVertices.Length) return false;
        var flip = rest.bounds.center.z < 0f;
        restLength = 0f;
        for (var i = 0; i < restVertices.Length; i++)
        {
            if (flip)
            {
                restVertices[i] = new Vector3(-restVertices[i].x, restVertices[i].y, -restVertices[i].z);
                restNormals[i] = new Vector3(-restNormals[i].x, restNormals[i].y, -restNormals[i].z);
            }
            restLength = Mathf.Max(restLength, restVertices[i].z);
        }
        source = rest;
        return restLength > 1f;
    }

    private void Update()
    {
        var now = Time.time;
        if (sinkAt < 0f && now >= landAt + Lie) sinkAt = now;
        if (sinkAt >= 0f && now >= sinkAt + Back)
        {
            Destroy(gameObject);
            return;
        }
        if (!burst && now >= started)
        {
            burst = true;
            TowerBossFx.ArmBurst(transform.position);
        }
        Pose();
    }

    private void Pose()
    {
        var now = Time.time;
        // how much of it is out of the sand
        var rise = Mathf.Clamp01((now - started) / Up);
        var shown = 1f - (1f - rise) * (1f - rise) * (1f - rise);
        if (sinkAt >= 0f)
        {
            var s = Mathf.Clamp01((now - sinkAt) / Back);
            shown *= 1f - s * s;
        }
        var hidden = (1f - shown) * (length + 2f);
        var fall = Mathf.Clamp01((now - (landAt - Down)) / Down);
        // drawn back a little just before it comes down
        var draw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(landAt - Down - 0.55f, landAt - Down, now)) * 16f;

        var step = (length + 1.5f) / Joints;
        var p = new Vector3(0f, -1.5f, 0f);
        var sway = Mathf.Sin(now * 2.1f + phase) * (1f - fall);
        for (var i = 0; i <= Joints; i++)
        {
            var share = i / (float)Joints;
            var a = i * step - 1.5f - hidden;
            // standing: a little back, the tip curling over toward the ring and swaying
            var standing = 96f + draw * (1f - share) - 118f * share * share + sway * 14f * share;
            // lying: out of the hole, over its lip and along the ground
            var lying = a < 1.6f ? 62f - a * 26f : a < 5f ? -14f : 0f;
            // the root goes first and the tip last, all of it down as the blow lands
            var k = Mathf.Clamp01(fall * 1.7f - share * 0.7f);
            k *= k;
            var angle = (a < 0f ? 90f : Mathf.Lerp(standing, lying, k)) * Mathf.Deg2Rad;
            var side = a < 0f ? 0f : Mathf.Sin(now * 1.7f + phase + share * 3f) * 0.10f * (1f - k);
            var d = new Vector3(side, Mathf.Sin(angle), Mathf.Cos(angle)).normalized;
            if (a < 0f) p = new Vector3(0f, a, 0f);
            // never far under the ground it lies on
            if (a > 2f && p.y < 0.25f) p.y = 0.25f;
            at[i] = p;
            along[i] = d;
            up[i] = Vector3.Cross(d, Vector3.right).normalized;
            p += d * step;
        }

        for (var i = 0; i < restVertices.Length; i++)
        {
            var v = restVertices[i];
            var f = Mathf.Clamp(v.z / restLength, 0f, 1f) * Joints;
            var j = Mathf.Min(Joints - 1, (int)f);
            f -= j;
            var u = Vector3.LerpUnclamped(up[j], up[j + 1], f);
            var w = Vector3.LerpUnclamped(along[j], along[j + 1], f);
            var r = Vector3.Cross(u, w);
            vertices[i] = Vector3.LerpUnclamped(at[j], at[j + 1], f) + r * (v.x * scale) + u * (v.y * scale);
            var n = restNormals[i];
            normals[i] = r * n.x + u * n.y + w * n.z;
        }
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (mesh) Destroy(mesh);
    }
}
