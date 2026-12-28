// Run with: unity command eval_file --file tools/sailing/measure-name-plates.cs (MainWorld open, edit mode)
//
// Measures where a boat's name lies on its hull, for BoatNamePlate.Spots: for each boat, rays from starboard hit the
// planks behind the letters (a middle along the boat and a height, and the room for them, picked by eye below); the
// letters' plane leans and turns with the planks and lies just outside the one that sticks out most. Prints the lines
// to paste. Changes nothing: the boats go again.
var inv = System.Globalization.CultureInfo.InvariantCulture;
var log = new System.Text.StringBuilder();
var at = new UnityEngine.Vector3(0, -3000, 0);
var picks = new[]
{
    (BoatItems.Tier.Rowboat, 0.75f, 0.38f, 1.5f, 0.2f),
    (BoatItems.Tier.FishingBoat, 0.5f, 0.53f, 2.1f, 0.24f),
    (BoatItems.Tier.Sloop, 3.4f, 1.75f, 4.6f, 0.55f),
    (BoatItems.Tier.Brigantine, 7.0f, 1.9f, 7f, 0.8f),
    (BoatItems.Tier.Galleon, 9.4f, 3.05f, 9f, 1.05f),
};
foreach (var (tier, z, y, w, h) in picks)
{
    var go = UnityEngine.Object.Instantiate(OwnBoatPrefabs.Get(tier), at, UnityEngine.Quaternion.identity);
    BoatAssembler.Apply(go, tier, null);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>()) UnityEngine.Object.DestroyImmediate(c);
    foreach (var f in go.GetComponentsInChildren<UnityEngine.MeshFilter>())
        if (f.sharedMesh && f.gameObject.activeInHierarchy && !f.name.Contains("Oar") && !f.name.Contains("Sail") && !f.name.Contains("Net") && !f.name.Contains("Rope")) f.gameObject.AddComponent<UnityEngine.MeshCollider>().sharedMesh = f.sharedMesh;
    UnityEngine.Physics.SyncTransforms();
    var hits = new System.Collections.Generic.List<UnityEngine.Vector3>();
    for (var i = -8; i <= 8; ++i)
        for (var k = -4; k <= 4; ++k)
            if (UnityEngine.Physics.Raycast(at + new UnityEngine.Vector3(40f, y + k * h / 8f, z + i * w / 16f), UnityEngine.Vector3.left, out var hit, 40f)) hits.Add(hit.point - at);
    // x = a + b (y - y0) + c (z - z0), least squares on a grid (the two are independent of each other)
    float n = hits.Count, sx = 0, sy = 0, sz = 0;
    foreach (var p in hits) { sx += p.x; sy += p.y; sz += p.z; }
    float mx = sx / n, my = sy / n, mz = sz / n, xy = 0, yy = 0, xz = 0, zz = 0;
    foreach (var p in hits) { xy += (p.x - mx) * (p.y - my); yy += (p.y - my) * (p.y - my); xz += (p.x - mx) * (p.z - mz); zz += (p.z - mz) * (p.z - mz); }
    float b = xy / yy, c2 = xz / zz;
    var normal = new UnityEngine.Vector3(1f, -b, -c2).normalized;
    var middle = new UnityEngine.Vector3(mx, my, mz);
    float most = float.MinValue, least = float.MaxValue;
    foreach (var p in hits) { var d = UnityEngine.Vector3.Dot(p - middle, normal); most = UnityEngine.Mathf.Max(most, d); least = UnityEngine.Mathf.Min(least, d); }
    var spot = middle + normal * (most + 0.015f);
    string V(UnityEngine.Vector3 v) => "new Vector3(" + v.x.ToString("0.000", inv) + "f, " + v.y.ToString("0.000", inv) + "f, " + v.z.ToString("0.000", inv) + "f)";
    log.AppendLine("BoatItems.Tier." + tier + " => new Spot(" + V(spot) + ", " + V(normal) + ", " + w.ToString("0.00", inv) + "f, " + h.ToString("0.00", inv) + "f),  // " + hits.Count + " hits, planks " + least.ToString("0.00", inv) + " to " + most.ToString("0.00", inv));
    UnityEngine.Object.DestroyImmediate(go);
}
System.IO.File.WriteAllText("Temp/name-plates.txt", log.ToString());
return "Temp/name-plates.txt";
