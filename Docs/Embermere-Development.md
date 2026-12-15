# Embermere development notes

## Integration

This is a standalone prototype scene in the existing Unity 6000.5.8f1 URP 17.5 project. It uses CharacterController, Input System 1.20, URP Lit and Unlit, generated meshes, and a small set of shaders. No additional project packages are required. Start it as the sole scene. Its lighting, fog, cursor and pause state are scene-wide. The project build list and SampleScene are unchanged.

| Path under Assets | Responsibility |
|---|---|
| Scenes/Embermere.unity | Prototype scene, directional light, global volume and bootstrap on the main camera |
| Hollow/Traveler.cs | Camera orbit, zoom, shoulder, focus, wall sweep and movement |
| Hollow/Valley.cs | Seeded height field, collision, mountain silhouettes, paths, shore, trees, rocks and wildflowers |
| Hollow/Hamlet.cs | Modular houses, steeples, arch, fences and lanterns |
| Hollow/Figures.cs | Procedural character meshes and animated poses |
| Hollow/Weather.cs | Weather transitions, directional and ambient light, fog, rain, impact rings and synthesized ambient audio |
| Hollow/Resources/ | Sky, lake and ground shaders plus material assets to retain player shader variants |
| Hollow/Embermere.cs | Startup, input orchestration, quest, combat, interaction, recovery and sound cues |
| Hollow/Crossing.cs | Ferry crossing, beacon response and Brass Sun companion |
| Hollow/Folio.cs | HUD, markers, health bars, dialogue and pause panel |
| Hollow/PlayerCheck.cs | Optional Windows smoke test with the -embermere-smoke flag. It writes two unique PNGs to the Unity persistent data folder, logs their paths and exits. |

The opening scene is a deterministic runtime composition. To revise the geography, edit Valley.Height, Valley.Road and Valley.Build together. The village and shrine routes rely on these world-space coordinates. The valley is a mesh with collision. The lake uses a stylized surface shader. Wetness changes the ground shading and produces procedural pools, with animated rain impacts. There is no planar reflection camera, fluid simulation or full day/night cycle.

## Regression checklist

- In a blank test area, place a wall two metres behind the player. Confirm that the camera pulls in and recovers, swap shoulders, look up and down, and test zoom beside a building.
- Run downhill. Jump, land, speak to Iven, dismiss the dialogue once, then accept the quest. Check that rain fades in and the objective changes.
- Deliberately lose to the Thornhart. Check full health, village recovery, enemy reset and continued quest. Return, use focus, jump the pulse, and hold attack. The enemy should disappear exactly once.
- Follow the lantern road to the north arch. Restore the beacon. Check that the rain clears and the green-sailed ferry approaches the village. Return to Iven and verify the companion light.
- Test Esc, resume, restart, weather toggle, trail return and deep water. Check that restarting restores the quest, bloom, camera, beacon and enemy.
- Before expanding, profile the wet combat encounter on agreed minimum hardware, test gamepads, revisit camera occlusion near foliage and narrow geometry, and define a persistence format. Prototype art is generated in Unity. There is no dependency on a running Blender or MCP session to play.


## Verification on 15 December 2026

- The open FantasyGame editor recognized the new scene and bootstrap type through MCP. Its original unsaved SampleScene was preserved.
- An isolated Unity 6000.5.8f1 copy was used for Play Mode and Windows builds, with the AI Assistant dependency omitted there to avoid a second editor bridge. Project settings and the build list in FantasyGame were left alone. The game scripts, resources and scene were compared against the source project.
- A movement fixture with a wall two metres behind the avatar retracted the camera to 1.66 m behind the feet. A jump reached 1.17 m above the test floor and landed. Sprint reached 7.4 m/s. A 90-degree orbit request returned 90 degrees.
- Automated Play Mode checks drove the controller along the route and called the quest and attack methods. They reached Iven, accepted the hunt, lost the encounter, recovered and retried with timed jumps, defeated the Thornhart, lit the beacon, returned to Iven and restarted. The final fight ended at 66% health. These were scripted checks, not a manual playthrough.
- The visible Windows build captured both weather states. The opt-in smoke test used a virtual Input System keyboard for R, Esc twice and W. It observed full rain, pause and resume, and 3.15 m of movement. Run the capture test in a visible window. Hidden-window capture failed on the test machine.
- Physical gamepad behavior, performance on minimum hardware and a full manual quest playthrough remain unverified.
