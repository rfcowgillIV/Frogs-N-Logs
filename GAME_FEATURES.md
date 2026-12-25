# Frogs-N-Logs — November 2026 game update

Everything from the to-do list, in three rounds. Each round was checked by the automated
play tests on GitHub before going live at **https://rfcowgilliv.github.io/Frogs-N-Logs/**.

## Round 1: feel, speed and menus
| What | How it works | Code |
|---|---|---|
| **Lag fix** | The frog moves at a steady speed the moment you press a key and stops when you let go. (In 2017 it only moved when its hop animation pushed it, and finished each hop before stopping.) | `PlayerMovement.cs`, `Animators/PlayerController.controller` |
| **Graphics quality** | Auto / Low / Medium / High. Auto watches the frame rate for ~5 s of play and picks for your device. Low = simple water, no shadows or post effects; Medium = small reflection, short shadows; High = the full 2017 look. | `GraphicsManager.cs` |
| **Sharper-but-lighter on Retina** | iPads/Macs were drawing 4x the pixels. The page caps the pixel ratio at 1.25x when it loads. | `.github/scripts/web-fullscreen.py` |
| **Smaller download** | Web textures capped at 1024 px (masks 512), mono sound effects, code stripping, unused packages removed (in-app purchases, analytics, collab, timeline). Scenery is batched. | `Editor/BuildOptimizations.cs` |
| **Flies are reused** | Eaten flies hide and pop up elsewhere instead of being destroyed and re-created (no mid-game hitches). | `FlySpawner.cs`, `FlyPickUp.cs` |
| **Title screen** | How to play with keyboard **and** touch/mouse, difficulty, best score, Play. | `FrogsUI.cs` |
| **Difficulty** | Easy (slower bird, more flies, lower goals) / Medium (classic) / Hard (faster bird, fewer flies, higher goals). Separate best score for each. | `GameSettings.cs` (`DifficultyRules`) |
| **Pause menu** | Esc, P, gamepad Start or the II button. Tabs: Shop, Sound, Graphics, Controls, Game. Auto-pauses if the browser tab loses focus. | `FrogsUI.cs` |
| **Sound** | Master, Music & swamp sounds, Sound effects: sliders plus on/off. | `AudioManager.cs` |
| **Filters** | Retro, B&W, Night, Cartoon, Colour-blind friendly, Vintage. | `ScreenFilter.cs`, `Resources/FrogsFilters.shader` |
| **Key remapping** | Change up/down/left/right/pause/laser keys. Arrow keys always work too. | `KeyBindings.cs` |
| **FPS counter** | Graphics tab > Show frame rate. | `GraphicsManager.cs` |
| **Loading screen** | Frogs-N-Logs branded, with a green progress bar. | `web-fullscreen.py` |

## Round 2: levels, hazards, power-ups
| What | How it works | Code |
|---|---|---|
| **Levels** | The Pond → The Swamp → Night, changing in place (no loading). Fly goals: Easy 8/18, Medium 10/24, Hard 12/28. | `LevelManager.cs` |
| **Snake** | Wakes up in the Swamp, chases when you're within ~11 m, slower than the bird. | `SnakeHazard.cs` |
| **Drifting logs** | Roll across the Swamp and Night. They shove the frog, and the bird must go around them. | `DriftingLog.cs`, `HazardSpawner.cs` |
| **Faster bird** | 15% faster at Night, +8% every 10 flies after that (up to 1.5x). | `LevelManager.cs` |
| **Golden fly** | Rare, +5 (10 with Double flies), gone in 8 s. | `PowerUpSpawner.cs` |
| **Speed boost** | Blue orb: 60% faster for 6 s. | `PowerUps.cs` |
| **Lily-pad shield** | Blocks one catch, knocks the attacker dizzy, 1.5 s safe time. | `PowerUps.cs`, `PlayerHealth.cs` |

## Round 3: shop and extras
| What | How it works | Code |
|---|---|---|
| **Fly wallet** | Every fly eaten is also shop money. Scores are never spent. | `Shop.cs` |
| **Shop** (Pause > Shop) | Strong legs ×3 (+8% each), Fly magnet ×3 (3.5/5.5/8 m), Double flies, Laser eyes, 4 skins, top hat, crown. | `Shop.cs`, `GameDirector.cs` |
| **Laser eyes** | L / gamepad X / ZAP button: stuns the bird (or snake) within 18 m for 4 s, recharges in 20 s. | `GameDirector.cs` |
| **Achievements** | 8 goals, listed in Pause > Game, with pop-ups. | `Shop.cs` (`Achievements`) |
| **Tutorial** | Tips on your first round. | `GameDirector.cs` |
| **Effects** | Screen shake when caught, a home-made "ribbit" (generated in code). | `GameDirector.cs` |
| **Gamepad** | Left stick moves, A starts, Start pauses, X fires the laser. | `KeyBindings.cs`, `ProjectSettings/InputManager.asset` |

## Saved between visits
Difficulty, volumes, graphics, filter, key bindings, best scores, fly wallet, upgrades, skin,
hat, achievements, and whether you've seen the tutorial (`PlayerPrefs`, stored in the browser).

## Play tests
`Assets/Tests/PlayMode/FrogsPlayTests.cs` now covers the title screen, responsiveness, pause,
difficulty, saved settings, levels/hazards, every power-up, the shop, magnet, laser and hats,
on top of the original level/start/fly/Game Over checks.

## Round 4 (Nov 2026): bigger pond, mini map, helper buddies, cheats

- **The pond grows.** The Pond is the original 60 × 60 m. Reaching the Swamp opens it to
  78 × 78 m (twisted trees and tall reeds), and Night opens it to 94 × 94 m (bare trees, ferns
  and big mushrooms). The walls slide outward, and flies, power-ups, snakes and logs spread out
  with them (a bigger pond also gets a few more flies). `PlayArea.cs`
- **Mini map** (top right). It's a real top-down snapshot of the pond, retaken whenever the
  pond grows or the level changes. Dots show you (an arrow), your helper, the bird, snakes,
  logs, flies and power-ups. Tap it to make it bigger. Pause → Extras turns the map and each
  kind of dot on or off. `MiniMap.cs`
- **Helper buddy.** Biscuit the dog trots beside you and dashes at the bird or a snake when it
  gets close, knocking it back and leaving it dizzy, then needs a few seconds to recover. You
  can buy Marmalade the cat (fastest) and Shadow the wolf (longest scare), plus Buddy training
  (recovers faster) and Guard zone (guards a bigger area). Turn it off in Pause → Extras.
  `HelperBuddy.cs`
- **Cheats** (Pause → Cheats, off by default): Unlock everything, +1000 flies, All
  achievements, Skip to the next level, Super frog (faster, can't be caught, giant magnet,
  quick laser), Slow bird and Fly frenzy. Best scores aren't saved while Super frog, Slow bird
  or Fly frenzy is on. `Cheats.cs`
- **Fly combos.** Eat flies within 2.5 s of each other: x3 = +1 bonus fly, x5 = +2, x8 (and
  every 4 after) = +3.
- **Daily challenge** on the title screen (a new goal every day, +40 flies).
- New achievements: Combo king, Best buddy, Daily hopper.
- Every menu tab now scrolls, so the bigger Shop fits on small screens.

## Round 5 (Nov 2026): six levels, the Great Owl, tongue, dodge, stars

**Three new levels** after Night (each with its own music, lighting, ground and hazards):
- **Lily Pad Lake** (dawn): the lake floods its banks. Wading slows you down; lily pads are dry
  ground. A pike lunges out of the water (a blue ring warns you). Dragonflies are worth 3.
- **Autumn Woods** (golden afternoon): orange and red trees, leaf piles to hop through (most hide
  a bonus fly, +2), giant mushrooms that bounce you forward, and a **fox** hunting on the ground
  while the bird hunts from above. Watch out for **bees** (a sting costs 2 flies).
- **Winter Freeze** (snowy evening): snow, frozen ponds (slippery!), thin ice that cracks if you
  stand still on it, fireflies, and the bird becomes a snowy owl. Reach the goal and **the Great
  Owl** arrives: survive its dives for 30 seconds (hop out of the red rings) and the credits roll.

Ground textures are 2048 px CC0 scans from ambientCG (1024 px on the web and phones).

**New moves:** tongue flick (E / gamepad B / TONGUE button) grabs the nearest fly up to 5 m away;
dodge hop (Shift / gamepad A / DODGE button) leaps 4 m and you can't be caught mid-leap.

**More to play for:** level select on the title screen (start at any level you've reached) with
up to 3 stars per level (finish, beat the par time, get an x5 combo); fireflies, dragonflies and
bees; clumps of reeds to hide in (keep still and the bird and fox lose you for up to 6 s); and
the odd rainstorm (more flies, but a restless bird). Helpers are bigger, and on phones held
upright the title screen stacks its boxes so everything is larger. New achievements: Lily
hopper, Snow frog, Star frog, Long tongue; "Owl dodger" replaces Night survivor.

## Round 6 (Nov 2026): clock mode and a clearer lake

**Clock mode** (Clock button on the title screen) turns the game into a living clock for a spare screen:

- The frog plays by itself: it hops after the nearest fly (and flicks its tongue at it), keeps away from the bird and other hunters, dodge-hops when something gets close, and wanders when there's nothing to chase. It can't lose; the bird just bounces off, dizzy.
- The current time and date float over the pond in big text and update live. They drift very slowly around the screen so nothing burns into an OLED screen or TV.
- The world follows the real time: Night after dark (9 pm–6 am), the Swamp at dusk (6–9 pm), and by day the season's level: Winter Freeze (Dec–Feb), Lily Pad Lake (Mar–May), the Pond (Jun–Aug), Autumn Woods (Sep–Nov). It checks every 30 seconds.
- Tap or click for options: 12 or 24 hour, seconds, date, size (small, medium, large), sound (off by default), dim at night (11 pm–6 am), and "Open as clock" so the game starts straight into clock mode.
- Any key or gamepad button (or Exit clock) goes back to the title screen.
- Keeps the screen awake while showing, and goes full screen on the web.
- Nothing counts: no flies for the wallet, no achievements, no levels unlocked, no best scores.

**Lily Pad Lake** is now bright and clear: bluer, less see-through water, clear morning air instead of the pink mist, and a warmer sun.

New play tests: T31 (clock mode end to end) and T32 (time of day and season).

## Round 7 (Nov 2026): Apple TV

Frogs-N-Logs now builds for **Apple TV** (an Xcode project for a real Apple TV, plus a version
for the Apple TV simulator on a Mac), alongside the other apps.

- **Siri Remote:** swipe and hold on the touch surface to hop, click to flick your tongue,
  Play/Pause to dodge-hop, Menu (Back) to pause. The remote has no spare button for laser eyes,
  so with the remote they zap the bird by themselves when it swoops close.
- **Game controllers** (Xbox, PlayStation, MFi): left stick hops, A tongue, B or X dodge-hop,
  Y or a shoulder button fires the laser, Menu pauses. iPhone and iPad controllers use the same
  Apple button layout now (before, A was read as the Menu button).
- **Every menu works with the remote:** a gold frame shows the highlighted button; swipe to move
  it, click to press, Menu to go back. Sliders move with left and right, and lists scroll to
  follow. On the title screen, Menu goes back to the Apple TV home screen, as Apple asks.
  Controllers get the same highlight on computers, phones and tablets too, as soon as you
  push the stick in a menu (the mouse or a tap hides it again).
- **Made for the TV:** the title screen explains the remote, there are no touch buttons, the
  keyboard Controls tab is hidden, and menus stay inside the TV-safe area (some TVs crop the
  edges). Clock mode is a natural fit: click for options, Menu to leave.
- **Home screen art:** a layered icon (the frog floats over the pond as you hover) and Top Shelf
  banners, drawn from the app icon by `tools/make_tv_art.py`.
- The ground is full 4K on Apple TV.

New play tests: T34 (the remote drives every menu) and T35 (laser eyes zap by themselves with
the remote; Menu pauses, Back resumes). The app tests also run the game on Apple's Apple TV
simulator.

## Round 8 (Nov 2026): game controllers everywhere

Bluetooth and USB game controllers now work the same in every version: web, Mac, Windows,
iPhone and iPad, Android and Apple TV. Pair the controller in the device's own Bluetooth
settings (games can't pair controllers themselves); the game picks it up straight away.

- **One layout for every controller:** left stick or D-pad hops, the bottom button (A / Cross)
  flicks the tongue, the right or left button dodge-hops, the top button or a shoulder fires
  the laser, Start / Menu / Options pauses. In menus the bottom button presses, the right one
  goes back. Controllers are read through Unity's Input System, which knows each brand's
  layout on each platform (before, buttons could land in the wrong place on Mac and Android,
  and the web layout differed from Apple's).
- **The game knows your controller:** Settings > Controls shows a picture of a controller with
  the buttons of the one that's connected (Xbox letters and colours, the PlayStation shapes,
  Switch letters with A and B swapped round, or plain letters for any other), and what each
  does in that controller's own names. The title screen's "how to play" box follows along.
  The controller picture is the game's own design, drawn by `tools/make_controller_art.py`.
- **Plugging in and out:** a toast says which controller connected; if it switches off or the
  battery runs out mid-round, the game pauses.
- Apple TV's Siri Remote works as before. The Controls tab now shows on Apple TV too (just the
  controller picture; keyboard keys stay off the TV).

New play tests: T36 (a pretend Xbox controller starts, steers, pauses and resumes a round; unplugging
it pauses), T37 (the Controls page and its picture for Xbox, PlayStation, Switch and other
controllers) and T38 (a pretend PlayStation controller drives the menus).

## Round 9 (Nov 2026): rumble, button changes, accessibility, save codes

- **Rumble:** controllers that can buzz give a tiny tick for each fly, a low rumble when the
  bird swoops close, a thump when a pike leaps or the owl dives, and a big buzz when the frog
  is caught. Switch it off in Settings > Controls.
- **Change controller buttons:** Settings > Controls lists Tongue, Dodge hop, Laser and Pause
  with their buttons; press one, then the controller button you want. A button can only do
  one job, so taking it from another action swaps them round. "Reset buttons" puts them back.
  Moving and menu buttons stay fixed so nobody can lock themselves out.
- **Accessibility** (Settings > Graphics): text size Normal / Large / Largest for the menus,
  score and messages; high contrast (solid menus, brighter text, gold rings around flies and
  red rings under the bird and other dangers); and a calmer screen (no shaking, no lightning
  flashes). The colour-blind friendly filter is still under Filter.
- **Controller colours** (Settings > Controls): colour the controller picture to match your
  own (pond green, white and black, black, red, blue, purple, pink, grey, gold, blue and red),
  or make a custom one with its own colour for the left side, middle and right side. Each
  kind of controller remembers its own colours. (Automatically matching the colour that
  PlayStation and Switch controllers report is planned for the computer apps.)
- **Save codes** (Settings > Game): "Copy save code" turns your progress into a code like
  `FROG-1A2B3-...`; "Load code" on any other version of the game brings it over. It carries
  the fly wallet, best scores, levels and stars on every difficulty, shop items and what's
  worn, achievements and the tutorial. Loading keeps the best of both devices, so it can't
  lose progress, and typos are caught. Device settings (volume, graphics, keys) stay put.
  The code format is versioned so the planned automatic cloud save can read it too.

New play tests: T39 (changing a button with a pretend controller; rumble on and off), T40
(text sizes, high-contrast rings, no shake) and T41 (a save code moves progress, keeps the
best of both and catches typos) and T42 (controller colours, custom sides, remembered per
controller).

## Round 10 (Nov 2026): jump, controller names, rumble everywhere

- **Jump** (Space or J, controller left button X / Square / Switch Y, JUMP button on touch
  screens): straight up and down with no recharge: jump again the moment you land (a press
  just before landing is remembered). The frog sails over snakes, foxes and thin ice, but
  landing on one still gets you caught, and the bird can grab a frog in mid-air. Dodge hop
  moves to the right button only (B / Circle / Switch A). Changeable like the other buttons.
- **Controller names:** the Controls page and the "connected" message show the controller's
  own name, e.g. "DualSense Wireless Controller" instead of "PlayStation controller". On
  Apple devices this can be the name you gave it in Bluetooth settings.
- **Graphics resolution:** Settings > Graphics says what the game is drawing, e.g. "Now
  drawing 2732 x 2048" (only "4K" on a 4K screen), and whether the ground is 4K (computer
  and Apple TV apps) or 2K (web, phones, tablets).
- **Rumble everywhere:** Unity's Input System can't rumble in web browsers or on iPhone, iPad
  and Apple TV, so the web version now uses the browser's own gamepad rumble and the Apple
  apps use Apple's Game Controller haptics. The Controls page says whether the connected
  controller can rumble; with detailed haptics (DualSense and others on Apple devices) it
  offers Rumble style: Classic (a plain buzz) or Detailed (crisp taps that fade).
  DualSense trigger effects and Switch HD Rumble need Sony's and Nintendo's own tools.

New play tests: T43 (jump: no cooldown, clears ground hunters, not the bird, X jumps) and T44
(controller name clean-up, resolution names, rumble support note and style choice).
- **Phone vibration:** with no controller connected, the phone itself buzzes at the same
  moments (light and short for a fly). Android app (with strength on Android 8+), iPhone app
  (Taptic Engine), and the web version on Android phones. iPads have no vibration motor and
  Safari on iPhone doesn't let web pages vibrate, so the switch (Settings > Controls) only
  appears where it works. New play test T45.

## Round 11 (Dec 2026): play-test fixes

- **Rumble, findable and working on Mac:** the Rumble switch (and rumble style / phone
  vibration) now sits right under the controller picture in Settings > Controls instead of
  below all the colours. The Mac app uses Apple's controller haptics (FrogsHaptics.bundle,
  built by .github/workflows/native-plugins.yml), because Unity's Input System can't rumble
  PlayStation controllers over Bluetooth. Safari on iPad / iPhone doesn't let web pages rumble
  controllers at all (WebKit bug 263022), so there the game says so (on the Controls page and
  once when a controller connects) and points to the apps.
- **Controller colour by name:** a controller with its own name (renamed in Bluetooth
  settings) keeps its own colour, and the first time it connects the colour is guessed from
  the name ("Cosmic Red DualSense" starts red). Maker's names share one colour per kind.
- **Menu tabs on the shoulders:** LB / RB and LT / RT (L1 / R1, L2 / R2) step through the
  pause and settings tabs.
- **Jump over logs:** a jumping frog passes over rolling logs; land on one and it shoves you off.

New play tests: T46 (tabs by shoulder / trigger), T47 (jumping over logs), T48 (colour by
name, rumble placement).
- **Camera views:** Classic (high above, the original), Third person (behind the frog) and
  First person (through the frog's eyes; the frog is hidden, its shadow stays). Settings >
  Game > Camera, or press the right stick in / V during a round. The right stick (or the right
  mouse button) turns the camera. "Camera follows the frog": in third person the camera swings
  behind the frog; in first person left / right turns your head. Off = free look. Hops go the
  way the camera faces. Clock mode always uses Classic. New play test T49.

## Round 12 (Dec 2026): trophy rewards

Every achievement now unlocks a reward, so there's always something to play for. Rewards are
free once earned and live in **Pause > Shop > Rewards**; locked ones say which achievement
opens them, and the achievements list (Pause > Game) shows each one's reward.

| Achievement | Reward |
|---|---|
| First bite | Lime frog (skin) |
| Swamp thing | Swamp frog (skin) |
| Night owl | Glow frog (skin) |
| Daily hopper | Sunset frog (skin) |
| Lily hopper | Lily frog (skin) |
| Snow frog | Ice frog (skin) |
| Dizzy bird | Beanie (hat) |
| Shopper | Flower crown (hat) |
| Golden touch | Halo (hat) |
| Owl dodger | Star crown (hat) |
| Fly fiend | Lucky flies: golden flies turn up more often |
| Survivor | Quick dodge: dodge hop recharges in 1.6 s instead of 2.5 |
| Combo king | Combo keeper: 4 s to keep a combo going instead of 2.5 |
| Star frog | Super jump: jump higher and stay up longer |
| Long tongue | Long tongue: the tongue reaches 7.5 m instead of 5 |
| Best buddy | Sticky tongue: one flick can catch two flies |

- Each ability has its own On / Off switch, for playing the classic way.
- Anyone who already has an achievement gets its reward straight away, and rewards travel
  with save codes.
- Clock mode always plays the classic game (no abilities).
- **Platform trophies:** every achievement has a Game Center id
  (`com.rfcowgilliv.frogsnlogs.<id>`) and a Steam id (`ACH_<ID>`), with room for Google Play
  Games ids. Nothing is sent until each platform's account is set up; then all achievements
  already earned are sent at sign-in (`PlatformAchievements.cs`). PlayStation and Xbox
  trophies need console versions of the game.

## Round 13 (Dec 2026): tutorial, tips and Help

- **First-time tutorial:** the first round teaches one move at a time in a banner at the top
  (hop → tongue → jump → dodge-hop → "You're ready!"). Each step waits until it's done. The
  words match what's in your hands: keyboard keys (including changed ones), your controller's
  button names, the touch buttons (which pulse), or the Siri Remote. Skip button; shown once;
  carries on next round if the bird wins mid-tutorial.
- **One-time tips** after the tutorial: jump over rolling logs (the first time they appear),
  an affordable shop item, camera views, clock mode. Help > "Show tips" turns them off.
- **Help tab** in the menu: how to play, controls for your device, hazards, power-ups,
  "Play the tutorial again" and "Skip the tutorial".

## Round 14 (Dec 2026): web fixes before itch.io

- **The Pond's grass on the web:** the first level's ground showed as flat grey in browsers
  (later levels were fine). Applying the graphics settings switched the ground to Unity's
  instanced terrain drawing, which the cartoon ground shader can't do. Instancing now stays off
  whenever the ground uses the cartoon shader (`GraphicsManager.UsesTerrainShader`).
- **Tutorial words on computers:** Unity says "touch supported" in every browser, so the web
  tutorial told iMac players to "hold your finger". The web version now asks the browser
  whether there's really a touch screen (`TouchScreen.cs`, `FrogsHasTouchScreen` in the web
  plugin); a real tap still switches to the touch words.
- Test T52.

## Round 15 (Dec 2026): the Storybook look

- **Every character made for this game:** the frog (hops with squash and stretch, blinks,
  breathes, starts with a free acorn cap), Biscuit, Marmalade the cat, Shadow the wolf, the fox,
  the eagle, the Great Owl (in Winter the eagle becomes a snowy owl too), the snake, the flies
  and the mossy log. The birds flap, glide, lean into turns and sweep their wings back to dive.
  Everything is sculpted and painted in code (`tools/storybook/`), so no outside credits.
- **A real meadow:** swaying grass that bends around the frog and flattens under logs
  (`StoryGrass.cs`), proper ponds with sandy banks (`Storybook.ShapePonds`), clearer water with
  foam and ripples, sun dapples, sunbeams, drifting motes (fireflies at Night) and soft focus on
  powerful computers.
- **Trees, pines, willows, sleepy-faced night trees, mossy rocks, bushes, toadstools, cattails,
  lily pads with pink lilies and leaf piles** (`tools/storybook/scenery.py`). Leaves turn orange in
  Autumn; Winter puts snow on the rocks. On High they get an ink outline like the characters.
- **Start screen:** a logo, and the frog and his buddy looking at you from the grass (he waves).
  The camera sweeps up to the usual view when you press Play (`TitleScene.cs`).
- **Painted sky** for the third and first person cameras: clouds by day, stars and a moon at Night
  (`FrogsSky.shader`).
- **The eagle glides high and swoops;** its painted shadow shows where it can catch you on
  every graphics setting. The Great Owl has one too.
- **Splashes, bits of grass, dust and snow** where the frog lands and logs roll (`StoryPuffs.cs`).
- **Carved-wood menus,** a hanging fly sign, a vine-framed mini map and a wooden Game Over board.
- Every level has its own grass and light. The Great Owl now fits on the screen, firefly
  glows are round, and frozen ponds look like ice.
- **Water in browsers:** the 2017 `GameQuality.cs` switched the water off at the lowest quality
  level, which the web version uses, so its ponds were dry. It stays on now.
- **Phones held upright:** the level text has its own two lines between the pause button and the
  fly sign, and the tutorial board sits under the mini map (they used to overlap).
- **Smaller:** the old character, tree and rock models (about 20 MB of source files) are gone.
- **The look before this one** is kept on the branch `classic-look` (its test pictures are on
  `classic-look-screenshots`), to go back to or to bring back as a skin. Keep both branches.
- **Trying changes first:** pushing to the `storybook` branch publishes a preview in its own
  `storybook/` folder and leaves the live game alone. Put `[look]` in the commit message for
  pictures only, no web build. The next live update removes the preview folder.
- Test T53.

## Round 16 (Dec 2026): Chapter 2, "The Long Way Home" (test version, `storybook` branch)

After the Great Owl is beaten, the spring flood carries the frog a long way downstream, and he has to
find his way back. Eight new levels (7 to 14) and a second boss. Each one opens with a turning
storybook page (`FrogsUIChapters.cs`) while the whole pond behind it is swapped for somewhere new:
ground, water, grass, scenery, light, music and rules (`World.cs`, `WorldStyles.cs`).

| Level | Place | What's different there |
|---|---|---|
| 7 | River Run | Hop between drifting logs and melting ice. Logs roll if you sit too long; the waterfall washes you back to the start (`WorldRiver.cs`) |
| 8 | The Backyard | Hide in tall grass before the lawnmower cuts it; sprinklers push you about; flies gather when the porch light comes on (`WorldBackyard.cs`) |
| 9 | Rainy Street | Umbrellas hide you, puddles make you quick, storm drains pop you out somewhere else, bicycles ring before they rush by (`WorldStreet.cs`) |
| 10 | Desert Oasis | You dry out in the sun: watch the water meter and dash from pool to pool. Melons, tumbleweeds, sandstorms and a scorpion (`WorldDesert.cs`) |
| 11 | Treetops | Leaf to leaf, a long way up. Press jump again in the air to glide. Yellow leaves tip; flytraps snap (`WorldTreetops.cs`) |
| 12 | Glowworm Cave | Dark: every fly you eat makes you glow brighter. Bats hunt by sound, so jump and move (`WorldCave.cs`) |
| 13 | Under the Pond | Swim: jump to kick upwards, catch bubbles for air, and mind the pike (`WorldUnderPond.cs`) |
| boss | The Snapping Turtle | That island is not an island. Get it to bite three floating logs instead of you (`BossTurtle.cs`) |
| 14 | County Fair | The victory party: 60 seconds, flies everywhere, teacups, popcorn and fireworks, then the credits (`WorldFair.cs`) |

- **Getting there:** beat the Great Owl, then "On to Chapter 2" on the credits (or the Chapter 2 tab
  on the start screen afterwards). Settings > Cheats > On opens every level for testing.
- **It keeps your page:** caught in Chapter 2? The next round starts at the place you'd reached.
- **New rewards:** three achievements (Log rider, Night light, Turtle tamer) that unlock a river
  skin, a glowworm lamp hat and a turtle-shell hat.
- **All of it made for this game:** about 55 new models (`tools/storybook/yard.py`, `town.py`,
  `wild.py`, `fair.py`, `river.py`), painted grounds (`grounds.py`) and nine new sounds (`sounds.py`).
- **Platforms** (`Platform.cs`): the frog's body stays on the ground as it always has; his picture is
  lifted on to the log, leaf or teacup and he is carried along with it.
- **Known limit:** save codes (moving progress to another device) carry Chapter 1 stars only.
- **Quick test runs:** `[chapter]` in the commit message runs only the Chapter 2 tour and robot.
- Tests T54 (a tour of every place, with pictures) and T55 (a robot plays each level for 40 seconds).

## Round 17 (Dec 2026): an original soundtrack and new sounds

- **18 tunes written for this game** (`tools/storybook/music/songs.py`): one for the title, every level,
  both bosses, the fair and the credits. A five-note hop from the main theme turns up in many of them; the fair
  plays the whole theme as a carousel waltz, and the credits play it slowly, by the fire.
- **The band** (`band.py`): sampled instruments (MIT-licensed sound banks) plus a ukulele, a whistler and a
  ribbiting frog made from scratch. Each file is one loop plus its last notes ringing out; the game starts
  the next time round underneath them, so there's no gap (`AudioDirector.LoopAt`).
- **Flies play a tune:** every fly in a quick run plays the next note up, in the key of the music.
- **About 40 new sounds** (`sfx.py`): a soft hop and plop, a gulp, Biscuit's bark (Marmalade meows, Shadow
  howls), wooden menu clicks, new jingles, a hooting owl, a snoring "island", slurped melons, pearls, popcorn...
- **Every place has its own background:** birds, crickets, a stream, rain on the street, drips in the cave,
  the hush under water, a murmur at the fair.
- To change a tune: edit `songs.py`, run `python3 songs.py Name` (needs FluidSynth, lame and the sound
  banks), copy `out/Name.mp3` to `StreamingAssets/Music` and its length to `LoopAt`.
- Test T16.

## Party update (Dec 2026, branch `party`)

Five new things to do, all from the title screen.

### Play together (`Party.cs`, `PartyInput.cs`, `FrogsUIParty.cs`, `FrogState.cs`)
- **2 to 4 frogs on one screen.** Join with a controller each (bottom button), W A S D + E / Space /
  left Shift, the arrow keys + / Enter / right Shift, or one player by touch or mouse. Add robot
  frogs to fill the empty places. Everyone picks a colour or a character, and a hat.
- **Team up:** one shared fly jar, through all 13 places. If you're caught you float in a bubble until a friend
  hops into it or licks it. The round ends when everyone's in a bubble. More frogs, bigger jar.
- **Versus:** two minutes, most flies wins. Lick a rival to yoink a fly. Getting caught costs three.
  Flies count double in the last 15 seconds.
- The camera moves back to fit everybody in. Hop off the edge and a bubble brings you back.
- How it's built: everything one frog knows about himself is in a `FrogState`. The old names
  (`PlayerMovement.Airborne`, `FrogEffects.ShieldActive`, `World.Perch`...) still work, and mean "the
  frog whose turn it is" (`Frogs.Now`). On your own that's always the same frog.

### Fair games (`FairGames.cs`)
Tongue Targets, Roll With It and Moon Bounce. On your own for medals (they pay flies: 10 / 20 / 40), or
with friends and robots. Silver or better wins a hat: Ringmaster's hat, Captain's cap, Propeller cap.

### Critter scrapbook (`Scrapbook.cs`, `FrogsUIScrapbook.cs`, `tools/storybook/critters.py`)
Two little creatures and a treasure hide in every place: 42 to find. They twinkle now and then, and
never hide in the same spot twice. Hop up to one and its sticker goes in the book. Fourteen wins the
Explorer's helmet; all of them, the Rainbow frog.

### Play as the buddies (`Heroes.cs`)
Settings > Extras > Play as. Biscuit's dodge is a bark that makes hunters dizzy, Marmalade's is a long pounce
that eats flies on the way, Shadow's hides him for two seconds. Marmalade and Shadow need to be your
buddies first (the shop). The 2017 frog is there too.

### Endless Hop (`Endless.cs`)
Every place in a different order each time, with a bigger jar and a quicker eagle on each page. The best run on each
difficulty is kept. Eight pages in one run wins the Comet frog.

Save codes carry all of it (`SaveTransfer.cs`, version 2; older codes still load).
Play tests: `Assets/Tests/PlayMode/FrogsPartyTests.cs` (T56 to T64). `[party]` in a commit message runs only those.

Two old bugs found and fixed on the way (they're in the live game too, until this goes live):
- **Flies out of reach.** From level 2 on, new flies could land behind the rocks round the edge, where nobody can go.
  Those never got eaten, so over a round nearly all the flies ended up there (level 6: 32 of 34). Flies and
  power-ups now only land where a frog can get to them (`PlayArea.CanReach`).
- **The arrow on the mini map** was always black. It's the frog's own colour now.

## Round 19 (Dec 24, 2026): cloud save, new icon, and playing online

### Cloud save (`CloudSave.cs`, `CloudShelf.cs`, `FrogsUICloud.cs`)
- Settings > Game > Cloud save. Off until you turn it on; until then nothing leaves the device.
- No name, email or password. A new device shows a short code; type it in on a device that's already on.
- The page kept in the cloud is a save code (now version 3: Chapter 2's stars too) plus a tally for each device of flies earned and spent, so nothing you buy is ever refunded and flies eaten offline on two devices add up.
- Unity Authentication + Cloud Save. Needs the project ID in Project Settings > Services; without one the section doesn't show.
- Test T67 (one game pretending to be two devices, `CloudPretend.cs`). `[cloud]` in a commit message runs just T41, T67 and T68.

### New icon
- The storybook frog on every app, Apple TV (layered icon and Top Shelf), the browser tab and iPad / iPhone home screens. `tools/make_tv_art.py` makes them all from `tools/icon/`.

### Playing online
- "Play together" asks where your friends are: right here, or far away. Inviting gives you a six-letter code; joining asks for one. (Both only show once the project ID is in: see Cloud save.)
- Up to four frogs, however they're spread about: a couch of two and two friends far away is fine, and robots can fill in. Everything the couch party has works: team up, versus, the fair games, the whole adventure.
- The host's device runs the game (`Online.cs`). Friends send their stick and buttons, and get back where everything is, 15 to 20 times a second. Their own devices build the same place from the same dice (`World.Begin`, `Biome.Apply`), so only what moves has to be sent (`OnlineMirror.cs`), and draw it a tenth of a second behind so that it glides.
- Friends pick their own frog and hat, keep the flies they catch, get their own fair medals, and the critters you meet go in everybody's scrapbook.
- If somebody has to go, a robot takes over their frog. If the host goes, everyone's told, and is back at their own title screen. Somebody who joins in the middle watches until the next game.
- No chat, no names, no list of games. Unity's relay over a secure web socket (`OnlineLine.cs`), so web and app players can mix.
- `Online.Version` has to match on both sides. Raise it whenever the messages or the places change.
- When adding something new to the game: if it moves by itself, it has to be built in `World.Build` (then it's copied), or announced with `Online.Enter` (if it turns up during play); if it decides anything, it needs `if (Online.Guest) return;`; sounds and puffs are passed on by themselves.
- Tests: T68 (the line), T69 (menus, a friend's controls, somebody leaving), T70 and T71 (host a place, tape it, then watch the tape as the friend and compare, with some messages late or lost: `OnlinePretend.cs`), T72 (being the friend). `[online]` in a commit message runs T69 to T72 in every place.
- The rehearsal (`OnlineRehearsal.cs`, `tools/online_rehearsal.py`): after every build of the `party` branch, two real copies of the Linux build join up and play River Run, the Backyard and a versus with nobody at the controls, and their notes are compared.
- If the host's device goes to sleep (off to send somebody the code), the line rings back under the same code when it wakes up.

### Fixed
- Flies could still land out of reach while the frog was wedged against the rocks: what can be reached is measured from the middle of the pond now, not from the frog (`PlayArea.CanReach`, test T66).

## Round 20 (Dec 24, 2026): patterned frogs, and a shop with pictures

- **Ten new frogs** in the shop, 80 to 250 flies: Bumblebee, Moo, Strawberry, Watermelon, Koi, Tree, Gingerbread, Candy cane,
  Patchwork and Galaxy (he twinkles). They have their own eyes, tummies and toes. At a party everybody can wear any of them, online too.
- **How they work:** a coat is a colour for every point of the same frog model (`Resources/Storybook/Coats`, painted by
  `tools/storybook/coats.py`), so it costs nothing extra to draw. `StoryModel.Repaint` puts one on. To add one: paint it in `coats.py`,
  add it at the END of `Shop.Items` and `Party.Outfits`, draw its picture (`skins.py`), and raise `Online.Version`.
- **The shop shows every frog** (`FrogsUISkins.cs`). Reward frogs have a picture too: a dark shape until you've earned it.
- **Clean cheeks:** the one-colour frogs (pink, gold, blue...) had muddy green rings round their cheeks and toes.
- When you're out as Biscuit, Marmalade or Shadow, the frog who comes along wears his own coat now.
- Test T73. `[skins]` in a commit message runs T50, T56 and T73.

## Round 21 (Dec 24, 2026): photo mode

- **Pause > Photo,** or C during a round. Everything stands still while you walk the camera round the frog. Drag to turn, pinch or
  wheel to zoom, two fingers or the right mouse button to shift the picture; arrow keys and Q / E; right stick and triggers. Everything
  a drag can do has a button as well.
- **Poses:** as you were, sit, wave, hooray, hop, big jump, tongue out, wink, sleepy. Buddies join in, and so does everybody at a party.
  "Look here!" turns them all to the camera, and the bird can be asked to pop out.
- **Looks:** golden hour, dreamy, bubblegum, comic, old photo, black & white, moonlight, 8-bit. **Borders:** Polaroid, postcard,
  storybook, film, comic. The Polaroid and the postcard have the name of the place on them.
- **The photo pages** are at the back of the scrapbook: room for 24. From there (or straight from the print) save a copy, or share it on a
  phone or tablet. Pictures stay on the device: they aren't in save codes or cloud saves.
- **How it works:** `PhotoMode.cs` (camera, poses, taking the picture at 1920 or more whatever the graphics setting), `FrogsUIPhoto.cs`
  (board, print, photo pages), `PhotoFrames.cs` (the borders, built from menu pieces, so what you see is what's printed), `PhotoAlbum.cs`
  (keeping, saving and sharing). The looks are passes 6 to 9 of `FrogsFilters.shader`. Not while playing online: the game doesn't
  stop for one player.
- Saving: a download on the web (the share sheet on phones and tablets), Pictures / Frogs-N-Logs on computers, the gallery on Android 10 and
  up, the share sheet on iPhone and iPad (`FrogsPhotos.mm`; `Editor/PhotoPermission.cs` adds the reason iOS asks for). Apple TV has nowhere
  to save to, so there they just live in the scrapbook.
- Test T75. `[photo]` in a commit message runs T48, T51 and T75.

### Fixed
- **The Rumble switch** is right under the controller picture. It moved up after the December 2 play test, but in a small window it was still
  just out of sight.
- **The bird keeps its distance** until the tutorial gets to the step about dodging it (or 45 seconds go by), so nobody's eaten for reading.
  The Skip button goes once there's nothing left to skip.
- Long tips go on two lines instead of running under the mini map.
- Clouds were cut off by a straight line where the two ends of the sky meet.
- Keys have a space in their names ("Left Shift").
- The line-up stops offering "Join with mouse" once somebody has the mouse.
- **The Cartoon and Retro filters** (Pause > Graphics) turned dark wood red and green. They keep the real color now, just in flat bands.

## Round 22 (Dec 24, 2026): hats, shop pictures, and a smaller download

- **Every hat is a proper model now.** The top hat, crown, beanie, flower crown, halo, star crown, miner's lamp and turtle shell were
  put together from balls and cylinders (the beanie looked like a mushroom). They're sculpted in `tools/storybook/hats.py`, like the
  party update's hats in `critters.py`, and `GameDirector.ModelHat` says which is which. The halo and the lamp's glass still glow.
- **Everything in the shop has a picture:** hats, buddies, upgrades and abilities, drawn by `tools/storybook/shoppics.py`
  (`Resources/Storybook/Shop`, named after the item: `hat.top` is `hat-top.png`). A reward is a dark shape until you've earned it.
  Adding an item? Add its picture there: test T73 checks that everything has one, and that the words next to it fit.
- **Models ship squeezed** (`StoryPack.cs`): the same points in the same order, in less than half the download. The tools still write
  the plain kind into `out/`; `tools/storybook/pack.py out/Thing.bytes <Resources/Storybook>` squeezes one for the game, and
  `--unpack` turns it back.
- **The web version is a third smaller:** 40 MB instead of 60 (`BuildOptimizations.cs`): ground, scenery and chapter pictures are "crunched", Unity's film grain pictures are
  left out (the game has no film grain), and the engine is built to be small ("DiskSize"; the smaller-still "DiskSizeLTO" doesn't
  finish on GitHub's servers). `[web]` in a commit message tests the shop and builds
  the web version without publishing it, to see how big it is (kept with the run as `web-build`).
- **Every model was looked over** (Dec 25): measured by `tools/storybook/check.py` (inside-out faces, broken numbers, loose crumbs, and
  whether squeezing moved anything) and looked at from three sides with `view.py`; `compare.py` draws before and after. About 70 of the
  125 got repairs. Bent pipes curve (`bend`), flat things like stars, the ticket, the golden leaf and the captain's cap are built smooth
  instead of carved (`cushion`, `brim`), spots, pupils and eye highlights are painted on with clean edges (`decal`, `patch`, `stripe`),
  and small balls are round (`orb`). The scrapbook and shop pictures were drawn again. Biscuit's hair is a part of its own (`Tuft`)
  that goes away under a hat, so hats sit on his head, and the animals' eyes are painted on crisply too (`eyeball`).
- **Making new models?** The ink line is a slightly bigger dark shell, so anywhere a shape pinches it pokes through as a black scratch:
  keep notches wider than about 0.02, and paint details on flat rather than sticking thin rods to a surface.
