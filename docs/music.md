# Music

The background music is a playlist per situation (`MusicManager`, `MusicLibrary`). Tracks are shuffled without the
same song twice in a row, with a short pause between them; a change of situation crossfades.

## Adding tracks

Drop the files in `Assets/Sounds/Music`. Each track's situation comes from, in this order:

1. **A folder** named after the situation: `Assets/Sounds/Music/Night/Owls.mp3`.
2. **The prompt number** its name starts with: `3.Dreamy Lullaby.mp3`, `3.Dreamy Lullaby (1).mp3` (the table below).
3. **A situation name** the file is called or starts with: `War.wav`, `Night - Owls.mp3`.

Anything else plays by day. Both versions Suno makes of a song can go in: they are two tracks of the same song, and
the playlist avoids playing them back to back. The library rebuilds by itself when files change and before every
build (or Ravenfall > Rebuild Music Library); music is imported to stream from disk, so many tracks cost no memory.

| # | Situation | Plays |
|---|---|---|
| 1, 2 | Day | the general music, anywhere by day |
| 3 | Night | at night |
| 4 | Rain | in rain and storms |
| 5 | Sailing | on the ferry, or the camera over the sea |
| 6 | Kyo | on Kyojin |
| 7 | Heim | on Iceheim |
| 8 | Eldara | on Eldara |
| 9 | Atria | on Atria |
| 10 | Ironhill | on Ironhill |
| 11 | Village | in village build mode |
| 12 | Tavern | in the tavern |
| 13 | Onsen | when the watched player is in the onsen |
| 14 | Menu | on the login screen, before the session starts |
| 15 | Dungeon | with the camera down in a dungeon |
| 16 | DungeonBoss | in a dungeon's boss room |
| 17 | RaidBoss | during a raid |
| 18 | War | during a war or stream raid |
| 19 | Arena | during an arena fight the camera watches |

Folders can also be named Home and Away for those islands.

## How the playlist picks

From the most specific situation down, the first that has tracks: menu, war, raid boss, dungeon boss, dungeon,
arena, the tower (boss, place, town), tavern, village build mode, onsen, sailing, the world tower's islet, rain, night, the island, day. An island with its own tracks
mixes them with the day's (its own twice as often), so two island tracks do not repeat for hours.

Sudden changes (war, raid boss, dungeon, arena, the menu) switch within a second. Gentle ones (night falling, rain,
another island, off the ferry) once they have lasted 2.5 seconds, but at most once every 30 seconds: the camera moves
to another player every 10 seconds by itself, and the music should not change with every one.
With no library, the three clips on the MusicManager play as before (background, raid boss, war).

The tavern lute and Bewitched from the music packs are added to Tavern and Dungeon.

## Loudness

Every track plays at the same loudness: the library builder measures each file once with ffmpeg (EBU R128, cached
in `Library/RavenfallLoudness.txt`) and the playlist turns louder tracks down to -17 LUFS, the level of the quietest
Suno tracks (they measured -17 to -14.6; the old raid and war music -13.3). Only ever down, so nothing clips.
ffmpeg is looked for in `RAVENFALL_FFMPEG`, on the PATH and in `C:\Tools\ffmpeg\bin`; without it tracks play as
they are.

## Versioning

The music files are not in git (WAV is ignored, the Suno MP3s are not added), and neither is the library, which is
built from the files. Builds come from the machine that has them.

## Tower music (20 to 29)

Wired on 2026-11-30, when the owner added the songs. The tower plays by where the camera is: a boss fought on the part
the camera shows (a floor boss's own song, every other part's guardian song; both switch at once, like the dungeon's
boss), the part's place, or the town. The islet at the world tower's foot (island id "Tower") has its own. Each band's
parts share a song: the courtyard (and the great hall preview) 21, the marsh and the crypt 26, the glacier and the ice
vault 23, the sky docks and the spire's crown 25. A place with no tracks falls through to the usual night, rain and day.

Each tower place has one song of its own, so it mixes in songs from other places that fit (its own twice as often;
the playlist never plays one song twice in a row): Mossgate with the day's and the build mode's town songs, Rimeholt
with Iceheim's and the tavern's, Galewharf with the sea shanty and the town song, the courtyard with the day's and the
menu's call to adventure, the crypt and marsh with the dungeon's and Ironhill's, the ice with Iceheim's and the
dungeon's, the sky with the war's march and the arena's, a guardian with the dungeon boss's and the arena's, a floor
boss with the raid boss's, the islet with the menu's and the sea's (MusicManager.AlikeContexts).

The prompts, for new versions:

| # | Situation | Title | Style prompt |
|---|---|---|---|
| 20 | Mossgate, floor 1's town | Lanterns of Mossgate | Cozy fantasy village theme, warm acoustic guitar, recorder and soft fiddle, gentle hand percussion, mossy forest hamlet at the foot of a giant tower, friendly and calm, 90 bpm, loopable, instrumental |
| 21 | The Overgrown Halls, floor 1's parts | Roots in the Stone | Light adventurous orchestral, pizzicato strings, wooden flute, marimba and soft taiko, exploring vine-covered ancient halls, curious and brisk with a heroic lift, 110 bpm, loopable, instrumental |
| 22 | Rimeholt, floor 2's town | Hearth of Rimeholt | Nordic folk tavern warmth, nyckelharpa, frame drum, low male choir humming, crackling hearth mood in a snowy village, steady and homely, 85 bpm, loopable, instrumental |
| 23 | The Frozen Vault, floor 2's parts | The Frozen Vault | Cold mysterious fantasy, glass celesta, glockenspiel, airy strings and deep low brass, slow pulse of frame drum, icy caverns and glowing runes, tense but beautiful, 95 bpm, loopable, instrumental |
| 24 | Galewharf, floor 3's town | Harbor in the Clouds | Breezy sky harbor shanty, accordion, mandolin, whistles and light strings, wind chimes, cheerful sailors' town above the clouds, bright and bouncy, 105 bpm, loopable, instrumental |
| 25 | The Storm Spire, floor 3's parts | Climbing the Storm | Driving fantasy adventure, fast ostinato strings, rolling toms, soaring horns, distant thunder rumble in the mix, crackling electric synth texture, windy and urgent, 130 bpm, loopable, instrumental |
| 26 | Rooms of the crypt and the marsh | Lanterns in the Crypt | Dark whimsical fantasy, low cello, bass clarinet, music box, muted pizzicato, creaking ambience, sneaking through a spooky crypt, more playful than scary, 90 bpm, loopable, instrumental |
| 27 | A guardian (a part's mini boss) | The Guardian Stirs | Energetic fantasy battle, staccato brass, taiko and snare, fast strings, short heroic motifs, a tough but fun boss fight, punchy and rhythmic, 140 bpm, loopable, instrumental |
| 28 | A floor boss | Crown of the Floor | Epic fantasy boss battle, full orchestra and choir, pounding war drums, dramatic brass, rising tension and triumphant swells, big climactic fight at the top of a tower floor, 150 bpm, loopable, instrumental |
| 29 | The world tower's islet | At the Foot of the Tower | Majestic awe-filled fantasy, slow swelling strings, warm horns, harp arpeggios, soft choir, looking up at a colossal ancient tower over the sea, hopeful and grand, 75 bpm, loopable, instrumental |
