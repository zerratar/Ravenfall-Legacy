// Run with: unity command eval_file --file tools/quests/quest-ui-pictures.cs
//
// Draws the quest window's pictures with the Image Generator (Ravenfall > Image Generator, the user's key) into
// Temp/ImageGen/questui: a scene for each stream quest kind (opaque, for the offer cards), the stories' and empty
// states' subjects and the small reward icons (transparent). Pictures already there are skipped; delete one to draw it
// again. tools/quests/quest-ui-install.cs shrinks them into Assets/World/Quests/Resources/QuestUI afterwards. Names ending
// in -wide are banners for the website's quest page (1792x672), which the install leaves out.
// Set Only to a few names to draw just those (the first test).
var Only = new string[0];
const string Style = "Stylized low-poly 3D game art in the style of a cozy fantasy village game, soft warm lighting, chunky simple shapes, " +
    "clean flat-shaded polygons, gentle ambient occlusion, rich but not garish colours, no text, no letters, no border, no frame. ";
const string Scene = "Square composition, the subject centred with a little room round it, a simple darkened backdrop that fits the subject. ";
const string Cutout = "Isolated subject on a fully transparent background, no backdrop, no ground plane beyond a small base, no shadow outside the subject. ";
var pictures = new System.Collections.Generic.List<(string Name, bool Transparent, string Prompt)>
{
    // the stream quest cards, one per objective
    ("quest-fish", false, "A blue fish leaping out of splashing water beside a fishing hook on a line, deep blue water backdrop."),
    ("quest-ore", false, "A wooden-handled iron pickaxe resting on grey rocks with glinting blue ore crystals, dark cave backdrop."),
    ("quest-wood", false, "A woodcutter's axe stuck in a tree stump with a small stack of cut logs and wood chips, forest backdrop."),
    ("quest-wheat", false, "Golden wheat sheaves tied with twine beside a sickle in a small field, warm sunset sky backdrop."),
    ("quest-herbs", false, "A small woven basket of fresh green herbs and flowers on mossy ground, soft meadow backdrop."),
    ("quest-kill", false, "A green goblin with a crude club facing a raised knight's sword and round shield, misty field backdrop."),
    ("quest-make", false, "A blacksmith's anvil with a hammer and a glowing hot sword blade, sparks, dim forge backdrop."),
    ("quest-levels", false, "A glowing golden upward arrow rising out of an open spell book with stars, soft purple backdrop."),
    ("quest-raid", false, "A huge horned raid boss silhouette looming over a group of tiny heroes with raised swords, red stormy backdrop."),
    ("quest-dungeon", false, "A stone dungeon entrance in a mossy rock wall with a burning torch beside it and two crossed swords in front, dark backdrop."),
    ("quest-hero", false, "A heroic knight standing on a castle bridge holding a shield up against a wave of small monsters, dusk backdrop."),
    // the stories and the empty states
    ("story-runestone", true, "An ancient standing runestone with glowing teal runes on a small grassy base with a few rocks."),
    ("story-bananas", true, "A bunch of ripe yellow bananas."),
    ("story-roadwest", true, "A torn old parchment map with a dotted path and a red X, pinned to a tree stump by a hand axe, small ferns and rocks round the stump."),
    ("story-ravebridge", true, "A small fantasy castle with a stone bridge over a river, red roofs, on a little grassy island base."),
    ("empty-board", true, "A wooden village notice board with a pinned parchment, beside a rolled scroll with a red wax seal, an ink pot with a white feather quill and small grass tufts, on a flat stone base."),
    ("village-houses", true, "Three small cozy medieval village cottages with warm lit windows, thatched and red roofs, on a little grassy base."),
    // Ravebridge's island quests (the quest window's Ravebridge tab), and one for every bounty
    ("rb-defend", true, "A sturdy wooden castle gate with a round shield and two crossed swords leaning against it, a torch beside it."),
    ("rb-windmill", true, "A small stone windmill with wooden sails, three big wooden cogs lying at its foot, on a little grassy base."),
    ("rb-cook", true, "A tall birthday cake on a wooden board beside an egg, a small bucket of milk and a pot of flour."),
    ("rb-ghost", true, "A friendly pale blue ghost floating above an old gravestone, holding a skull."),
    ("rb-goblins", true, "Two crude goblin armour chestplates, one dyed red and one dyed blue, propped against a wooden war banner."),
    ("rb-bridge", true, "A short mended wooden plank bridge section with a hammer, a pile of nails and fresh planks."),
    ("rb-talisman", true, "A glowing teal stone talisman on a cord, humming with faint runes, on a small pile of pale crystals."),
    ("rb-romance", true, "A folded love letter sealed with a red wax heart, tied to a small bunch of wildflowers."),
    ("rb-cows", true, "Two brass cowbells on leather collars, one with a little gold star tag."),
    ("rb-sauce", true, "A small cooking pot of bubbling orange sauce with two river trout, onions and a little spice pouch beside it."),
    ("rb-vampire", true, "A closed dark wooden coffin with a sharp wooden stake and a braid of garlic bulbs lying on its lid."),
    ("rb-bounty", true, "A parchment bounty notice pinned to a wooden post with a dagger, a small coin pouch hanging below it."),
    // the small reward icons
    ("icon-coin", true, "A single shiny gold coin seen from the front, slightly tilted, with a simple embossed emblem. Game UI icon."),
    ("icon-wood", true, "Three cut wooden logs stacked. Game UI icon."),
    ("icon-ore", true, "A grey rock chunk with blue glinting ore crystals. Game UI icon."),
    ("icon-fish", true, "A single blue fish seen from the side. Game UI icon."),
    ("icon-wheat", true, "A small bundle of golden wheat ears. Game UI icon."),
    ("icon-loyalty", true, "A round orange and gold medal badge with a simple flag emblem in the middle. Game UI icon."),
    // the quest chains (the website's quest page), and a banner for each
    ("chain-cat", true, "A plump ginger tabby cat sitting upright with a little bell on a red collar and a small fish tail sticking out of its mouth, on a little grassy base."),
    ("chain-fish", true, "A comically huge silver sprat leaping out of a small splash of water, a snapped fishing line hanging from its mouth."),
    ("chain-founder", true, "A heroic stone statue of an adventurer on a stone plinth holding something odd aloft, on a small grassy base with a few rocks."),
    ("chain-pumpkin", true, "A grinning carved jack-o'-lantern pumpkin wearing a small tilted golden crown, a candle glowing inside, curling vines and a smaller pumpkin beside it."),
    ("chain-shipwright", true, "A small new wooden rowboat resting on a shipwright's wooden trestles, a mallet, a saw and a coil of rope beside it."),
    ("chain-cat-wide", false, "A cozy harbour at dusk, wooden docks with fishing nets, crates and barrels, a ginger cat's tail disappearing behind a barrel, warm lantern light."),
    ("chain-fish-wide", false, "A calm lake at golden hour, a little wooden pier with an old fishing rod propped up on it, the shadow of a huge fish under the water."),
    ("chain-founder-wide", false, "A small village square at sunrise, a statue covered with a cloth on a plinth in the middle, cottages round it and bunting overhead."),
    ("chain-pumpkin-wide", false, "A pumpkin patch at dusk with glowing carved jack-o'-lanterns, a wooden fence and a lantern hanging from a post, an orange evening sky."),
    ("chain-warden", true, "A tall warden's spear leaning on a mossy wooden gate post with a lit iron lantern hanging from it, a big rusty iron key ring and a few iron ore chunks at its foot, on a small grassy base."),
    ("chain-bramble", true, "A cluttered herbalist's table: a stone mortar and pestle, bundles of dried herbs, a few brown mushrooms, a bubbling green potion flask and a spiral snail shell, on a small mossy base."),
    ("chain-nibbles", true, "A tiny fluffy brown bunny with a blue ribbon round its neck nibbling a big green cabbage beside a small stone well, on a small grassy base."),
    ("chain-warden-wide", false, "A mossy stone wall with an old wooden gate and two lit braziers at dusk, a lone warden with a spear by it, a giant ancient stone tower wrapped in vines rising into the clouds behind."),
    ("chain-bramble-wide", false, "A crooked little herbalist's hut with a mossy roof in a lush herb garden at golden hour, drying herbs hanging under the eaves, a cauldron steaming outside, big mushrooms by the path."),
    ("chain-nibbles-wide", false, "A cozy mossy hamlet square with a stone well in the morning, a cabbage on the well's edge and little bunny footprints leading off towards a giant vine-covered tower in the distance."),
    ("chain-shipwright-wide", false, "A shipwright's wooden slipway on a small island shore at sunset, a half built boat hull on trestles, tools and timber round it, the sea beyond."),
    // the twelve chains of 2026-11-20 (v0.9.7), and a banner for each
    ("chain-whiskers", true, "A plump ginger tabby cat wearing a tiny black pirate captain's hat, sitting proudly on a rolled treasure map, a small bowl of milk and a little flag with a white fishbone on it beside him, on a small wooden deck base."),
    ("chain-bigfish", true, "An enormous old silver fish with a scarred lip and three broken fishing hooks hanging from its mouth leaping out of a big splash of water, a tiny bent fishing rod beside it."),
    ("chain-knock", true, "A dark mine tunnel entrance framed with heavy timber in a rock face, a lit miner's lantern hanging beside it, a pickaxe leaning on an ore cart full of glittering ore, two round glowing eyes deep in the dark of the tunnel."),
    ("chain-oak", true, "A grumpy ancient oak tree with a frowning face in its bark and a small white bandage on its trunk, a woodcutter's axe stuck in the ground beside it, on a small grassy base."),
    ("chain-critic", true, "A tall black top hat and a monocle resting on a small notebook with a feather quill, beside a silver serving dome lifted off a plate with one steaming pie."),
    ("chain-hiccup", true, "A round glass potion flask with bubbles floating up out of it, bundles of yarrow, lavender and chamomile flowers tied with twine beside it, on a small wooden board."),
    ("chain-tallknight", true, "Three small green goblins standing on each other's shoulders inside one very long brown coat, a knight's helmet on the top one, a goblin's eyes peeking out between the buttons and goblin feet at the bottom."),
    ("chain-kennel", true, "A wooden kennel with a grey wolf pup peeking out of it, a food bowl, a leather leash and a wooden whistle beside it, on a small grassy base."),
    ("chain-postman", true, "A worn leather mail satchel overflowing with letters and a small parcel tied with string, a brass post horn beside it and a seagull perched on top."),
    ("chain-taster", true, "Three different drinks on a round wooden tray: a mossy green ale in a wooden mug, a frosty blue mead in a drinking horn on a stand, and a pale sky blue drink in a glass with a tiny cloud floating on top."),
    ("chain-ballad", true, "A wooden lute with a feathered bard's cap hanging on its neck, standing in an open lute case with a few gold coins and a rolled sheet of music."),
    ("chain-magpie", true, "A black and white magpie perched on the rim of a twig nest full of glittering gems, a blue sapphire, a green emerald, a red ruby, a yellow topaz and a clear diamond, on a short branch."),
    ("chain-whiskers-wide", false, "A small pirate ship flying a flag with a white fishbone, anchored off a sandy island at sunset, pirates lounging on deck and a tiny ginger cat asleep on the ship's wheel."),
    ("chain-bigfish-wide", false, "A cold northern fjord with dark deep water under snowy cliffs, a small fishing boat dwarfed by the huge shadow of a fish gliding beneath it."),
    ("chain-knock-wide", false, "Deep inside a vast mine lit by lanterns and glowing ore veins, wooden walkways and ore carts on rails, and a huge dark doorway at the far end of the cavern."),
    ("chain-oak-wide", false, "A sunlit old forest clearing with one enormous ancient oak in the middle with a frowning face in its bark, tree stumps round it and shafts of light through the leaves."),
    ("chain-critic-wide", false, "A cozy tavern dining room in warm candle light, one long table set with many dishes, a stranger in a tall black hat writing in a little book, a nervous cook peeking from the kitchen door."),
    ("chain-hiccup-wide", false, "A cluttered herbalist's cottage with shelves of bottles and a steaming cauldron, soap bubbles drifting through the air, an old man sitting up in bed with his hand on his chest, warm light."),
    ("chain-tallknight-wide", false, "A blacksmith's forge at dusk, a burly smith with a measuring tape looking up at a suspiciously tall swaying figure in a very long coat and a knight's helmet, suits of armour on stands, the forge glowing."),
    ("chain-kennel-wide", false, "A fenced animal yard beside a red barn in the morning, wooden kennels, a bunny, a calf and a wolf pup playing in the grass, a grizzled kennel master leaning on the fence."),
    ("chain-postman-wide", false, "A small sailing boat loaded with mail sacks crossing a bright blue sea between several small green islands, seagulls following it, a lighthouse far off."),
    ("chain-taster-wide", false, "A cozy tavern inside a mossy stone tower, a bearded innkeeper polishing a mug behind a bar grown over with moss, barrels and warm lanterns, a great stone stair seen through the window."),
    ("chain-ballad-wide", false, "A village square in the evening, a bard standing on a barrel singing with a lute to a small cheering crowd by lantern light, bunting overhead."),
    ("chain-magpie-wide", false, "A tall old tree at dawn with a big untidy nest glittering with gems and trinkets, a magpie flying in with a gold ring in its beak, misty hills behind."),
    // the chains that had no picture of their own (tower town chains, keepsakes, v0.9.8), and a banner for each
    ("chain-honest", true, "A shining golden axe and a silver axe crossed above a small steaming hot spring pool, a faint friendly glowing water spirit rising from it, on a small rocky base."),
    ("chain-embers", true, "A glowing hot ring held in blacksmith's tongs over a small anvil dusted with snow, sparks and a little steam, a hammer leaning on the anvil, on a small snowy base."),
    ("chain-tove", true, "A round hole in thick blue ice with a fishing line going into it, a little wooden stool, a bucket with a fish and an icicle amulet on a string beside it, on a small snowy base."),
    ("chain-duck", true, "A very big floppy purple hat with a little yellow duck peeking out from under its brim, a yellow rubber duck beside it, on a small snowy base."),
    ("chain-windlass", true, "A ship's wooden windlass drum wound with thick rope, a brass ring wrapped in a twisted strand of sail rope hanging from its handle, on a small wooden deck base."),
    ("chain-bottled", true, "A glass jar on a chain with a tiny swirling thunderstorm and a lightning bolt inside, a cork stopper, small sparks round it, coils of copper wire beside it on a small wooden base."),
    ("chain-woolly", true, "A fluffy white sheep floating happily on a small white cloud, a brass bell on a red collar round its neck."),
    ("chain-mayor", true, "A heavy old gold signet ring beside a rolled decree with a red wax seal, a wax seal stamp and a mayor's gold chain of office, faint pale green ghostly glow, on a small stone base."),
    ("chain-lanterns", true, "An iron street lantern burning with a green ghostfire flame on a short post, a long wooden lamplighter's pole leaning on it, a glass bead with a green flame on a cord hanging from it, on a small cobbled base."),
    ("chain-mittens", true, "A black and white cat with white paws curled up asleep on a small patchwork quilt, one long glowing whisker floating above him."),
    ("chain-masterwork", true, "A plain perfectly round gold ring glowing on a dwarven anvil beside a heavy smith's hammer and a chunk of rich ore, molten lava glow, on a small dark rock base."),
    ("chain-recall", true, "A small brass clockwork governor with two spinning fly-balls and gears beside the brass head of a sentry automaton with glowing eyes and a wrench, on a small brass plate base."),
    ("chain-pebble", true, "A smooth round grey rock with two painted eyes and a tiny smile, a much smaller grey pebble beside it, on a small rocky base."),
    ("chain-gatepass", true, "A large red lacquered Japanese style wooden gate with gold studs, a soldier's spear leaning on it and a jade archer's thumb ring hanging from a nail on a red cord."),
    ("chain-teatime", true, "A small ceramic bowl of frothy green tea beside a bamboo whisk, a few tea leaves and a carved jade tea leaf charm on a cord, on a small mossy stone base."),
    ("chain-luckycat", true, "A white porcelain beckoning cat figurine with one paw raised, a red collar with a gold bell, holding a gold coin in the other paw."),
    // Glimmerroot (floor 7's town): their -wide banners are captures of the town itself (tools/quests/glimmerroot-banners.cs)
    ("chain-silvergate", true, "A tall closed elven gate with a pointed arch, deep teal green doors decorated with silver branches and a pale glowing four pointed star where the doors meet, a small wooden chair with a red cushion standing empty beside it and a lit lantern, on a small pale stone base."),
    ("chain-wishes", true, "A big round glass jar with a cork, full of small glowing yellow and pale blue stars, a tiny folded paper note tied to its neck with twine, a straw broom leaning against it and a few fallen stars on the ground, on a small stone base."),
    ("chain-starling", true, "A round woven basket full of tiny glowing yellow stars with a small white bunny curled up asleep among them, one very small star with a sleepy smile resting on the bunny, a sprig of lavender beside the basket."),
    // Saltlantern (floor 8's town): banners from the town itself (tools/quests/saltlantern-banners.cs)
    ("chain-lastlight", true, "A stubby red and white striped lighthouse with a big glowing yellow lamp and a little wooden door, standing on a small dark rock on dry sand, a coil of hemp rope, a small oil can and pink coral at its foot."),
    ("chain-freshfish", true, "A small wooden market stall with a blue and white striped awning, on it a neat row of smooth stones painted to look like fish with big round eyes, and one real shiny salmon lying proudly in the middle, on a small sandy base."),
    ("chain-bottlepost", true, "A red wooden post box on a post with its little flag up, three sea green glass bottles with corks and rolled letters inside stacked round its foot, one bottle sticking out of the slot, a starfish, on a small sandy base."),
    ("chain-longshadow", true, "A white marble sundial with a golden gnomon on a short round pedestal, casting one long soft dark shadow across its small marble base, a golden sun ornament hanging on a broken chain beside it, a sprig of laurel."),
    ("chain-darkestroom", true, "A cozy little bed with a plump white pillow and a dark blue blanket, half hidden behind a heavy purple velvet curtain on a golden rail, a silver sleep mask on the pillow and a small golden crescent moon hanging above."),
    ("chain-firstlamp", true, "A golden street lantern on a short dark iron post, glowing warm yellow for the first time, a red ribbon with a big bow round the post, two small unlit clay oil lamps at its foot, on a small white marble base."),
    ("chain-lamplight", true, "An old brass lantern glowing warm on an iron hook post, a hand axe and a few cut logs at its foot, on a small mossy base."),
    ("chain-welcome", true, "A polished round glass lens in a brass rim beside a steaming cup and a folded red wool blanket, on a small snowy base."),
    ("chain-voyage", true, "A dented brass compass lying open on a pile of rolled maps beside a battered brown explorer's hat."),
    ("chain-archive", true, "A towering wobbly stack of old leather-bound books with one dusty tome sliding out from the bottom, a pair of round spectacles on top, a faint ghostly glow."),
    ("chain-notacow", true, "A curly white powdered judge's wig with one corner nibbled resting on a wooden gavel, a tuft of hay beside it."),
    ("chain-speckled", true, "A large egg with orange and red speckles glowing warm and smoking slightly, nestled in a straw nest among a few ordinary white hen's eggs."),
    ("chain-whatsnew", true, "A glowing swirling blue portal in a stone arch, a rolled scroll with a red wax seal and two crossed swords in front of it, on a small rocky base."),
    // the winter festival chain (v0.9.8.3, docs/winter-festival-design.md)
    ("chain-sleigh", true, "A small wooden sleigh with a mended runner, a sack of wrapped presents on it, and a little reindeer calf with a bright glowing red nose peeking round it, on a small snowy base."),
    ("chain-honest-wide", false, "A steaming hot spring in a misty pine forest at dawn, a glowing friendly water spirit rising from the pool holding up a golden axe and a silver axe, a tree stump and chopped logs on the bank."),
    ("chain-embers-wide", false, "A snowed-in mountain village forge glowing warm orange at dusk, a sturdy woman blacksmith hammering at the anvil, icicles on the roof, cold blue mountains and a frozen tower behind."),
    ("chain-tove-wide", false, "A frozen lake under a pale winter sky, an old man with icicles in his long white beard sitting on a stool by a hole in the ice with a fishing line, snowy pines and a mountain village behind."),
    ("chain-duck-wide", false, "A snowy mountain pond with ducks waddling on the ice, one grand duck wearing a tiny crown among them, a girl in a very big floppy hat watching from the bank, a cozy snowy village behind."),
    ("chain-windlass-wide", false, "A sailing ship with bare masts moored at a windswept harbour high above the clouds, a storm swirling round a tall spire in the distance, small sky pirate ships riding the storm clouds."),
    ("chain-bottled-wide", false, "A ramshackle wooden shed on a windy cliff full of glass jars, a copper lightning rod on its roof struck by a bolt of lightning, a small inventor with smoking eyebrows cheering, dark storm clouds."),
    ("chain-woolly-wide", false, "A bright windy harbour town above a sea of clouds, a shepherd girl pointing up at a fluffy cloud that has four little legs and a sheep's face, ducks flying round it, docks and ships below."),
    ("chain-mayor-wide", false, "A misty ghostly old town at night lit by pale green lanterns, crooked houses, a thin ghostly mayor in a chain of office reading a very long scroll in front of a town hall, a ruined citadel looming behind."),
    ("chain-lanterns-wide", false, "A foggy ghost town street at night lined with iron lanterns all burning green, a tall ghost lamplighter with a long pole relighting one, wisps of wraiths drifting overhead."),
    ("chain-mittens-wide", false, "A cozy old bedroom at night, a small translucent ghost girl asleep in bed and a real black and white cat curled up at her feet, moonlight through the window, fluffy dust bunnies peeking from under the bed."),
    ("chain-masterwork-wide", false, "A dwarven forge carved into the side of a volcano, rivers of glowing lava, a grumpy dwarf with a singed beard holding up a tiny plain ring to the forge light."),
    ("chain-recall-wide", false, "A dwarven clockwork workshop full of gears, pipes and steam, rows of brass sentry automatons, one saluting, a dwarf woman in brass goggles writing on a clipboard."),
    ("chain-pebble-wide", false, "A busy dwarven mining town in a big cavern lit by forges and lanterns, a little dwarf child holding up a smooth grey rock with painted eyes, mine carts and goblin miners in the background."),
    ("chain-gatepass-wide", false, "A misty Japanese style mountain town with cherry trees and a pagoda, an old soldier standing very straight beside a huge red gate, paper lanterns glowing."),
    ("chain-teatime-wide", false, "A calm tea house in a misty bamboo garden by a koi pond, a tea master kneeling and whisking a small bowl of tea, cherry blossom petals drifting, soft moonlight."),
    ("chain-luckycat-wide", false, "A small bakery shop front in a misty Japanese style town, a white beckoning cat figurine in the window waving, a girl with flour on her nose in the doorway, crow masked tengu perched on the rooftops."),
    ("chain-lamplight-wide", false, "A mossy hamlet at dusk with old lamp posts glowing warm along the paths, an old man with small lanterns hanging from every finger, a giant vine-covered tower rising behind."),
    ("chain-welcome-wide", false, "A cozy campfire on a snowy cliff ledge high on a tower, a kind woman handing out blankets and cups to cold newcomers sitting round it, snowy mountains and a frozen town far below."),
    ("chain-voyage-wide", false, "A small sailing ship leaving a busy harbour, an explorer in a battered hat tripping over a coil of rope on deck, islands with a volcano and a snowy peak on the horizon."),
    ("chain-archive-wide", false, "An enormous ghostly library with book stacks taller than houses, floating candles, a ghostly archivist with round spectacles peering over a mountain of books."),
    ("chain-notacow-wide", false, "A steaming hot spring in a Japanese style mountain town, an old fellow in a long judge's robe and a curly powdered wig sitting on a stone bench in the steam, a cow's tail poking out from under his robe, a gavel and a tuft of hay beside him."),
    ("chain-speckled-wide", false, "A cozy tavern pantry with shelves of jars and sacks, a basket of hen's eggs and in the middle one big speckled egg glowing warm like an ember, a curious barkeep peeking round the door."),
    ("chain-whatsnew-wide", false, "A green island at dusk with a glowing swirling blue portal in a ring of standing stones, adventurers with a sword in each hand walking towards it, a beam of light rising from a distant tower."),
    ("chain-sleigh-wide", false, "A snowy village at dusk with warm lit windows, a wooden sleigh with presents by a big decorated tree, a little reindeer calf with a glowing red nose, snowflakes falling."),
    // achievements with no picture of their own elsewhere (the others reuse the quest and item pictures)
    ("ach-alchemist", true, "A round glass potion flask of bubbling glowing green liquid with a cork, beside a small stone mortar and pestle and a sprig of herbs."),
    ("ach-allround", true, "A sturdy leather adventurer's backpack with a rolled bedroll, a small pickaxe, a fishing rod and a sword hilt poking out of it."),
    ("ach-generous", true, "A small wrapped gift box with a red ribbon bow beside an open leather pouch spilling a few gold coins."),
    ("ach-helper", true, "A rolled parchment quest scroll with a red wax seal tied with twine, leaning on a small round wooden shield painted with a heart."),
    ("ach-quitter", true, "A small white surrender flag on a stick planted in the ground beside a dropped, crumpled parchment."),
    ("ach-storyteller", true, "A stack of three old leather-bound story books, an open one on top with a feather quill and a lit candle beside it."),
    ("ach-wrong", true, "A colourful red and yellow jester's cap with little brass bells, resting on a rolled riddle scroll."),
    ("ach-climber", true, "A tall slender mossy stone tower wrapped in green vines rising into a few small clouds, a tiny banner flying from its top, a coil of climbing rope at its foot, on a small grassy base."),
    ("ach-nibbled", true, "A small fluffy white bunny with big fangs and red angry eyes sitting proudly on top of a dented knight's helmet, a few tufts of grass and a nibbled carrot beside it."),
    // the website's boats page header
    ("boats-header-wide", false, "A wide view of a cozy fantasy harbour at golden hour, wooden docks with crates, barrels and ropes, a lighthouse on a rocky point, a few moored sailing ships of different sizes with cream sails, small cottages on the hill behind, calm water with reflections."),
    // the website's quest page header
    ("quests-header-wide", false, "A wide view of a cozy fantasy village on a cliff, cottages with red roofs, a stone bridge over a river, a castle tower, mountains and pine trees behind, a big tree framing the left side, bright daylight."),
};
if (!ImageGen.HasKey) return "no key: enter it in Ravenfall > Image Generator";
System.IO.Directory.CreateDirectory("Temp/ImageGen/questui");
var started = new System.Collections.Generic.List<string>();
foreach (var p in pictures)
{
    if (Only.Length > 0 && System.Array.IndexOf(Only, p.Name) < 0) continue;
    var path = "Temp/ImageGen/questui/" + p.Name + ".png";
    if (System.IO.File.Exists(path)) continue;
    var options = new ImageGen.Options { Transparent = p.Transparent, AutoCutout = p.Transparent, Quality = "high", Size = p.Name.EndsWith("-wide") ? "1792x672" : "1024x1024" };
    ImageGen.Generate(Style + (p.Transparent ? Cutout : Scene) + p.Prompt, path, options, null, "questui:" + p.Name);
    started.Add(p.Name);
}
return "started " + started.Count + ": " + string.Join(", ", started);
