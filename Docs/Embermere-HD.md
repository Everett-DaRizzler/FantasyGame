# Embermere • high-definition art review
15 December 2026 · The Last Lantern · Unity 6000.5.8f1 · URP 17.5

## What changed

The ten roles in `.codex/agents/` now share the visual target in `ART_DIRECTION.md` and have individual checks for their work. Review references are under `REFERENCE_BOARD/Embermere/`. Reference images, HUD-free game captures and Windows player frames are different kinds of evidence. Only in-engine captures are used for the comparison views. The shoulder offset, field of view and wharf angle changed between versions.

The revised models are generated in Unity from the following sources. The visible assets changed while collision shapes and distant variants remain separate. No changes to the Unity scene, project settings, packages or archive are required.

| Source under `Assets/Hollow/` | Changes and review |
|---|---|
| Figures.cs, Traveler.cs, Embermere.cs | Rebuilt traveller, keeper and guardian with additional anatomy, hair, fabric, antlers and layered garments. Reviewed feet on slopes, scarf movement, hood clearance, character portraits and return framing. |
| Hamlet.cs, Market.cs, Settlements.cs, Votive.cs | Steeper slate roofs, dormers, tower, timberwork, window glass, lanterns, stonework, planting, flower and beacon. Rechecked the beacon and town lighting after updating the plinth. |
| Harbour.cs, Crossing.cs | Joint basket carry, fish, dock fittings, fishing hulls, curved sail and ferry. Adjusted worker spacing, tunic clearance and collision. Iven’s dialogue allows for the ferry’s travel time. |
| Valley.cs, Bankwork.cs, MillTurn.cs, Journey.cs | Regraded the town, introduced stone and timber crossings, shoreline rock, mill wheel and a bending eastern approach. Rechecked the sampled routes and camera positions. |
| Woodland.cs, Resources/WoodlandLeaves.shader | Revised trunks, crowns, ground cover and travel sight lines. Cleared the obstructing pine at Honeybirch. |
| Surface.cs, Resources/Fell.shader, Resources/Carpentry.shader, Resources/Surfaces/ | 31 imported 2K maps across 16 surfaces, including wool, leather, linen and metal. Checked normal imports, surface breakup and boot contact. Texture sources and artists are listed in Docs/Embermere-Sources.md. |
| Atmosphere.cs, Weather.cs, Resources/HighSky.shader, Resources/Mere.shader, Resources/Torrent.shader, Resources/Inversion.shader | Revised sunlight, sky, water, wave response and mountain mist. Corrected fog drawing across nearby roofs, hard rain silhouettes, rain impacts and the far-shore reflection seam. |

## Test record

An isolated Unity project used the same scene and game sources, with the Assistant package omitted to avoid a second editor bridge. Test drivers stay outside FantasyGame. The live project was separately checked over Unity MCP.

- Captured 19 views at 1920 × 1080 across nine travel stops, including close views, a storm and two midnight locations. The controller reported ground contact at all 19 positions. Most inspection views used a repositioned camera.
- Sampled six routes every metre against terrain or bridge height. No samples below −0.4 m or rise/run above 1.05. These are route samples, not exhaustive collision tests.
- The short movement check travelled 9.64 m and finished grounded. The scripted quest accepted the hunt, resolved the encounter, lit the beacon, returned to Iven, finished and restarted. It used position jumps and direct method calls. The return check put Iven inside the viewport.
- The Windows x64 build was tested with `-batchmode -force-d3d11 -embermere-smoke` for movement, weather, pause, resume, travel, night and camera output. The dry and wet player frames were compared with the editor.

## Frame timing

90 frames each in a stationary view after arriving, on an NVIDIA GeForce RTX 3080 using Direct3D 11. Times are Unity unscaled frame intervals in milliseconds in the isolated editor, including the reflection camera when active. These short samples exclude startup, travel and image encoding. They do not establish minimum hardware requirements or sustained player performance.

| View | Median | 95th percentile | Longest |
|---|---:|---:|---:|
| South Pass | 14.80 | 17.08 | 18.61 |
| Fishers’ Wharf | 10.72 | 11.66 | 12.28 |
| Wharf at midnight | 10.63 | 11.52 | 12.47 |
| Bell Lane | 12.87 | 17.95 | 18.88 |
| Hushwood | 8.78 | 9.97 | 10.46 |

## Open art and gameplay issues

The result is a more detailed playable environment. The approved art remains the target. Faces, hands, the guardian’s glowing forms, posed workers, distant tree silhouettes and repeated architecture are the clearest remaining differences. The ferry has no visible pilot. Cloth, lighting, reflections and mist use approximations. Some decorative objects have no physical collision. The one-use flower can still be gathered at full health. A continuous manual tour, a full day and night cycle in real time, controller hardware and lower-end systems remain unverified.

For comparison in the game use the number row. Try 1 at the pass, 2 at the docks, 3 in town, 5 in Hushwood, 7 at Honeybirch and 9 at the mill. Use N to compare night with day and R to check rain.
