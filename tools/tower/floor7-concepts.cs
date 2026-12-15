// Run with: unity command eval_file tools/tower/floor7-concepts.cs
//
// Concept paintings for tower floor 7, the elven city (owner 2026-12-15: Elven Realm theme, concepts first): three
// directions for the floor's look and two for its town, in the style and framing of floors 5 and 6
// (tools/tower/floor56-town-concepts.cs). Into Temp/ImageGen/floor7; a picture that is there is skipped. Every picture
// costs money: never run it while its jobs are running (it says so and does nothing).
if (!ImageGen.HasKey) return "no key: enter it in Ravenfall > Image Generator";
var running = ImageGen.Jobs.Where(j => j.Tag != null && j.Tag.StartsWith("floor7:") && j.State == ImageGen.JobState.Running).Select(j => j.Tag).ToList();
if (running.Count > 0) return "already running: " + string.Join(", ", running);
const string Style = "Stylized low-poly 3D game art in the style of a cozy fantasy game, chunky simple shapes, clean flat-shaded polygons, " +
    "gentle ambient occlusion, rich but not garish colours, no text, no letters, no numbers, no user interface, no border, no frame. " +
    "Seen from above at a three-quarter angle like a game camera looking down into a play area, with a few small adventurer characters in the " +
    "foreground (a knight with a shield, a mage in a pointed hat, an archer, a healer in white) for scale. ";
const string Elven = "An elven city of white and pale grey stone high inside a giant tower, at night under a deep blue and violet sky full of " +
    "stars where shooting stars fall. Elegant slim towers with curved leaf-shaped roofs of teal and silver, arches and carved pillars wrapped in " +
    "vines, enormous trees with silver bark and pale blue-white leaves. The elves went cold and strange when their stars began to fall: frost creeps " +
    "out from glowing pale blue crystal shards (fallen stars) stuck in the ground, the light is cool moonlight with a few warm lanterns, eerie but " +
    "beautiful, never grim. ";
const string Town = "A friendly elven village where the climbers rest, at night under a starry sky with a big pale moon, warm lanterns and glowing " +
    "windows against cool blue moonlight, elegant white stone and living wood, slim elves in flowing robes going about their day, a calm and slightly " +
    "silly mood. ";
var concepts = new (string Name, string Prompt)[]
{
    ("floor-a-terraces", Elven + "The play area is a broad paved terrace of the city with wide stairs up to higher terraces, waterfalls pouring off " +
        "the terraces into pools, slim towers and a great arched gate at the back, a few fallen-star crystals with frost spreading round them, and " +
        "silver trees between the buildings. Open space in the middle where fights happen."),
    ("floor-b-canopy", Elven + "The city is built up in the branches of one colossal silver tree: wide wooden and stone platforms ring the trunk, " +
        "joined by curved bridges with railings and hanging lanterns, little round houses sit on the branches, mist far below, the trunk rises out of " +
        "sight above. Open platform in the middle where fights happen, with frost on the leaves and one fallen-star crystal stuck in the bark."),
    ("floor-c-gardens", Elven + "The play area is a moonlit elven garden half fallen into ruin: long reflecting pools with stepping stones, white " +
        "arches and statues of elf heroes, overgrown hedges and pale flowers, broken pillars, and a big fallen star crystal in a crater in the middle " +
        "with frost and blue light spreading out across the paving. Open lawns where fights happen."),
    ("town-a-moonwell", Town + "The village sits among the roots of an enormous silver tree: round white houses with curved leaf roofs are built " +
        "into and between the giant roots, a moonwell of glowing water in the round square in the middle, a tall slim library tower with stacks of " +
        "books on the balcony, a little observatory with a big brass telescope pointed at the falling stars, an inn with a crescent moon sign, " +
        "flower beds and lantern posts."),
    ("town-b-lake", Town + "The village stands on a still lake on stilts and little islands joined by curved white bridges, with a waterfall " +
        "falling into the lake from a cliff behind. Round white houses with teal leaf roofs, a market of stalls on a big floating deck, an inn with a " +
        "crescent moon sign, a library tower on its own island, an observatory with a brass telescope on the cliff top, lanterns reflecting in the water."),
};
System.IO.Directory.CreateDirectory("Temp/ImageGen/floor7");
var started = new System.Collections.Generic.List<string>();
foreach (var c in concepts)
{
    var path = "Temp/ImageGen/floor7/" + c.Name + ".png";
    if (System.IO.File.Exists(path)) continue;
    var options = new ImageGen.Options { Model = ImageGen.Model.Flare, Transparent = false, AutoCutout = false, Quality = "high", Size = "1536x1024" };
    ImageGen.Generate(Style + c.Prompt, path, options, null, "floor7:" + c.Name);
    started.Add(c.Name);
}
return "started " + started.Count + ": " + string.Join(", ", started);
