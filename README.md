# Space Game

First-person space game for Unity **6000.7.1f1** (URP). You start in a small ship made of half-metre blocks.
Press **B** to change it block by block, or start over with just the cockpit. Then fly it, and walk around in it on the way.
Recover the five survey beacons; if the hull gets damaged, repair it at a repair console.
Three planets orbit a sun, and the sun orbits a huge black hole. The warp drive (**R**) takes you there; press **G** to land.
Stop the ship and use the airlock to go outside: floating in space, or down the ramp after a landing.
Or stay inside and send a drone out from a drone station.
Three abandoned space stations are out there. Dock with **G**, float in, and find out what happened.
Now and then a UFO flies by and watches you from a distance.
You are not alone on board: Iris, an android, lives on the ship. Press **F** to talk.
Get too close to the black hole and you fall in, to whatever is inside.

## Open it

1. In Unity Hub: **Add project from disk**, pick this folder, open it with 6000.7.1f1.
2. The first open builds the scene by itself (`Assets/SpaceGame/Scenes/Main.unity`).
3. Press **Play**.

If Unity asks to rebuild the scene after an update, choose **Rebuild**.

Commit the files Unity adds after the first open (`Scenes`, `Generated`, `Settings`, `ProjectSettings`).

## Saving

The game saves by itself, while you play and when you quit. You wake up on board, with the ship where you left it:
still landed or docked, or standing still in space. The files are in Unity's save folder.

| File | Keeps | Start over with |
|---|---|---|
| `ship.json` | The ship you built | **Space Game > Delete Saved Ship** |
| `stations.json` | What you did in the derelict stations, and the rewards | **Space Game > Delete Station Progress** |
| `flight.json` | Where the ship is, damage to the hull, and the beacons you found | **Space Game > Delete Flight Progress** |
| `keys.json` | The keys you changed | **Esc > Controls > Reset all** in the game |

A ship from before the blocks is kept as `ship.rooms.json`, but the game can't use it any more.

## Controls

**Esc > Controls** changes the keys: click a line, then press a key or a mouse button. If something else has that key, the two swap.
The texts in the game show your keys; this page shows the standard ones.

| On foot | | Flying | |
|---|---|---|---|
| WASD | Walk | Mouse | Steer |
| Shift | Sprint | W / S | Throttle up / down |
| Space | Jump | A / D, Space / Ctrl | Strafe, up / down |
| F | Use | Q / E | Roll |
| | | Shift | Boost |
| **Any time** | | R | Warp drive on / off |
| B | Build | G | Dock, land, take off |
| H | Help | X | All stop |
| Esc | Pause, menu | Right mouse | Look around |
| | | V / T | Outside view / next target |
| | | F | Leave the seat |

A gamepad works too. Its buttons, the mouse movement and the wheel can't be changed.

### Planets and the warp drive

| | Distance from the sun | One orbit | Turns once in | |
|---|---|---|---|---|
| Cinder | 8,000 km | 40 min | 20 min | Grey, craters, no air |
| Thalassa | 16,000 km | 60 min | 24 min | Seas, clouds, snow. You start next to it. |
| Goliath | 35,000 km | 120 min | 30 min | Desert, with rings |
| The sun | 400,000 km from the black hole | 6 hours | | |

From one sunrise to the next takes 40 minutes on each planet. Close to the ground the ship turns along with the planet.

1. Press **T** until the marker is on the place to go to, then **R**. The ship turns to it, gets faster and faster
   (up to 20,000 km/s) and stops there by itself, after 10 to 50 seconds. Press **R** or **X** to stop earlier.
2. Fly low over a planet and press **G**. The ship finds flat, dry ground and lands. **G** again takes off.
3. Leave through the airlock and walk down the ramp. There is no limit to the time you can spend on the ground.

Beacons Charlie, Delta and Echo are on the planets, under a beam of light. Walk or fly up to them.

### Building the ship

Press **B** to build where you stand, and **Tab** to fly around the ship while you build.

| | |
|---|---|
| Mouse wheel, Q / E | Choose what to build |
| Click | Place it. On a part or furniture with empty hands: move it |
| Hold click and drag | An area of blocks: rows, floors, walls. **R** turns it upright or flat |
| X | Remove. Hold and drag for an area |
| F | Swap blocks that are there for others (glass into a wall) instead of adding |
| R / C / Z | Turn / colour / undo |
| V | Clipping on or off |
| Middle click | Take the same block or neon in hand |
| Right click | Empty hands |
| N | Start over with just the cockpit. Again: the default ship |

| | | Goes |
|---|---|---|
| Hull, floor, glass, light, slope | Blocks of 0.5 m. You can walk up slopes. | Anywhere |
| Ladder | Look up and walk to climb | On a wall |
| Room | A whole room of blocks. Hold and drag to draw its floor plan, mouse wheel for the height | Next to what is there |
| Paint | Colours one side of a block, inside or outside | |
| Neon | Glowing strips, inside or outside. Click for a short one, hold and drag for a line | On the flat sides of blocks |
| Engine | Without one the ship can't fly. One moves 700 blocks at full speed (the default ship has 613). | On the hull, with nothing behind it |
| Small engine | Half the size, a quarter of the power | The same |
| Landing leg | The ship lands if the legs keep it from tipping over. | Under the ship |
| Airlock | The only way outside. There is one; building it again moves it. | In an outer wall |
| Door | Opens by itself | In a wall |
| Tether spot | To clip on to during a spacewalk | On the hull |

- **Clipping:** with it on, furniture, blocks and parts go through each other. Furniture goes exactly where you look, at any height, and turns in steps of 15°. Only the way out of the airlock has to stay free. What you placed stays when you turn it off.
- **Neon colours:** C takes the next one. **Hold C and turn the wheel** for any other colour. Click on a strip to give it, and all that is joined to it, the colour in your hand. The light switch does not dim neon.
- The ship can be 24 m wide, 19 m high and 38 m long.
- **A hole in the hull lets the air out** of that room. In build mode a marker shows where. Doors keep the air in the other rooms.

### Outside

| | |
|---|---|
| WASD, Space / Ctrl | Thrust (uses RCS fuel) |
| Mouse, Q / E | Look, roll |
| X | Brake (uses RCS fuel) |
| R | Reel in along the tether (no fuel) |
| F | Clip on to a tether spot, use |

- You are always on a 7 m tether. Clip on to the next glowing spot to go further.
- Oxygen lasts 3 minutes and the RCS tank holds 40 seconds of thrust. The airlock refills both.
- If the oxygen runs out, the ship reels you back in. With an empty tank, hold R for the same.

### Drone

There is a **Drone station** at the back of the default ship (build one from the category Engineering). Stop the ship or land, and press **F** at the station.

| | |
|---|---|
| WASD, Space / Ctrl | Fly, up / down |
| Mouse | Look |
| Shift | Faster (120 m/s instead of 30), uses the battery 3 times as fast |
| V | Outside view |
| F | Send it back. It flies home by itself; **F** at the station takes over again. |

- It gets 3 km away from the ship and flies for 5 minutes. After that it comes back by itself. The station charges it.
- Beacons can be recovered with it: fly close to one.

### Derelict stations

| | Where | Power cells to find | To take home |
|---|---|---|---|
| Meridian | 1 km from the start | 1 | Oxygen for 6 minutes instead of 3 |
| Kessler Refinery | Above the rings of Goliath | 2 | Drone battery: 10 minutes and 6 km |
| Vesper Observatory | In front of the black hole | 3 | Tether of 14 m instead of 7 |

1. Press **T** until the marker is on the station, and **R** if it is far away. Closer than 1 km, press **G** to dock.
2. Go to the airlock (the ship needs one) and board. There is no power, air or gravity, so you float, without a tether.
3. Find the yellow power cells and take them to the generator. It brings back light, air and gravity.
4. That also opens the sealed room, with something worth taking. The tablets on the walls tell the story.

There is one refill for the suit near each generator. If the oxygen runs out, you wake up in your airlock,
and what you found stays found. To leave, close the airlock and press **G** in the pilot's seat.

### Black hole

| Distance to the centre | |
|---|---|
| 200,000 km | It starts to pull. The speed readout shows how hard. Only the warp drive gets you away. |
| 70,000 km | Point of no return: you are caught in an orbit that shrinks for about a minute. |
| 50,000 km | The gas of the glowing disc drags you along. You skim just above it. |
| 40,000 km | You sink into the disc: about 10 seconds of burning gas, shaking and roaring. |
| 27,000 km | You drop out at its inner edge, and the nose turns back to the sky. |
| 10,000 km | The sky closes to a point ahead of you. |

While it closes, a tesseract grows around the ship: an endless lattice of bookshelves. The last point of sky becomes
a light, and the ship drifts there in about 80 seconds.
You can also fly around, at a third of the speed, or go outside. The light puts the ship back where it started.
Beacons, damage and the ship you built stay as they were.

## Your own music

The music changes with where you are. To replace it, put mp3, ogg or wav files in these folders and press Play:

| Folder in `Assets/Resources/My Music` | Plays |
|---|---|
| `Space` | In space: on board, on a spacewalk or with the drone |
| `Planet` | Close to a planet (below 8 km), or on it |
| `Station` | Aboard an abandoned station |
| `Black Hole` | When the black hole pulls hard, until you fall in |
| `Tesseract` | Inside the black hole |

- A folder without music plays the music that comes with the game. Take your files out to get that back.
- Music in `My Music` itself, outside the folders, is for everywhere that has none of its own.
- One piece in a folder repeats, several are played in any order. Mp3 leaves a short silence when it repeats.

## Change it

- `Scripts/`: gameplay. Flight feel is tuned on the **Ship** object in the inspector (`ShipFlight`),
  suit limits on the **Player** object (`Spacewalk`, `Tether`),
  how often the visitor comes on **Universe > UFO** (`Ufo`; its menu has **Visit Now** for testing).
- Planets: orbits, sizes and how fast they turn (**Turn Minutes**) on the objects under **Universe** (`CelestialBody`), warp speed on **Ship** (`WarpDrive`),
  landing on **Ship** (`LandingGear`). Mountains, seas and colours are in `Scripts/Planets/PlanetShape.cs`;
  run **Space Game > Redraw Planet Maps** after changing them.
- Derelict stations: rooms, contents and logs are in `Editor/DerelictBuilder.Stations.cs`. Docking is on **Ship** (`Docking`).
- Drone: speed, range and battery on the **Drone** object (`Drone`).
- Black hole: size, pull and orbit time on **Universe > Black Hole** (`BlackHole`),
  the look on the **Black Hole** material. **Disc Thickness** there also sets how high the ship skims.
- Tesseract: speed and light on **Universe > Tesseract** (its menu has **Enter Now** for testing while playing),
  the look on the **Tesseract** material.
- Music: how loud it is and how fast it changes on the **Game** object (`Music`).
- Screen overlay: `Editor/HudBuilder.cs` and `Scripts/UI/Hud.cs`. Pause menu: `Editor/MenuBuilder.cs`. Pictures: `Textures/UI`.
- Standard keys: the list in `Scripts/Core/Controls.cs`.
- New furniture: `Editor/ShipBuilder.Furniture.cs`.
- Iris: what it says and how it moves is in `Scripts/Crew/CrewMember.cs`, how it finds its way through the ship in `Scripts/Build/ShipWalk.cs`.
  The model is `Models/Android.blend` in the top folder of the project. `android.py` next to it makes it, with its animations, and exports it to the game.
- Models made in Blender: `Models/*.fbx`. Edit one in Blender, export it over the old file (Apply Scalings: **FBX All**, Apply Transform: on)
  and choose **Space Game > Rebuild Scene**. The names of its materials are those in `Generated/Materials`; **Fabric** and **Accent** change with the chosen colour.
  `Blender/decor.py` made them: `blender --background --python Blender/decor.py -- bonsai` makes one again, without a name all of them.
  To add one, put it in `Models` and in the list at the top of `Editor/ShipBuilder.Furniture.cs`.
- Models from Custom Story Maker: `Blender/storymaker.py` made them from its set pieces, which are all in `storymaker.json.gz`. To add another one:
  `blender --background --python Blender/storymaker.py -- --list` shows what there is (* is in the game already). Add it to `PIECES` in that file,
  run it, and add it to the same list.
- The default ship and the rules for attaching parts: `Scripts/Build/ShipPlan.cs`. Kinds of blocks and colours: `Scripts/Build/Block.cs`.
  The largest size: `BlockGrid.Limits`. Sizes and power of the parts: `Scripts/Build/ShipPart.cs`, their models: `Editor/ShipBuilder.Kit.cs`.
- `Editor/`: code that models the ship, planets and HUD and builds the scene.
- **Space Game > Rebuild Scene** runs that code again. It overwrites manual edits to `Main.unity`.

The ship stays at the world origin and the universe moves around it, so walking inside is stable at any speed.
Planets are real size when you are near them. Far away they are drawn smaller and closer, so they fit in the camera's range.

The font is [Oxanium](https://github.com/sevmeyer/oxanium), under the license next to it in `Assets/SpaceGame/Fonts`.
