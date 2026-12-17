# Embermere • The Last Lantern

A playable third-person prototype set around the Great Lake. A lantern keeper has lost the light that guides the last ferry home. Follow the brass lamps along the west shore and bring back the Thornhart's stolen flame.

## Start playing

For the Windows build, extract the whole folder and start **Embermere.exe**. Keep the data folder, DLLs and Mono runtime beside the executable.

In Unity 6000.5.8f1, preserve any unsaved edits in your current scene before switching. Open **Assets/Scenes/Embermere.unity** as the only scene and press Play. Click inside the Game view for mouse control. The playable region appears at runtime. The editor scene contains the camera with the bootstrap component, light and volume. Start a build with this scene explicitly selected if rebuilding. The repository's default build scene is still SampleScene.

## Explore the fishing town

Start on the pass at dawn. Press **M** and click **Herons’ Cut**, where two timber quays face each other across a canal. For the quickest look at the shops, open the map again and click **Bell Lane**, turn around and walk back toward the pass. The blacksmith and meat house face each other across Bell Lane. Look up for the trade signs.

Walk through any open doorway. The camera moves in and the location label changes. The rooms include twelve businesses, 34 homes and the watermill. Seven residents use short routes that cross their own thresholds. Leave space on one side when someone is passing. Three dockhands work by the lake during daylight.

Each day runs from 06:00 to 18:00 over **30 minutes of play**. Night takes another **30 minutes**. Pausing freezes the clock. Rain lasts 1–4 minutes and dry stretches last 2–8 minutes. **R** switches the weather and starts a fresh interval. Accepting the hunt brings rain and lighting the beacon clears it. The automatic cycle continues after either event. Try stepping indoors to hear the rain soften.

## Tour the Great Lake

Press **M** while exploring to pause and open the north-up map. The turquoise diamond marks your position. Hover over a name for distance, elevation and a local clue. Click a name or gold marker to travel and resume play. In the crowded harbour, click the name for the most precise choice. Press **M** again or **Esc** to leave the map without moving.

Scroll over the part of the map you want to magnify. Drag empty space to pan. The plus and minus buttons zoom around the centre. Click the zoom readout or press **Home** to fit the whole valley again. The number keys no longer teleport you.

Finish dialogue before traveling. A jump on the map clears your current fight and leaves the quest at its current stage. Press **N** to fade between morning and midnight.

| Destination | What to look for |
|---|---|
| South Pass | Walk downhill toward the market and the bell tower. |
| Fishers’ Wharf | Follow the planks past the crew. Look north at the skiffs and mountains. |
| Bell Lane | Meet Iven by the square. Look left toward the fountain and market stalls. |
| Thornwater | Find the guardian beyond the lamp posts after accepting the hunt. |
| Hushwood | Cross the narrow bridge in the mist. |
| High Beacon | Walk into the arch and restore the flame. |
| Honeybirch | Look through the trees across the lake. |
| The Crown | Look down the valley from the snowline. |
| Mill crossing | Cross the southern river between the hills. |
| Herons’ Cut | Follow the boardwalk past the moored skiffs and lamp-lit houses. |

## Wildlife and encounters

- **Honeybirch** overlooks the lake. A red fox and a woodland deer forage close to the trail. They flee if you get too close.
- **Hushwood** has wild boar east of the bridge. Cross to the west for a Briar warden among the firs.
- **Mill crossing** has Drowned sentries on the river roads. Follow the long bridge east and continue past the far bank.
- **The Crown** looks downhill toward a mountain ibex, a snow hare and a Rime giant. Turn around and climb the snowy trail to meet a snow wolf.

Boar and ibex defend themselves when struck. Wolves, wardens, sentries and giants can pursue on sight. Deer, foxes and hares cannot be targeted. Use **Tab** to focus on a nearby opponent or defensive animal. Release focus with **Tab**. Watch the ring and **Evade!** cue. Jump as the attack lands or leave its reach. An early hit can interrupt the first windup.

Defeated creatures stay gone from their sites until you restart the quest or relaunch. Leaving a fight can restore surviving enemies to full health. The village is a refuge.

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move and look | WASD and mouse | Left and right sticks |
| Sprint | Hold Shift | Hold left trigger or press left stick |
| Jump | Space | South button |
| Interact and advance dialogue | E | West button |
| Attack | Hold left mouse | Hold right trigger |
| Toggle focus on a nearby target | Tab | Right stick press |
| Open or close map | M | — |
| Map travel | Click a name or marker | — |
| Map zoom and pan | Scroll and drag | — |
| Camera distance | Mouse wheel | — |
| Swap shoulder | Q | Left bumper |
| Toggle rain or hints | R or H | D-pad up or down |
| Return to trail | B | Select |
| Pause or dismiss dialogue | Esc | Start |
| Restart from pause | Enter | North button |
| Quit from pause | F10 | — |

The prompts use keyboard labels. Gamepad bindings are implemented but have not been playtested on a physical controller.

## Walkthrough

1. Head downhill from the South Pass. Talk to Iven, the keeper in the russet coat with a lantern. Advance both lines to start the hunt. Rain moves in.
2. Follow the lanterns past the bell tower. The quest marker can point to the next stretch of the west road while the distance shows the direct range to the destination. A blue-green starbloom beside the tower restores health once per run. Deep water or leaving the playable valley returns you to the trail.
3. Approach the antlered Thornhart. Focus and hold attack within about three metres. The violet circle marks an incoming pulse. Jump just before it lands, or sprint out of the ring. Its guard weakens between pulses. If you fall, the encounter resets and you return to the village.
4. Follow the bending road around the lake. Interact with the unlit glass beacon at the north arch. Watch the light return, the rain clear and the ferry cross.
5. Follow the west shore back, or press B to return to the village. Return to Iven and finish his dialogue to earn the Brass Sun, a glowing companion. You can keep exploring or restart from the pause menu.

## Scope

The 3.6 × 4.5 km boundary includes water, steep ground and high peaks. The fishing skiffs and the quest ferry are scenery. The ferry’s crossing begins when the arch relights. The dock crew goes off shift after dark when you look away and move clear. Deep water returns you to the trail. Shops are furnished spaces to visit. Trading, crafting, swimming, sailing and disk saves are outside this build. Large rocks have barriers. Small gravel and some decorative props can still be walked over. The knight, villagers and wildlife are generated at runtime. Animals use articulated meshes and procedural motion. Coat transitions and foot placement on steep or uneven terrain can still look artificial. Faces, hand poses and cloth motion still need refinement.

Allow time for the world to generate on startup. The entire terrain loads at once. Detailed trees, near-ground cover and collision around tree trunks follow the player. Reflections require a second camera. Lower-end GPUs and controllers remain untested.
