# Embermere • The Last Lantern

A playable third-person prototype for FantasyGame. A lantern keeper has lost the light that guides the last ferry home. Follow the brass lamps along the west shore and bring back the Thornhart's stolen flame.

## Start playing

For the Windows build, extract the whole folder and start **Embermere.exe**. Keep the data folder, DLLs and Mono runtime beside the executable.

In Unity 6000.5.8f1, preserve any unsaved edits in your current scene before switching. Open **Assets/Scenes/Embermere.unity** as the only scene and press Play. Click inside the Game view for mouse control. The playable region appears at runtime. The editor scene contains the camera with the bootstrap component, light and volume. Start a build with this scene explicitly selected if rebuilding. The repository's default build scene is still SampleScene.

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move and look | WASD and mouse | Left and right sticks |
| Sprint | Hold Shift | Hold left trigger or press left stick |
| Jump | Space | South button |
| Interact and advance dialogue | E | West button |
| Attack | Hold left mouse | Hold right trigger |
| Toggle focus on a nearby hostile | Tab | Right stick press |
| Camera distance | Mouse wheel | — |
| Swap shoulder | Q | Left bumper |
| Toggle rain or hints | R or H | D-pad up or down |
| Return to trail | B | Select |
| Pause or dismiss dialogue | Esc | Start |
| Restart from pause | Enter | North button |
| Quit from pause | F10 | — |

The prompts use keyboard labels. Gamepad bindings are implemented but have not been playtested on a physical controller.

## Walkthrough

1. Head downhill from the South Pass. Talk to Iven, the keeper in the orange coat. Advance both lines to start the hunt. Rain moves in.
2. Follow the lanterns past the bell tower. A blue-green starbloom beside the tower restores health once per run. Deep water or leaving the playable valley returns you to the trail.
3. Approach the antlered Thornhart. Focus and hold attack within about three metres. The violet circle marks an incoming pulse. Jump just before it lands, or sprint out of the ring. Its guard weakens between pulses. If you fall, the encounter resets and you return to the village.
4. Follow the bending road around the lake. Interact with the unlit stone at the north arch. Watch the light return, the rain clear and the ferry cross.
5. Return to Iven and finish his dialogue to earn the Brass Sun, a glowing companion. You can keep exploring or restart from the pause menu.

## Scope

This first slice is a short single-player encounter. Progress lives in memory and resets on restart or exit. A later save system could store the quest step, bloom state, reward, and last safe location. There are no disk saves, swimming, accessible house interiors, streaming or additional regions yet.

