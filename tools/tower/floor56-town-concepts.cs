// Run with: unity command eval_file tools/tower/floor56-town-concepts.cs
//
// Concept paintings for the towns of tower floors 5 and 6 (the rule: concept pictures first, the owner picks, then the
// town is built): Bellowsend, the dwarven forge town inside the mountain (docs/tower-floor5-handoff.md), and Mistwillow,
// the hot spring village under the castle (docs/tower-floor6-handoff.md). Two directions each, in the style and framing
// of floor 4's (docs/mockups/tower/band4/town-b-ghost-quarter.jpg). Into Temp/ImageGen/towns56; a picture that is there
// is skipped. Every picture costs money: never run it while its jobs are running (it says so and does nothing).
if (!ImageGen.HasKey) return "no key: enter it in Ravenfall > Image Generator";
var running = ImageGen.Jobs.Where(j => j.Tag != null && j.Tag.StartsWith("towns56:") && j.State == ImageGen.JobState.Running).Select(j => j.Tag).ToList();
if (running.Count > 0) return "already running: " + string.Join(", ", running);
const string Style = "Stylized low-poly 3D game art in the style of a cozy fantasy village game, chunky simple shapes, clean flat-shaded polygons, " +
    "gentle ambient occlusion, rich but not garish colours, no text, no letters, no numbers, no user interface, no border, no frame. " +
    "Seen from above at a three-quarter angle like a game camera looking into a town square, with a few small adventurer characters in the " +
    "foreground (a knight with a shield, a mage in a pointed hat, an archer, a healer in white) and friendly townsfolk going about their day. ";
const string Forge = "A warm, friendly dwarven forge town inside a huge cavern in a volcano, lit by forge fires and glowing channels of lava, " +
    "stocky bearded dwarves in aprons, a cozy and slightly silly mood, never grim. ";
const string Onsen = "A peaceful Japanese hot spring village on the slope under a great castle at night, mist and steam, a big pale moon, " +
    "paper lanterns glowing warm, cherry blossom and willow trees, villagers in kimono, a calm and slightly silly mood. ";
var concepts = new (string Name, string Prompt)[]
{
    ("bellowsend-a-great-forge", Forge + "The town is one great round cavern hall built around a single enormous forge in the middle: a towering stone " +
        "furnace with giant leather bellows worked by a water wheel and a chimney that goes up into the rock ceiling. A round cobbled square surrounds it. " +
        "Lava runs in neat stone gutters across the floor under little stone bridges. Round the square stand squat dwarven stone houses with round doors " +
        "and glowing windows, an inn with a huge mug over its door and a bread oven built on a lava vent, a workshop full of half-built brass clockwork " +
        "sentries, rows of anvils, crates of ore and a mine cart on rails."),
    ("bellowsend-b-lava-street", Forge + "The town is a long street on stone terraces along both banks of a slow river of lava in a deep cavern, " +
        "joined by stone arch bridges. Dwarven houses are carved into the cavern walls on several levels with stairs and a chain lift between them, " +
        "brass pipes and big turning gears on the walls, hanging lanterns and red banners over the street, market stalls with ore and bread, an inn " +
        "with a huge mug sign whose oven glows, a smithy with anvils out in front, stalactites above and warm orange light from below."),
    ("mistwillow-a-lantern-street", Onsen + "The town is a village street that climbs gently toward a great closed castle gate at its upper end, " +
        "with a guard standing by the gate. Wooden shops with tiled roofs, paper lanterns and cloth door curtains line the street: a rice cake shop " +
        "with a cat sitting very still in its window, a tea house that leans to one side, a bathhouse with a carp on its sign. Behind and between the " +
        "shops small steaming hot spring pools lie among rocks, with stepping stones, bamboo fences and stone lanterns."),
    ("mistwillow-b-terraced-pools", Onsen + "The town is built on terraces down a hillside, each terrace with its own small steaming hot spring pool " +
        "between rocks and its own wooden house or bath hut on stilts, joined by little red wooden bridges, stairs and stepping stones, with a stream " +
        "running down between them. A leaning tea house sits on a rock, a bathhouse with a carp banner stands at the bottom beside a small market of " +
        "stalls, willow trees hang lanterns over the water, and high above the castle looms on its cliff with a long stair up to its closed gate."),
};
System.IO.Directory.CreateDirectory("Temp/ImageGen/towns56");
var started = new System.Collections.Generic.List<string>();
foreach (var c in concepts)
{
    var path = "Temp/ImageGen/towns56/" + c.Name + ".png";
    if (System.IO.File.Exists(path)) continue;
    var options = new ImageGen.Options { Model = ImageGen.Model.Flare, Transparent = false, AutoCutout = false, Quality = "high", Size = "1536x1024" };
    ImageGen.Generate(Style + c.Prompt, path, options, null, "towns56:" + c.Name);
    started.Add(c.Name);
}
return "started " + started.Count + ": " + string.Join(", ", started);
