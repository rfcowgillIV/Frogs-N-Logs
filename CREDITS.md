# Credits

Everyone whose work is in Frogs-N-Logs. The same list is in the game: **Credits** on the
title screen, and it rolls when you beat the Great Owl at the end of the Winter Freeze. (Keep it in sync with
`Assets/Scripts/Credits.cs`.)

## Game

- **Game design and original game (2017):** Freddie Tindle-Cowgill
- **2026 remaster:** Freddie Tindle-Cowgill, with Claude (Anthropic)

## 3D models (all CC0 / public domain)

| What | Asset | Author | Source |
|---|---|---|---|
| Flowers, ferns, clover, pebbles | "Stylized Nature MegaKit" | Quaternius | quaternius.com |

Everything else in the Storybook look (Dec 2026) - the frog, eagle, owl, dog, cat, wolf, fox, snake,
flies, log, trees, rocks, bushes, mushrooms, reeds, lily pads, the wooden menus and the logo - was
sculpted and drawn in code for this game by Claude (Anthropic): see `tools/storybook/`. The logo's
lettering starts from the font Titan One by Rodrigo Fuenzalida (SIL Open Font License).

Used until version 1.6: "Frog low poly animated 3d model" by methodical pixel (OpenGameArt.org) and
"Animal Pack Vol. 2" by Quaternius (quaternius.com), both CC0.

## Textures (CC0)

| What | Asset | Source |
|---|---|---|
| Pond grass, Swamp moss, Lily Pad Lake grass, Autumn leaves, Winter snow, ice (4K) | Grass005, Moss002, Grass004, ScatteredLeaves008, Snow010A, Ice002 | ambientCG (ambientcg.com) |

CC0 doesn't require credit, but they deserve it.

## Music

An original soundtrack of 18 tunes, written for this game in code (`tools/storybook/music/songs.py`,
Dec 2026) by Claude (Anthropic): "Hop Along Home" (title), "Lily Pad Hop" (The Pond), "Mudpuddle Strut"
(The Swamp), "Firefly Lullaby" (Night), "Skipping Stones" (Lily Pad Lake), "Acorn Parade" (Autumn Woods),
"Snowflake Waltz" (Winter Freeze), "The Great Owl", "River Run", "Porch Light Swing" (The Backyard),
"Umbrella Cafe" (Rainy Street), "Melon Siesta" (Desert Oasis), "Leaf to Leaf" (Treetops), "Glowworm Music
Box" (Glowworm Cave), "Bubble Waltz" (Under the Pond), "Snap!" (the Snapping Turtle), "Carousel Day"
(County Fair) and "Home Again" (credits).

Played with these sound banks, both under the MIT License: **FluidR3 GM** by Frank Wen, and **MuseScore
General** by S. Christian Collins (built on FluidR3, mono version by Michael Cowgill). The ukulele, the
whistling, the drips and the singing frog are made from scratch (`band.py`).

(The music before Dec 2026, by Kevin MacLeod under CC BY 4.0, is on the `classic-look` branch.)

## Sound effects

Made for this game in code (`tools/storybook/music/sfx.py` and `tools/storybook/sounds.py`, Dec 2026):
hops, landings, the gulp and the notes a run of flies plays, the tongue, dodge, glide, Biscuit's bark,
Marmalade's meow, Shadow's howl, the owl's hoot, the turtle's snore and growl, the wooden menu clicks, every
jingle, and the sounds all round you (rain, stream, drips, underwater, birds, crickets, breeze, the fair);
page turn, lawnmower, bicycle bell, wind, snapping jaws, bat, bubbles, crunching log and fireworks.

From OpenGameArt.org (all CC0):

| Sound | Asset | Author |
|---|---|---|
| Ribbits, croak | "Ribbit Frog Sounds", "Frog Croaks" | EZduzziteh |
| Laser zap, shield pop, splash, ice crack, strike, leaf rustle | "100 CC0 SFX" | rubberduck |

The bird calls, footsteps, swamp ambience and fly buzz are from the original 2017 project.

## Font

Varela Round by Joe Prince — SIL Open Font License.

## Tools

Unity 6 with the Universal Render Pipeline, Blender (model conversion), GitHub Actions.
