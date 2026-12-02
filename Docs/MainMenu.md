# Main Menu Scene

The main menu is the first thing a player sees: a cozy classroom corner with a big window onto Helper Town, a wooden menu board on the table, and Robo the robot. Players are kids in K–2 (ages 5–8), seated, on Meta Quest 2/3 with **controllers**.

This doc covers how the scene is built, the five build steps and where each one stands, and where to change things.

---

## Quick start

1. Open the project in Unity 6 (6000.3.22f1).
2. Run **Community Helpers → Build All Scenes**.
   - The first run may ask to import **TMP Essential Resources**. Accept, then run it again.
   - It creates `Assets/Scenes/MainMenu.unity` (scene 0) and `Assets/Scenes/Game.unity` (scene 1, placeholder) and sets Build Settings.
3. Press Play over Quest Link, or build to the headset, and sit down.

> **Don't hand-edit `MainMenu.unity` or `Game.unity`.** The builder recreates the scene from code each time, so manual changes are lost on the next build. Change the builder scripts in `Assets/_Project/Editor/` instead (see [Where to change things](#where-to-change-things)).

---

## Decisions (what we're building, and why)

| Decision | Choice | Why |
|---|---|---|
| XR toolkit | **Meta XR SDK + Meta Interaction SDK** (`OVRCameraRig` + `OVRComprehensiveInteractionRig`) | Already installed; no XRI. |
| Input | **Controllers**, pressing with **ray (trigger) or poke** | The board sits ~0.6 m away so Robo and the board are both in view; that's past a kid's reach, so ray is the main input. Poke still works if they lean in. |
| Movement | **None** (seated). Teleport, turning and sliding are switched off. | Comfort. |
| Look | **Everything 3D**, stylized low-poly (Kenney CC0 kits) | Toy-like, friendly, cheap on Quest. |
| Fonts | **Fredoka** (titles, buttons) and **Andika** (body text) | Round and friendly; Andika writes "a" and "g" the way kids learn them. |
| Voice / sound | **Sound effects and music** (no voice yet) | Button clicks, volume up/down, high five, card sounds and a looping classroom theme. All clips in `Assets/Resources/GameAudio.asset`. |
| Card and icon art | **Placeholders** (colored chips with tiny 3D models) | Teammates are making the real art. |
| Grown-up menu | Called **Settings**, opens with a normal press (no 2-second hold) | Simpler. |

---

## Build steps

Each step ends with a **headset check-in** before the next one starts.

### Step 1: Room, rig and Helper Town ✅ merged (PR #1)

- One-click scene builder.
- Meta camera rig + interaction rig, with locomotion off and floor-level tracking.
- `SeatAnchor` places the whole room around the player's head at start, again when the headset is put on, and on recenter. Table height follows eye height. If the headset reports an unbelievable floor height (common over Link), it assumes a 1.15 m seated eye height. Press **R** in the editor to place the room again.
- Classroom: walls with a wide wood-framed window, a square-cornered table (now 1.8 × 1.1 m), and Kenney props (bookcases, books, plants, rug, teacher's desk, kid chairs).
- Helper Town: a street with six tinted buildings, each with a rooftop sign and its vehicle (Fire Station + fire truck, Hospital + ambulance, Library, Police + police car, School, Post Office + delivery truck), plus trees, a back row of houses and a skyline.
- Fonts and color tokens (`UIColors.cs`).

**Check-in:** Is the table at a good height? Is the town visible through the window? Do the controller rays show? Is teleport/turning gone?

### Step 2: Menu board and 3D buttons ✅ merged (PR #2)

- A wooden easel board on the table (0.80 × 0.56 m, tilted back 25°): a rounded frame, a cream panel, a chalk ledge, and legs down to the table. It pops in (scale 0.9 → 1.0) 0.6 s after the scene starts.
- **Layout on the table:** the board sits 20 cm left of center. Robo stands to the right and closer to the player (about 0.65 m away). Both are turned to face the seat, so the middle of the window stays open for the view outside. The table is 1.8 × 1.1 m.
- The button layout is designed on a 0.62 × 0.42 m panel and scaled to fill 90% of the board's panel (`ContentFill`), so everything grows together and leaves a clear cream border inside the wood frame.
- **Main panel** with four chunky 3D buttons:

  | Button | Color | Shows |
  |---|---|---|
  | **Play** | green | ▶ icon + six helper chips |
  | **Quick play** | blue | ⚡ icon + three helper chips |
  | **How to play** | lilac | ? |
  | **Settings** | gray | gear icon |

- `KidButton3D` states:

  | State | Look | Feel |
  |---|---|---|
  | Normal | as built | – |
  | Hover (ray on it, or controller within 5 cm) | yellow glow ring, face grows 3% | – |
  | Pressed | face pushes in 7 mm and darkens 12% | 0.08 s controller buzz |
  | Released | springs back, fires the button's action | – |
  | Disabled | grayed out, ignores input | – |

  Double taps within 0.4 s are ignored.
- The buttons only **log** for now. The real flow is step 4.
- Editor testing without a headset: press **1–4** in Play mode to press Play / Quick play / How to play / Settings.

**Check-in:** Can you reach every button with the ray? Can you poke them by leaning in? Is the board the right size and distance? Are the hover glow, press and buzz noticeable? Are the helper chips readable?

### Step 3: Robo and the title sign ✅ merged (PR #3)

- **Robo:** our own robot, built from rounded parts by `Editor/RoboBuilder.cs` (no outside model). No free download matched "light gray, big eyes, separate movable parts", so we built one.
  - About 36 cm tall, standing on the table right of the board and closer to the player, facing the seat.
  - Light gray shell and a dark face screen with **big white eyes** (blink, and pupils follow the player). It also has a smile, rosy cheeks, blue ear bolts, an antenna with a yellow ball, and a glowing heart on its chest.
  - **Separate parts**, each on its own pivot: body, head, left arm, right arm, antenna, both eyes and both pupils. `RoboController` animates them all in code:

    | Motion | What moves |
    |---|---|
    | Idle | bob and sway, arm swing, antenna wobble, heart pulse, head turning toward the player |
    | Wave | hello right after the board pops in, then again now and then (every 10–18 s, Wave or Yes) |
    | Jump | hop with squash and stretch, both arms up |
    | Yes | head nods |
    | Thumbs up | arm forward, head tilt |
    | Surprised | eyes pop bigger for a moment |
    | Picked up ("Wheee!") | eyes go wide, mouth becomes an open "O", arms wave in the air, antenna wiggles fast |

  - **Pick Robo up:** point a controller at Robo (or reach it) and squeeze the **grip** button. Meta Interaction SDK `Grabbable` + `HandGrabInteractable` + `DistanceHandGrabInteractable` (the rig grabs with hand-grab interactors for both hands and controllers) let kids grab it from the seat, with a pinch/trigger or a grip/whole-hand grab. When you let go, Robo flies back to its spot with a little hop and a happy nod.

  - It cheers when buttons are pressed:

    | Button | Robo does |
    |---|---|
    | Play / Quick play | Jump |
    | How to play | Yes |
    | Settings | Thumbs up |

    Each cheer also shows a quick "surprised" face.
- **Title sign:** a hanging marquee banner (2.46 × 0.58 m) in front of the top of the window, tilted down toward the seat.
  - Chunky yellow letters ("Community Helpers") with an ink outline and stacked depth layers so they look 3D. The letters bounce in a wave.
  - Marquee bulbs chase around a wide coral border. The stars sit outside the border so they never cover the bulbs.
  - Twinkling stars, and a gentle sway from its ropes.
  - A **confetti** burst once, when the menu loads (not on button presses).
- **Party bunting** in the helper colors along the front and side walls, and a ceiling for everything to hang from.
- **Life outside the window:**
  - A cute propeller plane flies back and forth across the sky nonstop (`PlaneFlyby`): left to right on a near pass, a banked U-turn, right to left on a slightly farther pass, and around again. The straight passes cross the whole window; the U-turns happen past the ends of the view, and the flight path (10 m up, between the back-row houses and the skyline) clears every building.
  - Cars (sedan, taxi, SUV, van, sports car, truck) drive slowly right to left along the street at random intervals (`StreetTraffic`; 3–9 s apart, never closer than 7 m).
  - The street was widened to 3.2 m (a driving lane plus a parking lane for the helper vehicles), so the buildings sit about 1 m further back.

**Check-in:** Is Robo visible and the right size? Does it face you? Do its animations play (idle, wave, cheers)? Is the sign readable from the seat without craning your neck? Is it exciting without being too busy? Is the confetti fun, or too much?

### Step 4: Navigation and flow 🔨 in progress (branch `Main-Menu-Step-4`)

```
Main ──Play / Quick play──▶ Dress up Robo! ──Let's go!──▶ High five! ──(touch Robo's hand)──▶ Game scene
 │ ▲                          │                      │                                        │
 │ └─────────── Back ─────────┘ ◀──────── Back ───────┘                                        │
 │ ◀──────────────────────────────── Home (on the table) ────────────────────────────────────┘
 ├──How to play──▶ How to play ──Back──▶ Main
 └──Settings────▶ Settings ──Back──▶ Main      (Quit closes the app)
```

- **Panels on one easel:** all menu screens live on the same board. Opening one shrinks the current panel out and pops the new one in (about 0.35 s, buttons blocked meanwhile). The board itself never moves. Every sub-panel has a Back button that returns to Main.
- **Play / Quick play** set the mode (Full = 6 helpers, Quick = 3) and open **Dress up Robo!** (team call, Nov 17: this replaced the "Who are you today?" animal picker).
  - Four hat buttons, each showing its hat: **Firefighter** (red helmet), **Police** (navy cap), **Mail carrier** (blue cap), **Doctor** (head mirror).
  - Picking one drops that hat onto Robo's head with a spin, and he nods (`RoboDressUp`). The picked button stays glowing.
  - **Let's go!** is grayed out until Robo has a hat.
- **High five!** After Let's go!, Robo hops to the front of the table (within reach, about 0.4 m from the seat), turns to the player and holds up his hand, which glows. When either hand or controller touches it (within 14 cm), Robo jumps and the **Game** scene loads (`RoboHighFive`). This also warms the player up for reaching out to touch things, which is how cards are picked up. **Back** takes Robo home and returns to the hats.
- **Game scene:** one scene for both modes. `GameSession` carries the mode and Robo's hat, and Robo wears the hat in the game.
  - Same room, town and Robo, with a confetti burst on load. There's no easel: the game, its progress and the end of the round are all on the table (see [GameTable.md](GameTable.md)).
- **Settings:**
  - Volume − / + with 5 dots (applied with `AudioListener.volume`, saved in PlayerPrefs by `GameSettings`).
  - **Re-center view:** puts the table, menu and Robo back in front of the player (for when a kid shifts in the seat or turns around). Robo waves.
  - A grown-ups note, **Back**, and **Quit**.
- **How to play:** three picture cards that match the real game ("Pick up a card from the deck.", "Put it with its helper.", "Fill all the stars!"), a tip ("Wrong card? A helper at the window will give you a hint!") and Back. To update it in an existing menu scene: **Community Helpers → Update Main Menu (Robo, How to Play, People)**.
  - When a real tutorial exists, point this button at a Tutorial scene instead.
- **Helper icons appear only on the main menu** (the Play and Quick play buttons), because the final helper art isn't decided yet.
- **Screen fades:** `ScreenFader` (a cream quad in front of the camera) fades in when a scene starts and out before loading the next. There's no camera motion.
- **Build:** **Community Helpers → Build All Scenes** builds `MainMenu` (scene 0) and `Game` (scene 1) and sets Build Settings.
- **Editor shortcuts (Play mode):**

  | Key | Does |
  |---|---|
  | 1–4 | Main buttons |
  | F / P / M / D | Put the Fire helmet / Police cap / Mail cap / Doctor's mirror on Robo |
  | Enter | Let's go! |
  | Space | High-five Robo |
  | Backspace | Back (or back to the menu in the Game scene) |

**Check-in:** Does every button go to the right place, and does Back always return where you'd expect? Are the hat buttons easy for kids (big enough, clear which one is picked)? Can a seated child reach Robo's raised hand? Do the fades feel comfortable? Do settings stick after restarting?

### Step 5: Polish ⏳

- Idle hint: after 20 s, the Play button pulses and Robo points.
- Performance pass (72 FPS, draw calls).
- Trim the Kenney kits to the models we actually use.

---

## How the scene is put together

```
MainMenu
├─ Sun Light
├─ OVRCameraRig                       Meta camera rig (OVRManager: floor-level tracking)
│  └─ OVRComprehensiveInteractionRig  controller ray + poke (locomotion children disabled)
└─ World                              SeatAnchor moves this to the player at start
   ├─ Room                            walls, floor, ceiling, window frame
   ├─ HelperTown                      street, buildings, signs, vehicles, trees, skyline
   ├─ ClassroomProps                  Kenney furniture
   ├─ TitleSign                       TitleSignAnimator; ropes, Swing/Sign (border, bulbs, letters, stars), Confetti
   ├─ Bunting                         flag strings on the front and side walls
   └─ Table                           SeatAnchor sets its height
      ├─ MenuBoard                    MainMenuController (pop-in, button actions)
      │  ├─ Board                     frame, panel, ledge (tilted 25°)
      │  │  └─ Panel_Main             Btn_Play, Btn_QuickPlay, Btn_HowToPlay, Btn_Settings
      │  └─ BackLeg / FrontFoot ×2
      └─ Robo                         RoboController; Rig/Body (Torso, Arm_L, Arm_R, Head (Eyes, Pupils, Antenna))
```

Each button:

```
Btn_<Name>       KidButton3D, PokeInteractable, RayInteractable
├─ Base          dark rounded slab
├─ Glow          yellow ring, shown on hover
├─ Face          colored slab (moves on press)
│  └─ Content    label (TextMeshPro) and icons
└─ Surface       PlaneSurface + BoundsClipper + ClippedPlaneSurface (shared by poke and ray)
```

---

## Where to change things

| I want to change… | File | What to edit |
|---|---|---|
| Room size, window, table size/position | `Editor/MainMenuSceneBuilder.cs` | Constants at the top (`TableSize`, `TableCenterZ`, `WindowX`, …) |
| Table height vs. eye height, floor fallback | `SeatAnchor` component on **World** (Inspector) | `tableTopBelowEye`, `assumedEyeHeight`, `useRealFloor` |
| Town buildings, colors, vehicles, signs | `Editor/MainMenuSceneBuilder.cs` → `BuildHelperTown` | The `places` list |
| Classroom props | `Editor/MainMenuSceneBuilder.cs` → `BuildClassroomProps` | |
| A Kenney kit shows up backwards | `Editor/KenneyKit.cs` | `FrontYaw` (0 or 180) |
| Board position, tilt, size | `Editor/MenuBoardBuilder.cs` | `BoardCenter` (x = offset from center; negative is left), `BoardTilt`, `PanelSize` (buttons scale with it), `ContentFill` (how much of the panel the buttons use) |
| Robo's spot | `Editor/MainMenuSceneBuilder.cs` → `BuildRobo` | `roboPos` |
| Robo's look (size, parts, colors) | `Editor/RoboBuilder.cs`, `Scripts/UIColors.cs` | `RigScale`; `RoboShell`, `RoboJoint`, `RoboEye` |
| Robo's behavior (greet, fidget, blink, how much it looks at you) | `RoboController` on **Robo** (Inspector) | `greetDelay`, `fidgetEvery`, `blinkEvery`, `headFollow` |
| Title sign size, height, tilt, text | `Editor/TitleSignBuilder.cs` | `HangY`, `BorderSize`, `TiltTowardPlayer`, `Title`, `TitleEm` |
| Sign animation (bounce, bulbs, spin, sway, confetti timing) | `TitleSignAnimator` on **TitleSign** (Inspector) | |
| Plane speed, height, loop size (`halfWidth` = where it turns around) | `PlaneFlyby` on **HelperTown/SkyLife** (Inspector); height in `BuildPlane` | `speed`, `halfWidth`, `turnRadius`, `bankDegrees` |
| Traffic speed, how often cars come, which cars | `StreetTraffic` on **HelperTown/Traffic** (Inspector); car list in `BuildTraffic` | `speed`, `secondsBetweenCars`, `minGap` |
| Menu flow (what each button opens, Back behavior, scene names) | `Scripts/Menu/MainMenuController.cs` | `OnPlay`, `OnLetsGo`, `gameScene` |
| Dress up Robo!, High five!, Settings and How to play panels (layout, labels) | `Editor/MenuPanelsBuilder.cs` | |
| Robo's hats (shapes, colors), the high-five glow, where Robo waits for the high five | `Editor/RoboHatsBuilder.cs` | `BuildHat`, `HighFiveSpot` |
| How close a hand has to get for a high five, hop speed | `RoboHighFive` on **Robo** (Inspector) | `touchRadius`, `hopTime` |
| Saved settings (volume) | `Scripts/GameSettings.cs` | |
| Which clip plays for what, music volume | `Assets/Resources/GameAudio.asset` (Inspector); player in `Scripts/GameAudio.cs` | `musicVolume`, `cardPickupVolume` |
| A button's sound (click, volume up/down, none) | `KidButton3D` (Inspector) | `pressSound` |
| What carries into the game (mode, Robo's hat) | `Scripts/GameSession.cs` | |
| Fade color and timing | `ScreenFader` on **CenterEyeAnchor/ScreenFader** (Inspector); color in `AddScreenFader` | `fadeInOnStart`, `fadeOut` |
| Button layout, labels, icons, helper chips | `Editor/MenuBoardBuilder.cs` → `Build` | |
| Button feel (press depth, glow, buzz, debounce) | `KidButton3D` (Inspector, or defaults in `Scripts/Menu/KidButton3D.cs`) | |
| Colors | `Scripts/UIColors.cs` | |

After changing a builder script, run **Community Helpers → Build All Scenes** again.

**Changing only the classroom props, title sign, fish bowl or the cheers?** Run **Community Helpers → Update Classroom (props, title sign, fish bowl, cheers) in both scenes** instead. It swaps just `World/ClassroomProps` and `Table/FishBowl`, refits the sign's stars and ropes, and (Game scene only) rebuilds the cheers (`World/Praise` and the two speech bubbles). The Game scene's hand-placed cards and prefabs are kept. **Update Game Table** also rebuilds the cheers, since it makes a new `CardGame`.

### Bubbles the goldfish (both scenes)

A round, open-top glass bowl on the table's back-left corner, with pebbles, a plant and a name card. Bubbles wanders the bowl, wags its tail and blows a bubble now and then. **Look at the bowl** for about half a second and Bubbles swims to the front glass, faces you, wiggles and blows bubbles (then waits 8 s before doing it again).

### Cheers for right cards (Game scene)

After each right card, **Robo and Bubbles take turns** cheering in a speech bubble, the same cream bubble the hint helpers at the window use (`SpeechBubble`, built by `TownPeopleBuilder.BuildBubble`), scaled down for the table:

| Turn | What happens |
|---|---|
| Robo (1st, 3rd, …) | "Good job!" (or another line) over Robo, and Robo **dances**: a bouncy side-to-side shuffle with arm pumps, then a spin. |
| Bubbles (2nd, 4th, …) | Bubbles **jumps out of the bowl** facing you, with a somersault, a splash going out and coming back in (drops, bubbles, a "bloop" and a splash sound). The line ("Fin-tastic!" or another) pops up on the way up. Right after splash-down, Robo dances. |

The last card of the round is left to the end-of-round celebration. Lines never repeat twice in a row.

**Editor tests (Play mode):** **P** places the next card right (CardGame), which sets off the next cheer. **B** makes Bubbles jump, **G** makes Bubbles come say hi.

| I want to change… | File | What to edit |
|---|---|---|
| What Robo and Bubbles say, how long a line stays up | `PraiseBuddies` on **World/Praise** (Inspector), defaults in `Scripts/Game/PraiseBuddies.cs` | `roboLines`, `fishLines`, `sayFor`, `danceAfterFish` |
| Where the bubbles sit and how big they are | `Editor/PraiseBuilder.cs` | `OverRobo`, `OverBowl`, `BubbleScale` |
| Robo's dance | `Scripts/Menu/RoboController.cs` | `Action.Dance` in `Update` (length in `Begin`) |
| How high and long Bubbles jumps | `Goldfish` on **Table/FishBowl/Goldfish** (Inspector) | `leapHeight`, `leapAirTime` |
| How the fish swims, how long you look before it says hi | `Goldfish` (Inspector) | `speed`, `lookAngle`, `lookTime`, `hiCooldown` |
| Bowl spot and size, the fish's name, the fish's look | `Editor/FishBowlBuilder.cs` | `BowlSpot`, `FishName`, `BuildFish`, `BowlProfile` |
| Jump and splash sounds, volume | `Assets/Resources/GameAudio.asset` (Bubbles) | `fishJump`, `fishSplash`, `fishVolume` |
| Re-make those sounds | `Tools/make_fish_sounds.py` (run from the project root: `python Tools/make_fish_sounds.py`) | Synthesized, so no license to track |

**Checking your layout:**

| Command | What it does |
|---|---|
| **Community Helpers → Check Scenes for Clipping** | Measures every object in both scenes and lists anything poking more than 1 cm into a wall, the ceiling, a prop or the table. It also checks the table at the lowest and highest heights SeatAnchor can pick (0.45 m and 0.80 m). Report: Console and `Logs/ClipAudit.txt`. Expected overlaps (table legs below the floor, legs on the rug) are listed in `Editor/ClipAudit.cs`. |
| **Community Helpers → Take Classroom Snapshots** | Renders the Main Menu from the seat (forward, left, right, behind) and a few close-ups and a top-down view to `Logs/Snapshots/*.png`, for checking layout without a headset. |

---

## Folders and assets

| Path | What's there |
|---|---|
| `Assets/_Project/Scripts/` | Runtime code (`SeatAnchor`, `UIColors`, `Menu/KidButton3D`, `Menu/MainMenuController`, `Menu/ControllerHaptics`) |
| `Assets/_Project/Editor/` | Scene builders and helpers (editor-only; not in builds) |
| `Assets/_Project/Fonts/` | Fredoka and Andika `.ttf` files + OFL licenses; `SDF/` holds the generated TextMeshPro font assets |
| `Assets/_Project/Materials/` | Generated materials (safe to regenerate by rebuilding) |
| `Assets/_Project/Meshes/Generated/` | Generated rounded slabs and icon meshes |
| `Assets/_Project/ThirdParty/Kenney/` | Kenney kits (FBX + textures + `License.txt`, CC0) |
| `_Downloads/` (project root, git-ignored) | The original Kenney zips. Not committed. Get them from kenney.nl if you need to re-extract. |

**Licenses:** Kenney kits are CC0 (no attribution required, but appreciated). Fredoka and Andika are under the SIL Open Font License (license files included next to the fonts).

---

## Known issues / to-do

- The Kenney kits include several hundred models we don't use. Trim them in step 5.
- The helper icons and button icons are placeholders until the team's card art is ready.
