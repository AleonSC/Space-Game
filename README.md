# Space Game

First-person space game for Unity **6000.7.1f1** (URP). Walk around a small ship, sit in the cockpit and fly it.
Recover the five survey beacons; if the hull gets damaged, repair it in the engine room.

## Open it

1. In Unity Hub: **Add project from disk**, pick this folder, open it with 6000.7.1f1.
2. The first open builds the scene by itself (`Assets/SpaceGame/Scenes/Main.unity`).
3. Press **Play**.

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

## Change it

- `Scripts/`: gameplay. Flight feel is tuned on the **Ship** object in the inspector (`ShipFlight`).
- `Editor/`: code that models the ship, planets and HUD and builds the scene.
- **Space Game > Rebuild Scene** runs that code again. It overwrites manual edits to `Main.unity`.

The ship stays at the world origin and the universe moves around it, so walking inside is stable at any speed.
