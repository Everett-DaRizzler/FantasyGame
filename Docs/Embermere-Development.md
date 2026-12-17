# Embermere development notes

## Wildlife and world map

See [wildlife integration and validation](Embermere-Wilds.md) and the [current controls](Embermere.md). The interactive ten-stop map replaces the travel keys in earlier development notes.

## Lantern glare correction

In Unity 6000.5.8f1 with URP 17.5.0 and Direct3D 12, the metal caps beneath the door lamps generated triangles with a zero tangent. Normalizing that vector in the building shader produced invalid HDR values. Bloom spread individual faulty pixels into large white discs, even when a building was far away in fog. Earlier 8-bit captures hid the fault.

- **Assets/Hollow/Hamlet.cs** now emits one triangle at a collapsed end of a curved surface and calculates the tangent from valid edges. **Assets/Hollow/Resources/Carpentry.shader** normalizes vectors safely.
- **Assets/Hollow/Atmosphere.cs** enables the camera’s Stop NaNs safeguard and caps the input to bloom at 6. The exposure, bloom intensity and weather curves are unchanged. **Assets/Hollow/Market.cs** softens a separate reflection on the fountain water.
- **Assets/Hollow/PlayerCheck.cs** now includes an HDR regression check. Run the Windows player with `-batchmode -force-d3d12 -embermere-smoke`. Look for `EMBERMERE HDR Bell Lane invalid=0` and `EMBERMERE TEST True` in the log. The test checks the raw half-float render target with post-processing and Stop NaNs disabled for the sample. The test restores both afterward.

Five matched daylight views in a test copy had 707 invalid pixels combined before the mesh change and zero after the mesh change alone. A second pass sampled 156 HDR frames at 1440 × 1000 across daylight, night, rain, shop entry and exit, and the walk down South Pass. None contained invalid RGB values. The normal Game view in FantasyGame was also checked at South Pass, Bell Lane and the blacksmith with bloom enabled. The Direct3D 12 Windows smoke test passed. The existing collision mesh warning for the lighthouse remains separate from the lighting bug. These checks cover the sampled routes and the development GPU only.

## Great Lake implementation • 15 December 2026

See [the fishing town review](Embermere-Port.md) for the current implementation, tests and known issues. The [earlier art review](Embermere-HD.md) and notes below describe previous builds.

The approved Great Lake concept replaces the small west-shore layout at runtime. The scene and bootstrap are still `Assets/Scenes/Embermere.unity` and `Assets/Hollow/Embermere.cs`. Use that scene alone. The editor displays the original bootstrap until Play Mode. See [the controls and tour](Embermere.md) and [texture credits](Embermere-Sources.md). The original test record is retained below as historical context.

The project remains on Unity 6000.5.8f1 with URP 17.5.0, Input System 1.20 and the original project settings. World coordinates are in metres. North is +Z. The town is on the west bank at X 0, Z 0. The nominal rectangle spans X −1,300 to 2,300 and Z −1,800 to 2,700. Its 16.2 km² includes the lake, steep mountain faces and scenery. Some ridges extend beyond the recovery bounds.

| Files under Assets/Hollow | Responsibility |
|---|---|
| Valley.cs, Settlements.cs, Journey.cs, Bankwork.cs, MillTurn.cs | Height field, 150 m terrain tiles, .75 m town samples and 3 m regional samples, route masks, bridges, location labels and nine playtest shortcuts |
| Surface.cs, Resources/Surfaces, Resources/Fell.shader, Resources/Carpentry.shader, Resources/ShoreNormal.mat | Ground, snow, wetness, masonry, timber and material retention |
| Harbour.cs, Market.cs, Hamlet.cs, Crossing.cs, Votive.cs | Quay, three skiff piers and ferry landing, deckhands, boats, market, houses, bell tower, beacon and quest ferry |
| Headwaters.cs, Resources/Torrent.shader | Glacial pool and animated cascades above the north bridge |
| Woodland.cs, Resources/WoodlandLeaves.shader, Resources/WoodlandMaterial.mat | Instanced trees, local trunk colliders, wind, ground cover and scree |
| Weather.cs, Atmosphere.cs, Resources/HighSky.shader, Resources/Mere.shader, Resources/Inversion.shader | Day and night, thin and heavy fog, rain, sky, waves and a reduced-resolution reflection camera |
| Embermere.cs, Traveler.cs, Figures.cs, Folio.cs, PlayerCheck.cs | Gameplay integration, orbit reset, travel keys, route guidance and opt-in Windows smoke checks |

### Verification

- Staged in a separate Unity editor project using the same gameplay sources and scene. The integration editor omits the Assistant package so it does not compete for the live MCP connection. No custom test harness or editor bridge is required at runtime.
- The automated Play Mode review visited all nine travel points and reported grounded at each. Terrain sampling every metre along the main west and east roads, north spur and both crossing routes found no submerged centre points or grades over 1.05. That is a height check. It cannot detect every local obstacle.
- A scripted Play Mode quest check used the interaction and combat routines with position jumps between the landmarks. It accepted the hunt, defeated the guardian, activated the beacon, returned for the reward, and restarted. The fight finished at 32 health on this run.
- The Windows x64 player was tested with Direct3D 11 on an RTX 3080. Run with `-batchmode -force-d3d11 -embermere-smoke` for the automated movement, weather, pause, travel, night and camera checks. The opt-in test saves uniquely named PNGs to the Unity persistent data directory, logs results, then exits.

### Remaining limits

Terrain and collision load synchronously. This is an early playable implementation. Scenery is generated from original procedural geometry and CC0 surface maps. Use the approved reference board for all visible work. Continue refining character anatomy, dockside poses, building variety and distant foliage against those images. Boats bob and the ferry responds to the quest. There is no boating or fishing interaction. Reflections use a second camera, fog is approximate and close trees use simplified collision. The full circuit has not been walked manually. No minimum-spec performance claim is implied.

## Original west-shore prototype • historical notes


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

The opening scene is a deterministic runtime composition. To revise the geography, edit Valley.Height, Valley.Road and Valley.Build together. The village and shrine routes rely on these world-space coordinates. The valley is a mesh with collision. That earlier lake used a surface shader superseded by the Great Lake reflection and wave system. Wetness changes the ground shading and produces procedural pools, with animated rain impacts. There is no planar reflection camera, fluid simulation or full day/night cycle.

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
