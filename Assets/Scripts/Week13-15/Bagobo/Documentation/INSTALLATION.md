# Bagobo Area 1 — Installation and Builder Guide

## What the builder creates

The builder generates one root named `BagoboArea1_Gameplay` containing:

- objective, progress, prompt, and information-board UI;
- Bagobo quest, observation, and information managers;
- 11 Dialogue Editor conversations with their callbacks already connected;
- five NPC functional parents;
- one landscape observation point;
- three farming-material collectibles;
- three cultural-object observation points;
- the Social Life, Religious Life, Economic Activities, and Traditional
  Political Structure dialogue/information sequences;
- an Area 1 completion board; and
- a cinematic exit platform that loads the T'boli scene.

Long NPC speeches are generated as short, separate dialogue nodes so the
player advances through them one readable line at a time.

The builder creates gameplay logic and simple placeholder primitives. It does
not modify or generate the terrain, paths, vegetation, houses, lighting, or
finished art assets.

## Required project content

Before running the builder, the project must already contain:

- Unity 6 with the project's URP configuration;
- TextMesh Pro Essential Resources;
- Starter Assets Third Person Controller;
- the supplied Dialogue Editor plugin and its `ConversationManager` prefab;
- the project's reusable `IInteractable`, `PlayerInteractor`,
  `InteractionPromptUI`, and `ObjectiveManager` scripts;
- a Third Person player in the open scene; and
- an enabled camera tagged `MainCamera`.

The package intentionally does not include duplicate copies of those shared
systems or of Dialogue Editor.

If the scene uses the project's `MouseLookController`, the builder detects it
automatically. The quest manager disables it while a dialogue, observation, or
information board is active, then restores the normal hold-right-mouse-to-look
behavior afterward.

## Install and build

1. Close Unity before copying files if it is currently importing assets.
2. Extract the ZIP into the Unity project root. Merge the included `Assets`
   folder with the project's existing `Assets` folder.
3. Reopen Unity and wait until the Console finishes compiling with no red
   errors.
4. Open the Week 13–15 Bagobo scene.
5. Select `Tools > IndigiTrail > Week 13-15 > Bagobo Area 1 Builder`.
6. In `T'boli Scene Name`, enter the exact name of the Area 2 scene, without
   `.unity`.
7. Click `BUILD COMPLETE BAGOBO AREA 1`.
8. Save the scene.

The builder refuses to overwrite an existing `BagoboArea1_Gameplay` root.
This protects models, positions, UI edits, and Inspector changes already made
after a build. To perform an intentional clean rebuild, first save a backup or
commit, then manually delete only that generated root and run the builder
again.

An earlier generated scene must be rebuilt to receive the shorter dialogue
nodes, aligned staging positions, and new trigger-collider settings. These
values are stored in the generated scene objects and cannot be changed merely
by replacing the C# files. Move any final art models outside the old generated
root before deleting it.

## Generated hierarchy and visual replacement

The movable objects are placed inside:

- `NPCs_MOVE_THESE`
- `QuestObjects_MOVE_THESE`
- `BagoboExitSystem_MOVE_THIS`

Each movable functional object follows this pattern:

```text
FunctionalParent
├── Visual_REPLACE_ME
│   └── Placeholder_DELETE_THIS_CHILD
└── ObservationCameraRig_KEEP (observation objects only)
```

Use this exact workflow:

1. Select `Placeholder_DELETE_THIS_CHILD` and delete it.
2. Drag the finished NPC or prop model under `Visual_REPLACE_ME`.
3. Use the model's local Transform to align it with the functional parent.
4. Move and rotate the **functional parent** to place the complete object on
   the map. Its collider, interaction, visual, and camera rig then move
   together.
5. Resize the collider on the functional parent when the final model is much
   larger or smaller than the placeholder.

NPC, collectible, and observation colliders are non-blocking triggers. This
prevents the invisible collision walls caused by oversized placeholder
colliders. Keep `Queries Hit Triggers` enabled in Unity's Physics settings,
which is Unity's default. The travel platform collider is intentionally solid.

For an observation object, expand `ObservationCameraRig_KEEP` and adjust
`FocusPoint`, `CameraStartPoint`, and (when present) `CameraEndPoint` after the
real model is installed. These points are children of the functional parent,
so they follow it when the parent is moved.

For a farming material, the `collectibleVisual` reference points to
`Visual_REPLACE_ME`. This makes the replacement model disappear after it is
collected while leaving the functional parent and script intact.

For the exit, replace only the placeholder inside:

`BagoboExitSystem_MOVE_THIS > TravelPlatform > Visual_REPLACE_ME`

Move `BagoboExitSystem_MOVE_THIS` as a unit. Keep
`PlatformCameraPoint_KEEP` and adjust its position/rotation to frame the final
platform model.

## Default placement order

The generated objects use a clean staging layout along the positive Z axis.
The five NPCs, landscape point, and exit platform share `X = 0`. Each group of
three quest objects forms an evenly spaced row at `X = -6, 0, 6`, making every
functional object easy to locate before it is moved onto the terrain.

Move them to match the actual map while keeping the quest order:

1. Bagobo Community Member
2. Landscape observation point
3. Farmer and three farming materials
4. Craftsperson and three cultural objects
5. Community Elder
6. Community Leader
7. Exit platform

The quest system uses states, not world coordinates, so objects may be moved
anywhere in the scene without changing their scripts.

## Area 2 scene setup

The exit platform loads the scene name stored in `BagoboTravelPlatform`.
After building:

1. Select `BagoboArea1_Gameplay > BagoboExitSystem_MOVE_THIS > TravelPlatform`.
2. Confirm that `Destination Scene` exactly matches the T'boli scene filename.
3. Add/enable that T'boli scene in Unity's Build Profile Scene List.

## Full gameplay test checklist

Start from the beginning each time because runtime quest progress is not saved
by this package.

1. Talk to the Bagobo Community Member and choose any response at both choice
   points.
2. Observe the landscape. Confirm that the camera completes its observation,
   the Land and People board opens, and the camera returns only after Close is
   clicked.
3. Talk to the Farmer.
4. Collect all three farming materials and confirm the counter reaches `3/3`.
5. Return to the Farmer. Confirm the order: dialogue, Economic Activities
   board, follow-up dialogue.
6. Talk to the Craftsperson.
7. Observe all three cultural objects and confirm each information board and
   the `3/3` counter.
8. Return to the Craftsperson.
9. Talk to the Community Elder. Confirm the order: dialogue, Social Life
   board, dialogue, Religious Life board, final dialogue.
10. Talk to the Community Leader. Confirm the order: dialogue, Traditional
    Political Structure board, final dialogue.
11. Confirm that the completion platform rises, the completion board opens,
    and the objective becomes `Continue the Journey`.
12. Interact with the platform and confirm that the T'boli scene loads.

## Generated code location

All new scripts are organized under:

`Assets/Scripts/Week13-15/Bagobo/`

Runtime code is separated into `Information`, `Observation`, and `Exit`, while
the builder and automatic Dialogue Editor conversation generator are inside
the `Editor` folder so they are excluded from WebGL builds.
