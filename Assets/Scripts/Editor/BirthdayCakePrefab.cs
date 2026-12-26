using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Makes the three kinds of material and the prefab (Resources/EasterEggs under BirthdayCake.fbx's folder) (menu Tools > Birthday Cake > Make Prefab, with the .fbx selected).</summary>
public static class BirthdayCakePrefab
{
    [MenuItem("Tools/Birthday Cake/Make Prefab")]
    public static void MakeSelected() => Make(AssetDatabase.GetAssetPath(Selection.activeObject));

    public static GameObject Make(string fbx)
    {
        if (string.IsNullOrEmpty(fbx) || !fbx.EndsWith(".fbx")) { Debug.LogError("Select BirthdayCake.fbx first."); return null; }
        var folder = Path.GetDirectoryName(fbx).Replace('\\', '/');
        var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importCameras = importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        foreach (var name in new[] { "Cake", "CakeFlame", "CakeBanner_Happy", "CakeBanner_Birthday", "CakeBanner_Hooray" })
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), Material(folder, name));
        importer.SaveAndReimport();

        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        var root = new GameObject("BirthdayCake");
        // the model file also has one loose candle and flame, for other uses: they do not belong in the prefab
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var cake = model.name == "BirthdayCake" && model.transform.Find("Stand") ? model.transform : model.transform.Find("BirthdayCake");
        foreach (var name in new[] { "Stand", "Tiers" }) cake.Find(name).SetParent(root.transform, false);
        Object.DestroyImmediate(model);
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            if (r.name.StartsWith("Flame") || r.name.StartsWith("Banner") || r.name.StartsWith("Cheek")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var component = root.AddComponent<BirthdayCake>();
        var party = root.AddComponent<BirthdayParty>();
        party.Font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/FOT-NewRodin Pro B SDF.asset");
        party.OwnerBand = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Banner_Zerratar.png");
        AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "/Sounds/" + name + ".mp3");
        component.Horn = Clip("Party horn huge");
        component.CandlesOut = Clip("Candles whoosh out");
        component.CandlesOn = Clip("All candles light again");
        component.Audio = root.AddComponent<AudioSource>();
        component.Audio.playOnAwake = false;
        component.Audio.spatialBlend = 1f; // heard from where it stands
        component.Audio.minDistance = 4f;
        component.Audio.maxDistance = 45f;
        component.Audio.rolloffMode = AudioRolloffMode.Linear;
        // the game loads it by name (BirthdayParty.PrefabResource)
        Directory.CreateDirectory(folder + "/Resources/EasterEggs");
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/Resources/EasterEggs/BirthdayCake.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static Material Material(string folder, string name)
    {
        var path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        var word = name.StartsWith("CakeBanner_") ? name.Substring(11) : null;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + (word != null ? "Banner_" + word : "BirthdayCake_Atlas") + ".png");
        material = new Material(Shader.Find(name == "CakeFlame" ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", name == "CakeFlame" ? new Color(1.6f, 1.6f, 1.6f) : Color.white);
        if (name != "CakeFlame") material.SetFloat("_Smoothness", 0.15f);
        if (word != null)
        {
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.4f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = 2450;
        }
        material.enableInstancing = true;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
