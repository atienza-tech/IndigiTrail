# T'boli Area 2 — Installation and Builder Guide

## What the builder creates

The builder creates one `TboliArea2_Gameplay` root containing:

- objective, progress, prompt, and information-board UI;
- T'boli quest, observation, and information managers;
- 12 generated Dialogue Editor conversations with callbacks connected;
- four NPC functional parents: Weaver, Community Worker, Community Elder,
  and Community Leader;
- three important-location observations;
- three material collectibles;
- three cultural-object observations;
- five interleaved dialogue/information-board sequences;
- the automatic Adventurer reflection after the third cultural object; and
- a completion board and cinematic return platform for the Home Hub.

Long dialogue is split into short, separate nodes. The builder creates simple
placeholder primitives and does not alter terrain, paths, vegetation, houses,
lighting, or finished art.

## Requirements

The open scene must already contain:

- Unity 6 and the project's URP setup;
- TextMesh Pro Essential Resources;
- Starter Assets Third Person Controller;
- Dialogue Editor and its `ConversationManager` prefab;
- the shared `IInteractable`, `PlayerInteractor`, `InteractionPromptUI`, and
  `ObjectiveManager` scripts;
- a Third Person player; and
- an enabled camera tagged `MainCamera`.

If the project has `MouseLookController`, the builder detects it. Camera look,
movement, interaction, and locomotion animation are paused during dialogue,
observation, and information panels, then restored afterward.

## Install and build

1. Extract the ZIP into the Unity project root and merge its `Assets` folder.
2. Open Unity and wait until the Console compiles with no red errors.
3. Open the Week 13–15 T'boli Area 2 scene.
4. Open `Tools > IndigiTrail > Week 13-15 > Tboli Area 2 Builder`.
5. Enter the exact Home Hub scene filename without `.unity`.
6. Click `BUILD COMPLETE TBOLI AREA 2` and save the scene.

The builder will not overwrite an existing `TboliArea2_Gameplay` root. For an
intentional rebuild, first commit or back up the scene, move finished models
outside that generated root, delete only the root, and run the builder again.

## Visual replacement and colliders

Each movable gameplay object follows this pattern:

```text
FunctionalParent
├── Visual_REPLACE_ME
│   └── Placeholder_DELETE_THIS_CHILD
└── ObservationCameraRig_KEEP (observation objects only)
```

For each object:

1. Delete only `Placeholder_DELETE_THIS_CHILD`.
2. Put the final model under `Visual_REPLACE_ME`.
3. Adjust the model's local Position, Rotation, and Scale.
4. Move the functional parent onto the map so its model, trigger, quest logic,
   and camera rig remain together.
5. Resize the parent collider if the final model is much larger or smaller.

NPC, material, and observation colliders use `Is Trigger`, preventing
invisible walls. Keep Physics `Queries Hit Triggers` enabled. The return
platform collider is solid because the player must stand on it.

Some imported models contain colliders of their own. Disable or remove those
colliders under `Visual_REPLACE_ME`; otherwise the model can still block the
player even though the functional parent correctly uses a trigger.

For an observation, adjust `FocusPoint`, `CameraStartPoint`, and, when present,
`CameraEndPoint` inside `ObservationCameraRig_KEEP` after installing the final
model. For a material, `collectibleVisual` already references
`Visual_REPLACE_ME`, so only the model disappears after collection.

For the platform, replace only the placeholder under
`TboliExitSystem_MOVE_THIS > TravelPlatform > Visual_REPLACE_ME`. Move the
whole exit system and adjust `PlatformCameraPoint_KEEP` to frame it.

## Default aligned staging layout

The starting coordinates are deliberately easy to locate:

| Quest object | Position |
|---|---:|
| Weaver | `(0, 0, 0)` |
| Important locations | `(-6, 0, 18)`, `(0, 0, 18)`, `(6, 0, 18)` |
| Community Worker | `(0, 0, 36)` |
| Materials | `(-6, 0, 48)`, `(0, 0, 48)`, `(6, 0, 48)` |
| Community Elder | `(0, 0, 66)` |
| Cultural objects | `(-6, 0, 78)`, `(0, 0, 78)`, `(6, 0, 78)` |
| Community Leader | `(0, 0, 96)` |
| Home Hub return platform | `(0, 0, -18)` |

You can freely move these parents; progression depends on quest states, not
world coordinates.

## Full gameplay test checklist

Start from the beginning because this package does not save runtime progress.

1. Talk to the Weaver and test both response points.
2. Observe all three important locations. Confirm each board appears and the
   progress reaches `3/3`.
3. Talk to the Community Worker, then collect all three materials.
4. Return to the Worker. Confirm this order: dialogue, Economic Activities
   board, dialogue, Material Culture board, final dialogue.
5. Talk to the Community Elder. Confirm this order: dialogue, Social Life
   board, dialogue, Religious Life board, final dialogue.
6. Observe Abaca Fiber, T'nalak Weaving, and Arts and Crafts. Confirm the
   progress reaches `3/3` and the Adventurer reflection starts once.
7. Talk to the Community Leader. Confirm the Political Structure board opens
   between the two dialogue sections.
8. Return to the Weaver and complete both response points.
9. Confirm the return platform rises, the seven-category completion board
   appears, and the objective becomes `Return to Home Hub`.
10. Interact with the platform and confirm the Home Hub scene loads.

## Script location

All scripts are under `Assets/Scripts/Week13-15/Tboli/`. Runtime files are
separated into `Information`, `Observation`, and `Exit`; the builder and
conversation factory are in `Editor`, so they are excluded from WebGL builds.
