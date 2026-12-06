# Photoshoot

Real in-game pictures for quest cards, What's New pages and the website, to replace the generated art. Item icons for items without a 3D model stay generated for now.

Open it with **Ravenfall > Photoshoot**. The code is in `Assets/Scripts/Editor/Photoshoot` (editor only, nothing ships in the game).

## Why it runs in play mode

The ocean, clouds, fog, ambient occlusion, bloom, weather and village life only exist while the game runs. A still scene opened in edit mode would look less like the game, which defeats the point. So the photoshoot runs on top of the running game. Everything it adds lives in a scene of its own ("Photoshoot", made at runtime and never saved), so the open scenes are never changed.

## Taking a picture

1. Enter play mode (muted), let the game load and sign in, and go to the place for the picture. For a gate, open one first so its portal stands on the island.
2. Click **Start photoshoot**. The HUD hides, the game camera is yours (the way cutscenes borrow it), and the game's own characters are hidden.
3. **Cast:** add players or enemies from the list, or pick one in the Hierarchy and click **Add selected**. A stand-in is a copy of the character as it looks right now: gear, the weapon in hand, its pet, auras. It is stripped of all game logic, so nothing moves it. It starts in the animation frame the character was in.
4. **Pose** each stand-in: animation, moment (0 to 1 through the clip), turn. Move them in the Scene view with the usual tools. **Ground** puts one back on the ground, **Face camera** turns it toward you. **Where they stand** copies a player at their own spot and facing (a fisher stays on the pier).
5. **Dress** each stand-in: **In hand** gives a player a pickaxe, rod, hammer, hatchet, rake or shovel (it copies them again), **Pet** and **Aura** show or hide their pet and milestone aura, **Level-up glow** puts the game's level-up effect around them, held on.
6. **Camera:** fly the Scene view to the shot, then **Camera from Scene view**. **Frame the cast** puts everyone in view at about eye level.
7. **Light and look:** time of day (held), weather, pause the world, regrow (used-up trees, rocks and plants by the cast stand again), depth of field (focus on one stand-in), vignette, exposure, contrast, saturation, bloom, tilt shift.
8. Pick the format (Quest card 512 x 512, What's New 1792 x 864, website 1600 x 900 or custom) and where to save, then **Take picture**. The game view shows the frame (dark outside). The picture is the real game view, captured bigger than the picture and scaled down.
9. **Save shot** keeps everything in `tools/photoshoot/shots/<name>.json`.

## Shots and retakes

**Set up** rebuilds a saved shot: look, camera, cast. **Retake** does that and takes the picture again, for when a model, the light or the gear changes. A shot needs the same characters in the game (players by name; enemies by name, the nearest to the saved spot). Things that come and go in the world have to be there too: an open gate's portal, a tree that can be chopped down. Tower floors need the same part loaded in the same slot.

What the quest cards need in the world before **Retake**:

- **quest-raid:** a break on Heim at the spot by the gate (`breaknow` until one lands there), with nobody fighting it, or spells and horde mobs fly through the shot.
- **quest-dungeon:** an A-rank gate to the Bone Chapel started, then **Pause the world** at once (it is saved in the shot), or the run ends and the floor unloads.
- **quest-hero:** Ravebridge open (its castle is switched off until the event starts). Cut the bot off first so the opening does not reach chat.
- **quest-fish:** the snow on the Heim pier is the winter festival's; out of season the pier is bare.

The local test crowd (scratchpad `gt.sh crowd`) gives about 35 characters with all kinds of gear and pets.

## Good to know

- Pictures go to `tools/photoshoot/out` (not in git) until one is liked; then save it over the game's picture (for example `Assets/World/Quests/Resources/QuestUI/quest-kill.png`).
- The stand-in's cape holds the pose it had when copied (the game merges its meshes).
- Pets copied with a player keep their own idle; they are not posed.
- Hiding the game's characters covers the ones there at that moment. Characters or enemies that turn up later (raid joiners, a break's horde) show until a look setting is touched again.
- Never render the camera into a texture by hand for these: it draws the water wrong. The tool always captures the game view.
