// Run with: unity command eval_file tools/whatsnew/whatsnew-pictures.cs
//
// Draws the What's new pictures (Shinobytes.UI.WhatsNew, one per page) with the Image Generator (Ravenfall > Image
// Generator, the user's key) into Temp/ImageGen/whatsnew, in the style of Ravebridge's introduction
// (tools/ravebridge/intro-pictures.cs). Pictures already there are skipped; delete one to draw it again. Copy them as
// JPGs into Assets/World/WhatsNew/Resources/WhatsNew/whatsnew-N.jpg after (tools/whatsnew/README.md).
// Set Only to a few names to draw just those. Every picture costs money: never run it twice while jobs are running.
// v0.9.8 drew whatsnew-098-1 to 6 (2026-12-02); v0.9.7 whatsnew-1 to 9.
// whatsnew-098-1 and 2 drawn again (the owner: the knight held sword and shield in the same hand).
var Only = new[] { "whatsnew-098-1" };
const string Style = "Stylized low-poly 3D game art in the style of a cozy fantasy village game, soft warm lighting, chunky simple shapes, " +
    "clean flat-shaded polygons, gentle ambient occlusion, rich but not garish colours, no text, no letters, no numbers, no user interface, no border, no frame. ";
const string Wide = "Wide cinematic composition, the subject in the middle third so the edges can be cropped, a clear readable silhouette. ";
var pictures = new System.Collections.Generic.List<(string Name, string Prompt)>
{
    // v0.9.8
    ("whatsnew-098-1", "A tall glowing oval portal of swirling teal and violet light standing on a grassy island meadow beside a small wooden village, its rim made of floating broken stones, a faint beam of light arcing from it up into the sky toward a distant giant tower on the horizon; four colourful adventurers, a knight, an archer, a mage and a healer, stepping toward it with weapons ready; the knight is seen from the side, his round shield strapped to his LEFT forearm and his sword in his RIGHT hand on the other side of his body, the two hands clearly apart, one item in each hand and never both in one hand; through the portal a glimpse of a mossy stone ruin; bright afternoon light."),
    ("whatsnew-098-2", "A cracked portal glowing angry red on the edge of a cozy island village, out of it bursts a huge horned stone guardian with glowing eyes and a horde of small skeleton and goblin monsters spilling onto the grass; villagers' houses and a market stall behind, adventurers running in from both sides to fight: in front a knight seen from behind and the side, his round shield strapped to his LEFT forearm and held up in front of him, his sword gripped in his RIGHT hand and raised to strike, the two hands clearly apart, one item in each hand and never both in one hand; an archer drawing a bow and a mage with a glowing staff beside him; red embers in the air, dramatic stormy evening light."),
    ("whatsnew-098-3", "Three scenes side by side in one wide picture, softly blending into each other: on the left a haunted dark castle courtyard with pale blue ghostfire braziers and friendly translucent ghost townsfolk; in the middle a dwarven forge inside a volcano with rivers of glowing lava, great anvils and chains; on the right a serene Japanese castle keep with pink cherry blossom trees, paper lanterns, a red wooden bridge over a pond and a pagoda at dusk."),
    ("whatsnew-098-4", "A woodcutter adventurer standing by a steaming hot spring in a rocky Japanese-style garden, holding a shining golden axe in one hand and a gleaming silver axe in the other, both glowing softly; rising from the hot spring water a gentle luminous water spirit with flowing hair, looking at the woodcutter kindly; an ordinary old iron axe lying on the stones at the water's edge; cherry blossom petals drifting, warm morning light."),
    ("whatsnew-098-5", "An adventurer in sturdy armour standing proudly in a village square at dusk, a wide glowing ring of golden light with runes on the ground around their feet, above them in the night sky a constellation shaped like a branching skill tree with several branches lit up brightly; beside them on a stone pedestal a legendary jagged sword with a soft crimson glow; fellow adventurers of different classes cheering nearby."),
    ("whatsnew-098-6", "A cozy wooden tavern interior with a friendly bearded barkeep behind the counter leaning in to tell a story, on the counter a map with glowing portal marks drawn on it and a small pile of gold coins, adventurers at the tables listening, a notice board with pinned papers, warm candle and fireplace light."),
    ("whatsnew-1", "A small band of colourful adventurers, a knight, an archer and a mage, fighting a towering crowned skeleton king in an overgrown stone ruin with vine-covered pillars; one sword trails fire, an arrow crackles with lightning, the mage's staff throws frost; the knight in the middle holds his round shield by its grip on his left forearm, raised in front of his chest, and swings the flaming sword in his right hand, the shield clearly in his hand and nowhere near his shoulder; dramatic golden evening light."),
    ("whatsnew-2", "A sturdy adventurer in plate armour and a round shield bracing against a green goblin's heavy club blow, the club glancing off the shield in a burst of sparks, a soft warm red glow of vitality around the adventurer, a grassy village square with wooden houses behind."),
    ("whatsnew-3", "Four adventurers standing back to back in a circle, each holding a weapon of a different element: a sword wreathed in flames, an axe coated in glittering ice and frost, a spear crackling with blue lightning, and a dagger dripping glowing green poison, the elements lighting their faces, a dark forest clearing at dusk."),
    ("whatsnew-4", "An adventurer training against a wooden practice dummy in a quiet courtyard at night, above them in the sky a glowing constellation shaped like a branching skill tree, stars joined by golden lines, a few stars brightly lit and the rest faint, a lantern and a weapon rack nearby."),
    ("whatsnew-5", "An adventurer fighting side by side with two loyal pet companions, a small armoured purple beetle creature with glowing spikes and a fluffy fox cub, against a big green slime in a sunny meadow; at the adventurer's feet a speckled egg with a crack of light in its shell."),
    ("whatsnew-6", "A sword lying on a jeweller's wooden workbench with an empty glowing socket in its crossguard, beside it cut gems sparkling in the lamplight: a red ruby, a blue sapphire, a green emerald, a yellow topaz and a purple amethyst, a pair of tweezers, a small anvil and a clan banner on the wall behind."),
    ("whatsnew-7", "A gigantic ancient tower standing alone on its own small rocky islet in a turquoise sea, rising in clear stacked sections: a mossy overgrown stone base with trees and waterfalls, above it a frozen icy section with blue crystals and glowing runes, above that a section ringed by dark storm clouds with violet lightning, and at the very top a dark spiked fortress fading into the clouds; at its foot a little stone plaza with a great glowing gate, a wooden pier with a small ferry boat arriving, tiny adventurers walking up to the gate, bright daylight with soft clouds."),
    ("whatsnew-8", "Three adventurers in matching class outfits posing proudly in a cozy armorer and tailor's shop: a mage in flowing deep blue robes embroidered with silver stars and a tall hat, a tank in heavy layered plate armour with a big tower shield, and a ranger in fitted green leathers with a hooded cloak and a longbow; armour stands, a wardrobe of outfits, bolts of linen cloth and tanned leather hides on the shelves, warm lamp light."),
    ("whatsnew-9", "A dark fortress hall with torches: in the middle a huge armoured brute boss slams its fist into the stone floor inside a glowing red warning circle, and at the circle's edge an agile adventurer vanishes in a white puff of smoke, leaving a small wooden log tumbling where they stood, while a second adventurer reappears outside the circle as a dark violet shadow taking shape; on a pedestal to the side a legendary jagged black sword with a soft crimson glow and a dark violet gem glinting."),
};
if (!ImageGen.HasKey) return "no key: enter it in Ravenfall > Image Generator";
var running = ImageGen.Jobs.Where(j => j.Tag != null && j.Tag.StartsWith("whatsnew:") && j.State == ImageGen.JobState.Running).Select(j => j.Tag).ToList();
if (running.Count > 0) return "already running: " + string.Join(", ", running);
System.IO.Directory.CreateDirectory("Temp/ImageGen/whatsnew");
var started = new System.Collections.Generic.List<string>();
foreach (var p in pictures)
{
    if (Only.Length > 0 && System.Array.IndexOf(Only, p.Name) < 0) continue;
    var path = "Temp/ImageGen/whatsnew/" + p.Name + ".png";
    if (System.IO.File.Exists(path)) continue;
    var options = new ImageGen.Options { Transparent = false, AutoCutout = false, Quality = "high", Size = "1792x864" };
    ImageGen.Generate(Style + Wide + p.Prompt, path, options, null, "whatsnew:" + p.Name);
    started.Add(p.Name);
}
return "started " + started.Count + ": " + string.Join(", ", started);
