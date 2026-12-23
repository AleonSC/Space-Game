# Space Game

First-person space game for Unity **6000.7.1f1** (URP). Walk around a small ship, sit in the cockpit and fly it.
Recover the five survey beacons; if the hull gets damaged, repair it in the engine room.
Stop the ship and use the airlock, on the left of the cabin, to go outside.
Now and then a UFO flies by and watches you from a distance.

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
| **Any time** | | X | All stop |
| H | Help | Right mouse | Look around |
| Esc | Pause | V / T | Outside view / next target |
| | | F | Leave the seat |

A gamepad works too.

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

## Change it

- `Scripts/`: gameplay. Flight feel is tuned on the **Ship** object in the inspector (`ShipFlight`),
  suit limits on the **Player** object (`Spacewalk`, `Tether`),
  how often the visitor comes on **Universe > UFO** (`Ufo`; its menu has **Visit Now** for testing).
- `Editor/`: code that models the ship, planets and HUD and builds the scene.
- **Space Game > Rebuild Scene** runs that code again. It overwrites manual edits to `Main.unity`.

The ship stays at the world origin and the universe moves around it, so walking inside is stable at any speed.
