// Run with: unity command eval_file tools/tower/floor89-concepts.cs
//
// Concept paintings for tower floors 8 (the Sunken Fleet) and 9 (the Everlasting Noon), a picture for each place that gets
// modelled (owner 2026-12-26: likes both themes; docs/tower-floors-8-9-design.md). The names to paint are read from
// %TEMP%/floor89-concepts.txt, one a line. Into Temp/ImageGen/floor89; a picture that is there is skipped. Every picture
// costs money: never run it while its jobs are running (it says so and does nothing).
if (!ImageGen.HasKey) return "no key: enter it in Ravenfall > Image Generator";
var running = ImageGen.Jobs.Where(j => j.Tag != null && j.Tag.StartsWith("floor89:") && j.State == ImageGen.JobState.Running).Select(j => j.Tag).ToList();
if (running.Count > 0) return "already running: " + string.Join(", ", running);
const string Style = "Stylized low-poly 3D game art in the style of a cozy fantasy game, chunky simple shapes, clean flat-shaded polygons, " +
    "gentle ambient occlusion, rich but not garish colours, strong readable silhouettes, no text, no letters, no numbers, no user interface, " +
    "no border, no frame. Seen from above at a three-quarter angle like a game camera looking down into a play area, with a few small adventurer " +
    "characters in the foreground (a knight with a shield, a mage in a pointed hat, an archer, a healer in white) for scale. The ground where " +
    "they fight is wide, calm and open, the tall scenery stands round the edges. ";
const string Sea = "The floor of a sea that has gone dry, high inside a giant magic tower: the tide went out and forgot to come back, so the whole " +
    "sea now hangs overhead as a glowing turquoise ceiling of water, with slow caustic light falling through it in soft shafts and the dark shadow of " +
    "a whale gliding far above. Everything stands in air, nobody swims. Rippled pale sand, dark teal rock, coral in pink, orange and violet, kelp " +
    "that still sways, barnacles, and small warm ship lanterns against the deep blue-green. Mysterious and a little silly, never grim. ";
const string SeaTown = "A friendly village on the dry floor of a vanished sea where the climbers rest, under a glowing turquoise ceiling of water that " +
    "hangs far overhead with soft light falling through it. Warm lanterns and glowing windows, pale sand paths, coral gardens, villagers going about " +
    "their day, a calm and slightly silly mood. ";
const string Noon = "A golden empire of white marble built on top of the clouds, high inside a giant magic tower, where it is always exactly noon: a " +
    "huge ornate golden sun hangs straight overhead, held in place by long golden chains, bright clear daylight, deep blue sky, short crisp shadows, a sea of " +
    "white clouds far below. White and cream marble, terracotta roofs, gold trim, crimson banners, olive and cypress trees, turquoise water. " +
    "Splendid, sunny and a little ridiculous, as if a feast has gone on for a thousand years. ";
const string NoonTown = "A sleepy friendly town of white houses with terracotta roofs on a hill above the clouds, where it has been noon for a thousand years and " +
    "nobody has slept: striped awnings, big parasols and hammocks everywhere, villagers yawning in the shade, bright clear daylight, deep blue sky, a " +
    "huge golden sun straight overhead held by golden chains, olive trees, turquoise fountains, a calm and slightly silly mood. ";
var concepts = new Dictionary<string, string>
{
    ["8-graveyard"] = Sea + "The play area is a wide sandy clearing in a graveyard of sailing ships: a great wooden hull broken in two lies on its side and its " +
        "ribs arch over the way in like a gate, fallen masts make ramps and bridges between wrecks, torn sails hang like awnings, an anchor as big as " +
        "a house is stuck in the sand, more wrecks fade into the blue haze behind.",
    ["8-kelp"] = Sea + "The play area is a winding sandy path that opens into round clearings between towering forests of kelp as tall as trees, with broad ribbon " +
        "leaves in deep green and gold, huge coral fans and brain corals like boulders, glowing jellyfish floating in the air like lanterns, and one giant " +
        "open clam with a pearl that shines.",
    ["8-cave"] = Sea + "The play area is a smugglers' cave seen with its roof cut away: a chain of dark rock chambers joined by short tunnels, the entrance is a giant " +
        "stone skull, heaps of gold coins and treasure chests, wooden walkways and rope bridges over glowing turquoise tide pools, ship lanterns on " +
        "poles, stalagmites round the edges.",
    ["8-port"] = Sea + "The play area is the main street and square of a drowned harbour town that stands dry again: crooked colonial houses in faded pink, yellow and " +
        "blue leaning on each other, covered in barnacles, coral and hanging weed, broken piers that end in mid air, a dry fountain, and wide stone stairs up " +
        "to a round stone fort with cannons at the far end.",
    ["8-flagship"] = Sea + "The play area is the inside of one enormous flagship seen with the upper decks cut away: a row of wide wooden halls with plank floors, " +
        "a gun deck with rows of cannons, a grand captain's dining hall with a long table and chandeliers hanging crooked, a cargo hold, curved wooden ribs and " +
        "portholes of turquoise light along the walls, wide doorways and short stairs between the halls.",
    ["8-maelstrom"] = Sea + "The play area is a grand round boss arena at the still eye of a gigantic whirlpool: a wide circular floor of pale stone and sand with a giant " +
        "inlaid compass rose, all around it a towering wall of water spirals upward to the sea overhead, frozen in the middle of its turn, with broken ships " +
        "caught in the spiral, huge kraken tentacles curl over the edge, and at the back the stern of a ghostly flagship forms a throne for a drowned " +
        "pirate captain.",
    ["8-town-a"] = SeaTown + "In the middle stands a tall red and white striped lighthouse on a rock, its lamp still lit, with a spiral stair round it. Round it cozy houses are made " +
        "of upturned boats with chimneys, round portholes and little doors, an inn is built into the carved stern of a great ship, a fish market with empty stalls, a " +
        "smithy under a whale skeleton, coral gardens, strings of lanterns between masts.",
    ["8-town-b"] = SeaTown + "The village climbs the terraces of a big coral reef round a sheltered sandy square: houses inside giant spiral seashells and upturned boats with warm " +
        "round windows, stairs cut in the reef, a slim white lighthouse at the top, an inn in the stern of a stranded galleon, a tide pool with ducks, a market " +
        "under patched sails.",
    ["9-steps"] = Noon + "The play area is a broad marble terrace on a grand processional stair that climbs up out of the clouds, flanked by colossal lion statues and cypress " +
        "trees, a high aqueduct with many arches crosses behind and pours thin waterfalls, higher terraces and a golden temple rise at the back.",
    ["9-vineyards"] = Noon + "The play area is a sunny courtyard among terraced vineyards and golden wheat fields: long trellises heavy with purple grapes, a round threshing " +
        "floor of pale stone in the middle, a white villa with red roofs, giant wine jars and barrels, a wine press, olive trees, low stone walls.",
    ["9-forum"] = Noon + "The play area is the great forum, a wide paved square with a mosaic of the sun, lined with temples and colonnades, crimson banners, market " +
        "stalls, statues of the same smug emperor in many poses, a triumphal arch at the far end.",
    ["9-colosseum"] = Noon + "The play area is a grand round boss arena, a huge colosseum of white marble and gold standing on the clouds: pale sand floor with a golden sun " +
        "mosaic, tall marble pillars in a ring that throw sharp shade, tiers of seats full of stone statues instead of people, crimson awnings, the giant " +
        "golden sun hangs low right above it on golden chains, an imperial throne box at the back.",
    ["9-town"] = NoonTown + "In the middle a square with a giant sundial whose shadow never moves, an inn with thick curtains and a sign with a crescent moon, a lamp shop " +
        "with a hundred unlit lamps, a smithy, a bakery, stairs and terraces, hammocks strung between the columns of an old temple.",
};
var wanted = System.IO.File.ReadAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "floor89-concepts.txt")).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
System.IO.Directory.CreateDirectory("Temp/ImageGen/floor89");
var started = new List<string>();
foreach (var name in wanted)
{
    if (!concepts.TryGetValue(name, out var prompt)) { started.Add(name + "?"); continue; }
    var path = "Temp/ImageGen/floor89/" + name + ".png";
    if (System.IO.File.Exists(path)) continue;
    var options = new ImageGen.Options { Model = ImageGen.Model.Sunburst, Transparent = false, AutoCutout = false, Quality = "high", Size = "1536x1024" };
    ImageGen.Generate(Style + prompt, path, options, null, "floor89:" + name);
    started.Add(name);
}
return "started " + started.Count + ": " + string.Join(", ", started);
