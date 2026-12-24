# Space Game

First-person space game for Unity **6000.7.1f1** (URP). You start with nothing but a cockpit. Press **B** and build
the ship behind it: rooms, windows, engines, landing gear, an airlock. Then fly it, and walk around in it on the way.
Recover the five survey beacons; if the hull gets damaged, repair it at the repair console in an engine room.
Three planets orbit a sun, and the sun orbits a huge black hole. The warp drive (**R**) takes you there; press **G** to land.
Stop the ship and use the airlock to go outside: floating in space, or down the ramp after a landing.
Or stay inside and send a drone out from a drone station.
Three abandoned space stations are out there. Dock with **G**, float in, and find out what happened.
Now and then a UFO flies by and watches you from a distance.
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

## Controls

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

### Building the ship

Press **B** in the cockpit for the deck plan. In a room, **B** is for furniture and windows, and **Tab** opens the deck plan.

| Deck plan | | In a room | |
|---|---|---|---|
| Mouse wheel | Choose a part | Mouse wheel, Q / E | Choose furniture |
| Mouse or WASD | Point at a place | Click | Place, move, change a wall |
| Click | Build it on a green place | R / C / X | Turn / colour / remove |
| X / Z | Remove / undo | Z | Undo |
| Q / E | Turn the ship | | |
| N | Start over with just the cockpit. Again: a ready-made ship | | |

| Part | | Goes |
|---|---|---|
| Engine | Without one the ship can't fly. One moves 4 rooms at full speed. | Behind or beside a room, with nothing behind it |
| Landing gear | Without it the ship can't land. | Under a room or the cockpit |
| Airlock | The only way outside. There is one; building it again moves it. | Left or right of a room |
| Wing | Only for looks | Left or right of a room |
| Rooms | Empty or furnished. Up to 84: 12 behind each other, and 3 to each side of those. | Behind the cockpit or next to a room |

- Click on a room in the middle of the plan to put another one in front of it. The rest of the ship moves back.
- In a room, click an outer wall for a window, a big window or none, the ceiling for a skylight, and the floor for a glass floor.
- Click walls between rooms for a door, an open passage or no way through.
  To close an open passage again, look at its edge.
- Look at a wall, the floor or the ceiling and press C for other colours and light.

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

Put a **Drone station** in a room (Engineering, or build a **Drone bay**). Stop the ship or land, and press **F** at the station.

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
Beacons, hull and rooms stay as they were.

## Change it

- `Scripts/`: gameplay. Flight feel is tuned on the **Ship** object in the inspector (`ShipFlight`),
  suit limits on the **Player** object (`Spacewalk`, `Tether`),
  how often the visitor comes on **Universe > UFO** (`Ufo`; its menu has **Visit Now** for testing).
- Planets: orbits and sizes on the objects under **Universe** (`CelestialBody`), warp speed on **Ship** (`WarpDrive`),
  landing on **Ship** (`LandingGear`). Mountains, seas and colours are in `Scripts/Planets/PlanetShape.cs`;
  run **Space Game > Redraw Planet Maps** after changing them.
- Derelict stations: rooms, contents and logs are in `Editor/DerelictBuilder.Stations.cs`. Docking is on **Ship** (`Docking`).
- Drone: speed, range and battery on the **Drone** object (`Drone`).
- Black hole: size, pull and orbit time on **Universe > Black Hole** (`BlackHole`),
  the look on the **Black Hole** material. **Disc Thickness** there also sets how high the ship skims.
- Tesseract: speed and light on **Universe > Tesseract** (its menu has **Enter Now** for testing while playing),
  the look on the **Tesseract** material.
- New furniture: `Editor/ShipBuilder.Furniture.cs`. Kinds of rooms: `Scripts/Build/RoomPreset.cs`.
- The ready-made ship and the rules for attaching parts: `Scripts/Build/ShipPlan.cs`. The parts themselves: `Editor/ShipBuilder.Kit.cs` and `Editor/ShipBuilder.Outside.cs`.
- `Editor/`: code that models the ship, planets and HUD and builds the scene.
- **Space Game > Rebuild Scene** runs that code again. It overwrites manual edits to `Main.unity`.

The ship stays at the world origin and the universe moves around it, so walking inside is stable at any speed.
Planets are real size when you are near them. Far away they are drawn smaller and closer, so they fit in the camera's range.
