# Space Game

First-person space game for Unity **6000.7.1f1** (URP). Walk around a small ship, sit in the cockpit and fly it.
Recover the five survey beacons; if the hull gets damaged, repair it in the engine room.
Three planets orbit a sun, and the sun orbits a huge black hole. The warp drive (**R**) takes you there; press **G** to land.
Stop the ship and use the airlock, on the left of the cabin, to go outside: floating in space, or down the ramp after a landing.
Now and then a UFO flies by and watches you from a distance.
Get too close to the black hole and you fall in, to whatever is inside.
Press **B** to add rooms to the ship and furnish it the way you like.

## Open it

1. In Unity Hub: **Add project from disk**, pick this folder, open it with 6000.7.1f1.
2. The first open builds the scene by itself (`Assets/SpaceGame/Scenes/Main.unity`).
3. Press **Play**.

If Unity asks to rebuild the scene after an update, choose **Rebuild**.

Commit the files Unity adds after the first open (`Scenes`, `Generated`, `Settings`, `ProjectSettings`).

## Controls

| On foot | | Flying | |
|---|---|---|---|
| WASD | Walk | Mouse | Steer |
| Shift | Sprint | W / S | Throttle up / down |
| Space | Jump | A / D, Space / Ctrl | Strafe, up / down |
| F | Use | Q / E | Roll |
| | | Shift | Boost |
| **Any time** | | R | Warp drive on / off |
| B | Build | G | Land, take off |
| H | Help | X | All stop |
| Esc | Pause | Right mouse | Look around |
| | | V / T | Outside view / next target |
| | | F | Leave the seat |

A gamepad works too.

### Planets and the warp drive

| | Distance from the sun | One orbit | |
|---|---|---|---|
| Cinder | 8,000 km | 40 min | Grey, craters, no air |
| Thalassa | 16,000 km | 60 min | Seas, clouds, snow. You start next to it. |
| Goliath | 35,000 km | 120 min | Desert, with rings |
| The sun | 400,000 km from the black hole | 6 hours | |

1. Press **T** until the marker is on the place to go to, then **R**. The ship turns to it, gets faster and faster
   (up to 20,000 km/s) and stops there by itself, after 10 to 50 seconds. Press **R** or **X** to stop earlier.
2. Fly low over a planet and press **G**. The ship finds flat, dry ground and lands. **G** again takes off.
3. Leave through the airlock and walk down the ramp. There is no limit to the time you can spend on the ground.

Beacons Charlie, Delta and Echo are on the planets, under a beam of light. Walk or fly up to them.

### Building

| Press B, then | | Deck plan (Tab) | |
|---|---|---|---|
| Mouse wheel, Q / E | Choose furniture | Mouse or WASD | Point at a place |
| Click | Place, move, change a wall | Mouse wheel | Choose the kind of room |
| R / C / X | Turn / colour / remove | Click | Build the room on a **+** |
| Z | Undo | X / Z | Remove a room / undo |

- Up to 56 rooms: 8 behind each other, and 3 to each side of those.
- Click walls between rooms for a door, an open passage or no way through, and outer walls for a window.
  To close an open passage again, look at its edge.
- Look at a wall, the floor or the ceiling and press C for other colours and light.
- The ship is saved by itself, in `ship.json` in Unity's save folder. **Space Game > Delete Saved Ship** starts over.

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
Beacons, hull and rooms stay as they were.

## Change it

- `Scripts/`: gameplay. Flight feel is tuned on the **Ship** object in the inspector (`ShipFlight`),
  suit limits on the **Player** object (`Spacewalk`, `Tether`),
  how often the visitor comes on **Universe > UFO** (`Ufo`; its menu has **Visit Now** for testing).
- Planets: orbits and sizes on the objects under **Universe** (`CelestialBody`), warp speed on **Ship** (`WarpDrive`),
  landing on **Ship** (`LandingGear`). Mountains, seas and colours are in `Scripts/Planets/PlanetShape.cs`;
  run **Space Game > Redraw Planet Maps** after changing them.
- Black hole: size, pull and orbit time on **Universe > Black Hole** (`BlackHole`),
  the look on the **Black Hole** material. **Disc Thickness** there also sets how high the ship skims.
- Tesseract: speed and light on **Universe > Tesseract** (its menu has **Enter Now** for testing while playing),
  the look on the **Tesseract** material.
- New furniture: `Editor/ShipBuilder.Furniture.cs`. Kinds of rooms: `Scripts/Build/RoomPreset.cs`.
- `Editor/`: code that models the ship, planets and HUD and builds the scene.
- **Space Game > Rebuild Scene** runs that code again. It overwrites manual edits to `Main.unity`.

The ship stays at the world origin and the universe moves around it, so walking inside is stable at any speed.
Planets are real size when you are near them. Far away they are drawn smaller and closer, so they fit in the camera's range.
