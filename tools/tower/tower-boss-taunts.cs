// Makes Assets/Resources/Tower/Boss Taunts.asset (TowerBossTaunts): the clip each tower boss model plays in its intro.
// Run with `unity command eval_file` in edit mode. Rerun after adding a boss model; a model left out winds up its attack.
System.Func<string, string, UnityEngine.AnimationClip> Clip = (path, name) =>
    UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<UnityEngine.AnimationClip>()
        .FirstOrDefault(c => !c.name.StartsWith("__preview") && (name == null || c.name == name));
var cheer1 = Clip("Assets/Animations/Crafting Mecanim Animation Pack/Animations/Crafter@Cheer1.FBX", null);
var cheer2 = Clip("Assets/Animations/Crafting Mecanim Animation Pack/Animations/Crafter@Cheer2.FBX", null);
var cheer3 = Clip("Assets/Animations/Crafting Mecanim Animation Pack/Animations/Crafter@Cheer3.FBX", null);
var unka = "Assets/Malbers Animations/Dragons/4 - Unka the Dragon/Animations/Unka Attack.FBX";
var entries = new (string Model, UnityEngine.AnimationClip Clip, float Speed)[]
{
    // stands up tall and looks the players over
    ("home-bunny", Clip("Assets/Low Poly Animated Animals/- Meshes/Animals/Rabbit/Rabbit_LookOut.anim", null), 1f),
    ("ravebridge-goblin", cheer1, 1f),
    ("ravebridge-skeleton", cheer3, 1f),
    ("ravebridge-tormented-soul", cheer2, 0.8f),
    ("iceheim-viking", cheer1, 1f),
    ("iceheim-viking-chief", cheer3, 1f),
    ("kyojin-samurai", cheer2, 1f),
    // rears up and casts
    ("home-metalon-green", Clip("Assets/Polygonal Metalon/FBX/Polygonal Metalon@Cast Spell.FBX", null), 0.5f),
    ("home-metalon-purple", Clip("Assets/Polygonal Metalon/FBX/Polygonal Metalon@Cast Spell.FBX", null), 0.5f),
    ("home-metalon-red", Clip("Assets/Polygonal Metalon/FBX/Polygonal Metalon@Cast Spell.FBX", null), 0.5f),
    // the Moo-tant is not impressed: it goes on eating
    ("home-cow", Clip("Assets/Low Poly Animated Animals/- Meshes/Animals/Cow/Cow_Eating.anim", null), 1f),
    // a roar of fire
    ("ironhill-dragon-green", Clip(unka, "UAttack FireBreath L"), 1f),
    ("ironhill-dragon-white", Clip(unka, "UAttack FireBreath L"), 1f),
    // a big duck flaps its wings
    ("ironhill-lord-quackers", Clip(unka, "UAttack Wings R"), 1f),
    // the Storm Spire (band 3): the captain, the ninja, the champion and the warden cheer; the drakes beat their wings and roar
    ("away-pirate", cheer1, 1f),
    ("away-pirate-captain", cheer3, 1f),
    ("mangrove-pirate-captain", cheer3, 1f),
    ("kyojin-ninja", cheer2, 1.1f),
    ("atria-gladiator", cheer1, 1f),
    ("eldara-elven-soldier", cheer2, 0.9f),
    ("ironhill-dragon-purple", Clip(unka, "UAttack Wings R"), 1f),
    ("ironhill-dragon-blue", Clip(unka, "UAttack FireBreath L"), 1f),
    // the Dark Fortress (docs/dark-fortress-design.md): the bosses of floors 4, 7, 8 and 9, and the rest for bosses to come
    ("df-behemoth", cheer3, 0.85f),
    ("df-grave-knight", cheer3, 1f),
    ("df-undead", cheer1, 1f),
    ("df-wraith", cheer2, 0.8f),
    ("df-necromancer", cheer2, 0.9f),
    ("df-colossus", cheer3, 0.8f),
    ("df-plague-lord", cheer1, 0.85f),
    // the Emberforge Deeps (floor 5): the wyrm and its whelp roar fire, the ore and the sentry raise their fists
    ("ironhill-dragon-red", Clip(unka, "UAttack FireBreath L"), 1f),
    ("forge-rock", cheer3, 0.8f),
    ("forge-automaton", cheer1, 0.85f),
    ("forge-golem", cheer3, 0.75f),
    // the Moonblossom Keep (floor 6): the tax collector, the crow and the red oni
    ("sam-ashigaru", cheer1, 1f),
    ("sam-tengu", cheer2, 0.9f),
    ("sam-oni", cheer3, 0.8f),
    // the Starfall Court (floor 7): the knight and the rogue salute, the oracle and the queen raise their staves
    ("elf-knight", cheer1, 0.9f),
    ("elf-rogue", cheer2, 1.05f),
    ("elf-oracle", cheer2, 0.85f),
    ("elf-queen", cheer2, 0.7f),
    // the Sunken Fleet (floor 8): the crew and the officers cheer, the siren and the captain raise their arms; the crab,
    // the cow, the bunny and the jelly have rigs of their own and wind up their attack
    ("sea-sailor", cheer1, 0.9f),
    ("sea-siren", cheer2, 0.85f),
    ("sea-brute", cheer3, 0.85f),
    ("sea-figurehead", cheer3, 0.75f),
    ("sea-commodore", cheer1, 0.9f),
    ("sea-captain", cheer2, 0.7f),
    // the Everlasting Noon (floor 9): the soldiers and the vintner cheer, the emperor and the gorgon raise their arms, the
    // senator will not stop; the calf goes on eating and the bunny looks out for whoever is late
    ("noon-centurion", cheer1, 1f),
    ("noon-gorgon", cheer2, 0.85f),
    ("noon-taxman", cheer3, 0.95f),
    ("noon-senator", cheer2, 0.9f),
    ("noon-vintner", cheer3, 1f),
    ("noon-statue", cheer2, 0.6f),
    ("noon-champion", cheer1, 1f),
    ("noon-emperor", cheer2, 0.75f),
    ("noon-calf", Clip("Assets/Low Poly Animated Animals/- Meshes/Animals/Cow/Cow_Eating.anim", null), 1f),
    ("noon-bunny", Clip("Assets/Low Poly Animated Animals/- Meshes/Animals/Rabbit/Rabbit_LookOut.anim", null), 1f),
};
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources/Tower")) UnityEditor.AssetDatabase.CreateFolder("Assets/Resources", "Tower");
var path = "Assets/Resources/Tower/Boss Taunts.asset";
var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<TowerBossTaunts>(path);
if (!asset)
{
    asset = UnityEngine.ScriptableObject.CreateInstance<TowerBossTaunts>();
    UnityEditor.AssetDatabase.CreateAsset(asset, path);
}
asset.Taunts = entries.Select(e => new TowerBossTaunts.Taunt { Model = e.Model, Clip = e.Clip, Speed = e.Speed }).ToArray();
UnityEditor.EditorUtility.SetDirty(asset);
UnityEditor.AssetDatabase.SaveAssets();
return string.Join(", ", entries.Select(e => e.Model + "=" + (e.Clip ? e.Clip.name + " " + e.Clip.length.ToString("0.0") + (e.Clip.isLooping ? " loop" : "") : "MISSING")));
