# Embermere • Fishing town review
15 December 2026

Open **Assets/Scenes/Embermere.unity** in FantasyGame and press Play. The scene builds its world at runtime. Use the number row for **0** (Herons’ Cut), **3** (Bell Lane) and **2** (Fishers’ Wharf). Press **M** for the full travel list. See **Docs/Embermere.md** for controls.

## What changed

The new waterfront has two facing quays, fishing boats, market awnings and a lighthouse. The lanterns, steep gables and timber frontages draw on the town references. The new knight wears weathered steel, a pale crest, linen cowl, blue cloth and a quilted skirt. The models are original procedural geometry.

The 47 buildings have open thresholds. The twelve trades are the blacksmith, weaponsmith, meat house, fishmonger, Heron Inn, bakery, apothecary, pottery, chandlery, weaver, cooper and smokehouse. The other buildings are 34 homes and a watermill. The homes reuse five names and share architectural and furniture elements. Seven residents cross thresholds on short local routes and return inside at night. Three day workers leave the wharf off camera. Iven remains available for the quest.

Active play starts at 06:00. Day and night each last 1,800 seconds, with fading light around sunrise and sunset. Dry intervals last 120–480 seconds and showers 60–240 seconds. Pausing freezes the cycle. The weather shortcut and scripted quest events start a new interval. The clock and weather reset on a fresh launch.

## Implementation

All gameplay paths below are relative to **Assets/Hollow/** in FantasyGame.

| Area | Files |
|---|---|
| Lots, terrain grading and clearance | Ward.cs, Settlements.cs, Valley.cs |
| Building shells and interiors | Hamlet.cs, HouseDetails.cs, Furnishings.cs, Resources/Hearth.shader, Resources/Carpentry.shader |
| Waterfront, pier and market | Harbour.cs, Market.cs |
| People and indoor camera | Figures.cs, Residents.cs, Traveler.cs |
| Rock collision, vegetation and ground blending | Bankwork.cs, Woodland.cs, Resources/Fell.shader |
| Clock and weather | LakeClock.cs, Weather.cs |
| Travel, HUD, integration and Windows checks | Journey.cs, Folio.cs, Embermere.cs, PlayerCheck.cs |

The build uses Unity 6000.5.8f1, URP 17.5.0 and the existing Input System and texture library. See **Docs/Embermere-Sources.md** for the texture credits. No new package, render pipeline, scene or project settings changes were needed. The Windows build explicitly selects Embermere because the default build scene is still SampleScene.

## Verification

- In an isolated Unity copy, the player controller crossed all 47 thresholds in both directions with residents temporarily excluded. All 47 right walls and 94 projecting lamps registered ray hits. In a separate test with a resident placed on one side of each of seven occupied doorways, the player passed in and out on the other side in all seven.
- The final run recorded 16 entries and 15 exits across the residents as they moved on their own. These are total crossings. The test did not cover every possible meeting of a player and a moving resident.
- After the vegetation clearance pass, the starting area had 35 nearby stone colliders and all 35 registered downward ray hits. The level also had 15 fixed groups of stone collision meshes. A movement test stopped the player before the selected outcrop. Earlier tests sampled 54 nearby stones before the final placement changes.
- Accelerated clock steps passed 06:00, 18:00 and the next 06:00 at 0, 1,800 and 3,600 seconds. One seeded run observed 14 rain state changes. Ordinary play uses a varying seed.
- The quest progressed through the encounter, beacon, return and restart. The Windows x64 build passed its automated movement, pause, rain, camera, night and travel checks for Herons’ Cut, Fishers’ Wharf and the Crown. The test used Direct3D 11 in batch mode. The optional launch flag **-embermere-smoke** runs the keyboard and camera checks and quits.
- The live project imported the tested gameplay files. Unity reported no script compilation failure or shader errors among the eight checked shaders. All 31 high-resolution surface maps loaded. The Embermere scene remained clean in Edit Mode.

## Limits and next review

The buildings have furnished interiors and open entrances. The shops have no transaction system. The tower and lighthouse are landmarks. The characters’ faces, hair, hands, cloth and locomotion still look procedural at close range. The crowd has local routines only. Small gravel, visual trim and some decorations remain passable. The woodland collision pool follows the player within roughly 26 metres. Ground blending and vegetation exclusions reduce visible joins and intersections. The tests cannot guarantee a seamless surface or collision at every point across the region. Check the thresholds while moving diagonally, climb the rocky verges and orbit the camera beside the counter and windows. Physical gamepads and lower-end hardware remain untested.
