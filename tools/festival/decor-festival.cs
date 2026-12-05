// Run with: unity command eval_file --file tools/festival/decor-festival.cs (edit mode)
//
// The winter festival's new village decor (docs/winter-festival-design.md, sections 2 and 3), from the Poly Christmas
// pack (its pieces are table sized, so most are scaled up): the mended sleigh the chain "sleigh" unlocks, and six
// Christmas pieces that unlock by streaming in the festival with the others. Built as decor-v096.cs builds its pieces
// (it is a copy with its own list): each into Assets/Village/Decor/Resources/Decor, which VillageDecor.PrefabFor finds by
// key, so the main scene does not need saving. The server's rows are in VillageDecorManager.Pieces.
var sb = new System.Text.StringBuilder();
var kingdom = "Assets/PolygonFantasyKingdom/Prefabs/Props/";
var xmas = "Assets/polyperfect/Poly Christmas/Prefabs/Christmas/";
var folder = "Assets/Village/Decor/Resources/Decor";

// a part: its prefab, where it sits (x, z), its turn and scale, an optional material; "on" puts it on top of the part
// before it instead of on the ground. An effect (an FX prefab: the disco raven's sparkles) sits at the top of the part
// before it, and is left out of the measuring
(string path, float x, float z, float turn, float scale, string material, bool on) P(string path, float scale = 1f, float x = 0f, float z = 0f, float turn = 0f, string material = null, bool on = false) => (path, x, z, turn, scale, material, on);

var pieces = new (string key, (string path, float x, float z, float turn, float scale, string material, bool on)[] parts)[]
{
    // the chain's reward: the sleigh that fell, mended, its presents back on board
    ("sleigh_mended_01", new[] { P(xmas + "Sleigh_Wooden.prefab", 2.2f), P(xmas + "Bag_Gift_Christmas_A.prefab", 2.2f, 0.1f, -0.2f, on: true),
        P(xmas + "Gift_Christmas_Cube_B.prefab", 2f, 1.1f, 0.5f, 20f), P(xmas + "Gift_Christmas_Long_B.prefab", 2f, 1.25f, -0.2f, -15f),
        P(xmas + "Gift_Christmas_Cylinder_B.prefab", 2f, -1.05f, 0.3f, 10f) }),
    // a fence strung with lights, white or colored
    ("lights_white_01", new[] { P(kingdom + "SM_Prop_Fence_01.prefab"), P(xmas + "Light_String_White_3m_Christmas.prefab", 1.3f, on: true) }),
    ("lights_colored_01", new[] { P(kingdom + "SM_Prop_Fence_01.prefab"), P(xmas + "Light_String_Color_Big_3m_Christmas.prefab", 1.3f, on: true) }),
    // the table pieces, giant
    ("advent_wreath_01", new[] { P(xmas + "Wreath_Advent_A.prefab", 5f) }),
    ("toy_train_01", new[] { P(xmas + "Toy_Train.prefab", 5f) }),
    ("stockings_01", new[] { P(kingdom + "SM_Prop_Fence_02.prefab"), P(xmas + "Christmas_Stockings.prefab", 1.6f, on: true) }),
    ("gingerbread_man_01", new[] { P(xmas + "Gingerbread_Man.prefab", 14f) }),
};

UnityEngine.Bounds BoundsOf(UnityEngine.GameObject go)
{
    var b = new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero); var first = true;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>())
    {
        if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
    }
    return b;
}

foreach (var piece in pieces)
{
    var root = new UnityEngine.GameObject(piece.key);
    try
    {
        var model = new UnityEngine.GameObject("Model");
        model.transform.SetParent(root.transform, false);
        UnityEngine.GameObject previous = null;
        var ok = true;
        foreach (var part in piece.parts)
        {
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(part.path);
            if (!source) { sb.AppendLine(piece.key + ": missing " + part.path); ok = false; break; }
            var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(source);
            go.transform.SetParent(model.transform, false);
            go.transform.localPosition = new UnityEngine.Vector3(part.x, 0f, part.z);
            go.transform.localRotation = UnityEngine.Quaternion.Euler(0f, part.turn, 0f);
            // the gingerbread man is a biscuit lying on a plate: stood up on his feet
            if (part.path.EndsWith("Gingerbread_Man.prefab")) go.transform.localRotation *= UnityEngine.Quaternion.Euler(90f, 0f, 0f) * UnityEngine.Quaternion.Euler(0f, 0f, 0f);
            go.transform.localScale = UnityEngine.Vector3.one * part.scale;
            // only what is drawn: the animal packs bring animators and scripts
            foreach (var a in go.GetComponentsInChildren<UnityEngine.Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
            if (part.material != null)
            {
                var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(part.material);
                if (m) foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sharedMaterial = m;
            }
            var effect = part.path.Contains("/FX/");
            if (effect)
            {
                go.transform.position += UnityEngine.Vector3.up * (previous ? BoundsOf(previous).max.y - 0.2f : 1f);
                continue;
            }
            // on the ground, or on top of the part before it
            var b = BoundsOf(go);
            var floor = part.on && previous ? BoundsOf(previous).max.y : 0f;
            // a string of lights or stockings hangs from the top of the fence before it, its wire along the top rail
            if (part.on && previous && (part.path.Contains("Light_String") || part.path.Contains("Stockings")))
            {
                var under = BoundsOf(previous);
                // as wide as the fence
                go.transform.localScale *= UnityEngine.Mathf.Max(under.size.x, under.size.z) / UnityEngine.Mathf.Max(b.size.x, b.size.z);
                b = BoundsOf(go);
                go.transform.position += new UnityEngine.Vector3(under.center.x - b.center.x, floor - b.max.y + 0.06f, under.center.z - b.center.z);
            }
            else
                go.transform.position += UnityEngine.Vector3.up * (floor - b.min.y);
            previous = go;
        }
        if (!ok) continue;

        // the foot's middle at the root (effects not measured)
        var all = new UnityEngine.Bounds(); var firstPart = true;
        foreach (UnityEngine.Transform child in model.transform)
        {
            if (child.GetComponentInChildren<UnityEngine.ParticleSystem>()) continue;
            var cb = BoundsOf(child.gameObject);
            if (firstPart) { all = cb; firstPart = false; } else all.Encapsulate(cb);
        }
        model.transform.localPosition = new UnityEngine.Vector3(-all.center.x, 0f, -all.center.z);

        var item = root.AddComponent<VillageDecorItem>();
        var so = new UnityEditor.SerializedObject(item);
        so.FindProperty("piece").stringValue = piece.key;
        so.FindProperty("rectangle").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        var path = folder + "/Decor_" + piece.key + ".prefab";
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
        sb.AppendLine(piece.key + ": " + all.size.x.ToString("0.0") + " x " + all.size.z.ToString("0.0") + ", " + all.size.y.ToString("0.0") + " m high");
    }
    finally
    {
        UnityEngine.Object.DestroyImmediate(root);
    }
}
UnityEditor.AssetDatabase.SaveAssets();
return sb.ToString();
