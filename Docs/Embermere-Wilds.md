# Embermere · Wildlife and travel

Open **Assets/Scenes/Embermere.unity** on its own in Unity 6000.5.8f1. Runtime content appears in Play Mode. The project uses the existing URP 17.5.0, Input System 1.20 and Hollow surface assets. The scene, build settings and package files are unchanged. See [the player guide](Embermere.md).

## Ownership and integration

The director integrated the map, control flow, quest targeting, camera and validation. The ten roles contributed in stages. The paths below are relative to Assets/Hollow/.

| Area | Implementation |
| --- | --- |
| 3D modeling | FaunaModel.cs builds and caches the six articulated animal meshes and coat atlas. |
| Environment art | FoeModel.cs creates the three regional enemies from local materials. |
| Animation | BeastMotion.cs drives gait, grazing, anticipation and recovery. |
| Effects | WildSignal.cs shows a terrain-following attack radius. |
| Gameplay | Wilds.cs manages movement, target selection, retaliation, line of sight, damage, pooling and defeated sites. |
| Level design | WildSites.cs places 58 sites, with at most ten creatures active nearby. |
| Narrative | FieldNotes.cs supplies destination clues. |
| Materials review | Inspected Play Mode close-ups. Revised the bark and rock surfaces, coat resolution, gloss and joint colors. |
| Quest review | Checked continuity and targeting. Embermere.cs prevents an out-of-range lock from hitting a different animal. |
| QA review | Checked journeys, zoom, input and sight lines. Revised Atlas.cs label layout and Traveler.cs mountain arrival. |

Journey.cs names and orders destinations. Keep its order synchronized with Atlas.cs offsets and FieldNotes.cs. Relief.cs samples Valley.cs elevations, roads, forest cover and town lots once after world generation. Folio.cs draws the map and combat HUD. Embermere.cs pauses the clock and releases the cursor. CloseChart restores control and suppresses attacks until release. Travel resets unfinished combat. Defeated sites persist in memory until Restart or a new session. Map travel uses a keyboard and mouse.

## Checks

- In an isolated copy with the same scene and gameplay, virtual input opened and closed the map, paused time, scrolled in and out and panned by 52 × 40 screen pixels. Clicks on all ten destination labels ended grounded within a metre, map closed and time restored.
- All nine creature types spawned. Direct simulation exercised windup and damage for boar, ibex, wolf, warden, sentry and giant. Each was defeatable. A separate quest run positioned the player at each objective and used virtual interaction, focus and trigger inputs to reach Complete. This did not test walking the full route.
- The live editor confirmed zoomed Bell Lane travel, Honeybirch and Crown arrivals. A single simulated mouse strike reduced a full-health boar to 46/64 and its counterattack reduced the player to 87/100.
- Windows x64 build from the isolated copy, with Embermere selected explicitly. On an RTX 3080 the player passed -batchmode -force-d3d12 -embermere-smoke via PlayerCheck.cs, covering movement, rain, map travel, canal, wharf, night and mountain altitude. Bell Lane pre-bloom invalid pixels measured zero. The archive passed CRC verification and key binaries matched the player output.
- Final gameplay files matched the build sources. The live editor returned to Edit Mode, single clean scene. Logs in the development session are work/wild.log and work/Wild-Smoke.log.

## Limits

These are original procedural meshes. Fur, joint transitions, hoof contact and steep-slope motion still need refinement. The local steering system does not simulate distant migrations. Foliage can hide small animals or partially obscure warning rings. No physical controller or lower-spec GPU benchmark was run. The existing harbour lantern collision-mesh warning still appears during player startup. The harbour assigns a separate landing mesh in Harbour.cs. Full landing collision was not tested.
