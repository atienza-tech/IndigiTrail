# Tagbanua Week 10–11 — Installation, Builder, and Repair Guide

## Included gameplay

This package implements the complete **Threads of the Community** story from
the supplied Week 10–11 gameplay document:

1. Through the Forest Trail
2. The Farmer's Request
3. The Unexpected Request
4. The Unfinished Basket
5. Knowledge in Everyday Objects
6. Stories and Traditions
7. Guiding the Community
8. Final Quest — Threads of the Community

The generated scene hierarchy includes:

- the full quest state manager and exact objective order;
- objective, progress, interaction-prompt, and information-board UI;
- two automatic arrival triggers;
- seven configured NPC functional parents;
- one forest-overlook observation;
- three farming-tool collectibles;
- three cultural-object observations;
- four dialogue/information-board sequences;
- fifteen generated Dialogue Editor conversations;
- unfinished and completed basket visual containers;
- a completion board and Home Hub return platform; and
- a one-click generated-reference repair tool.

The builder creates placeholder primitives only. It does not change terrain,
lighting, vegetation, trails, settlements, finished models, or existing art.

## Project requirements

The open Unity scene must already contain:

- Unity 6 and the project's URP setup;
- TextMesh Pro Essential Resources;
- Starter Assets Third Person Controller;
- Dialogue Editor and its `ConversationManager` prefab;
- shared `IInteractable`, `PlayerInteractor`, `InteractionPromptUI`, and
  `ObjectiveManager` scripts;
- a Third Person player; and
- an enabled camera tagged `MainCamera`.

The scripts are compatible with the existing `MouseLookController` convention
used by the T'boli package. Player movement, camera look, interaction, and
locomotion animation are paused during dialogue, observation, and information
panels, then restored afterward.

## Import and build

1. Back up or commit the Unity project.
2. Extract this ZIP into the Unity project root and merge the included
   `Assets` folder.
3. Keep every included `.meta` file. The stable script GUIDs allow Unity to
   reconnect components after a re-import.
4. Open Unity and wait for compilation to finish with no red Console errors.
5. Open the Week 10–11 Tagbanua scene.
6. Open
   `Tools > IndigiTrail > Week 10-11 > Tagbanua Week 10-11 Builder`.
7. Enter the exact Home Hub scene filename without `.unity`.
8. Click **BUILD COMPLETE TAGBANUA WEEK 10-11** and save the scene.

The builder will not overwrite an existing `TagbanuaWeek10_11_Gameplay`
root. For an intentional rebuild, first back up the scene and move finished art
that must be preserved outside that generated root. Delete only that generated
root, then run the builder again.

## Generated staging positions

The objects are initially arranged in quest order so they are easy to find.
Move the functional parents to the correct places on the finished map.

| Generated object | Initial position |
| --- | ---: |
| Settlement arrival trigger | `(0, 1.5, 8)` |
| Craftsperson | `(0, 0, 12)` |
| Basket display | `(3, 0, 12)` |
| Forest overlook | `(0, 0, 28)` |
| Farmer | `(0, 0, 42)` |
| Farming tools | `(-6, 0, 54)`, `(0, 0, 54)`, `(6, 0, 54)` |
| Community Member | `(0, 0, 66)` |
| Settlement delivery trigger | `(0, 1.5, 76)` |
| Resident | `(0, 0, 82)` |
| Community Elder | `(0, 0, 96)` |
| Cultural objects | `(-6, 0, 108)`, `(0, 0, 108)`, `(6, 0, 108)` |
| Keeper of Traditions | `(0, 0, 124)` |
| Community Leader | `(0, 0, 140)` |
| Home Hub return platform | `(0, 0, -18)` |

Quest progression depends on states, not coordinates. Moving an entire
functional parent preserves its trigger, interaction script, visual container,
and observation camera rig.

## Replacing placeholder visuals

Most generated objects follow this structure:

```text
FunctionalParent
├── Visual_REPLACE_ME
│   └── Placeholder_DELETE_THIS_CHILD
└── ObservationCameraRig_KEEP  (observation objects only)
```

For each object:

1. Delete only `Placeholder_DELETE_THIS_CHILD`.
2. Place the final model under `Visual_REPLACE_ME`.
3. Adjust the model's local Position, Rotation, and Scale.
4. Move the functional parent to its final map position.
5. Resize the functional parent's trigger collider when necessary.

The basket uses two separate containers:

- `UnfinishedBasketVisual_REPLACE_ME`
- `CompletedBasketVisual_REPLACE_ME`

Replace the placeholder child inside both containers. The script swaps them at
the exact handoff between the final dialogue and the Tagbanua Craftsmanship
information board.

NPC, farming-tool, and observation colliders use `Is Trigger`, so they do not
become invisible walls. Imported models may contain their own colliders; remove
or disable blocking colliders under the visual container if needed. Keep
Physics **Queries Hit Triggers** enabled.

For observations, adjust `FocusPoint`, `CameraStartPoint`, and, for the forest
panorama, `CameraEndPoint` after placing final art. Keep those points under
`ObservationCameraRig_KEEP`.

Move each automatic trigger parent to the point where its objective should
update. Resize its `BoxCollider` to cover the trail or settlement entrance.

## Quest and information-board order

The generated flow is intentionally gated:

1. Enter the settlement arrival trigger.
2. Talk to the Craftsperson.
3. Follow the trail and observe the Forest Overlook — **Land and People**.
4. Only after the overlook is completed, find and talk to the Farmer near the
   fields.
5. Collect 3 Farming Tools. At `3/3`, **Economic Activities** opens
   automatically.
6. Return to the Farmer and receive the first Weaving Material.
7. Talk to the Community Member and receive Community Supplies.
8. Enter the settlement delivery trigger.
9. Give supplies to the Resident — dialogue, **Social Life**, dialogue.
10. Return to the Craftsperson and receive the Elder objective.
11. Talk to the Community Elder.
12. Observe 3 Cultural Objects — **Material Culture**, **Arts and Crafts**,
    and **Cultural Knowledge**.
13. Return to the Elder and receive the second Weaving Material.
14. Talk to the Keeper of Traditions — dialogue, **Religious Life**, dialogue.
15. Talk to the Community Leader — dialogue,
    **Traditional Political Structure**, dialogue.
16. Return to the Craftsperson — dialogue, completed-basket reveal,
    **Tagbanua Craftsmanship**, final dialogue.
17. Confirm the completion board and Home Hub platform appear.

Start a full test from the beginning because runtime quest progress is not
saved by this package.

## Quiz and results integration

The gameplay document ends with Pre-Test Results, Tagbanua Quiz Results, and
Overall Week Performance. Those systems are project-specific and were not
included in the supplied assets.

The builder therefore:

- completes the full in-world quest;
- shows the Week 10–11 completion board; and
- invokes `TagbanuaQuestManager > On Journey Completed`.

Connect that UnityEvent to the project's existing Tagbanua quiz/results
controller. To make the quiz appear before the completion platform:

1. Disable `Auto Reveal On Quest Completed` on
   `TagbanuaExitSystem_MOVE_THIS`.
2. Connect `TagbanuaQuestManager > On Journey Completed` to the quiz/results
   opener.
3. Connect the results screen's Continue button to
   `TagbanuaExitPlatformReveal.BeginReveal`.

## Repairing missing or `None` references

If generated fields are accidentally cleared:

1. Exit Play Mode.
2. Open the Tagbanua builder window.
3. Click **REPAIR GENERATED REFERENCES**.
4. Save the scene.

Use the same four steps after installing an updated package if Dialogue Editor
options appear but do not accept mouse clicks. The repair keeps the generated
quest objects and models; it only restores the UI input and scene references.

The repair reconnects:

- the active EventSystem and its Input System UI click actions;
- the Dialogue Editor canvas, Graphic Raycaster, and UI sorting order;
- the original Quest 1 Craftsperson directions, without overwriting customized
  dialogue text;
- manager, player, UI, prompt, camera, and information-panel references;
- NPC state requirements and conversations;
- Dialogue Editor completion callbacks;
- all information sequences;
- observation targets and camera points;
- farming-tool visual references;
- automatic state triggers;
- basket visuals and final sequence; and
- the completion platform references.

It never deletes scene objects or finished models.

Some `None` fields are intentional. For example, NPCs do not need a
Collectible Visual or Observation Target, and a state-based NPC may have an
empty Default Dialogue because its conversations are stored in State-Based
Dialogues. Do not fill optional fields unless that object uses the feature.

If the Inspector says **Missing (Mono Script)**, first re-import the complete
package with its `.meta` files and resolve all red compile errors. Then run the
repair tool. A missing script asset cannot be repaired only by dragging scene
objects into fields.

## WebGL and scene loading

Runtime scripts do not use editor-only APIs. All builder, conversation
generation, and repair code is inside the `Editor` folder and is excluded from
WebGL builds.

Add the exact Home Hub scene to Unity's Build Profile Scene List. If the scene
name differs, update `TagbanuaTravelPlatform > Destination Scene` before
building WebGL.
