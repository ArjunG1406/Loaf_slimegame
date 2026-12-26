# Loaf

## Run
1. Install Unity 6.7 LTS (6000.7) in Unity Hub.
2. Unity Hub: `Add > Add project from disk`, choose the `SlimeProject` folder.
   Open it from this fresh folder, not on top of the older copy.
3. If Unity asks to enable the new input system and restart, click Yes.
4. `Assets/SlimeGame/Scenes/Game.unity` opens by itself. If not, use `Tools > Loaf > Open Game Scene`.
5. Press Play.

The Scene and Game views show a preview of level 1 while not playing.
`Tools > Loaf > Preview Level 1/2/3` switches it. The preview is not saved into the scene;
edit levels in `Scripts/Core/Levels.cs`.

## Controls
| Keys | Action |
|---|---|
| A/D or arrows | Move |
| Space | Hop (hold for height) |
| Esc or P | Pause, back |
| R | Restart level |
| Tab | Swap slime look |

Menus work with the mouse, or arrows and Enter.

## Menus
Main menu: Start Game (level 1), Load Game (continue or pick an unlocked level), Settings, Exit Game.
Finishing a level unlocks the next. Progress, best coin counts and settings are saved in PlayerPrefs.
Settings: music and sound volume, fullscreen, screen shake, tutorial tips, slime look, reset progress.

## Tutorials
A popup appears the first time you reach something new. Pause > Guide lists the ones you have seen.
"Reset progress" shows them again.

Sticky (purple) walls: jump at the wall, keep holding toward it, tap Space again while touching.

## Game
Three levels: Green Hollow, Frost and Fire, Sticky Climb. Reach the door.
Coins are optional. Spikes, lava, pits and saws kill. Land on a fire slime to stomp it.
Flags are checkpoints.

## Tests
`Window > General > Test Runner > EditMode`. A solver checks each level can be finished and each
coin reached; it ignores moving enemies and saws.

## Code
| Part | Files |
|---|---|
| Simulation, tips, progress (no engine types) | `Scripts/Core/` |
| Menus and widgets | `Menus`, `UiKit` |
| Game flow | `SlimeGameDirector`, `SaveStore` |
| Music and effects | `AudioDirector` |
| Squash and stretch | `SlimeDeformer`, `DampedSpring`, `DeformSettings` |
| Edit-mode preview | `Editor/LevelPreview` |

Collision is tile based in `GameWorld`. Physics2D is not used, so the same code runs in the game and the tests.
