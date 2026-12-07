# Player ninja — reviewed move-set assets

This package brings the current white-haired ninja art into the repository: a slender silhouette, consistent cloth shading, three katana attacks, directional hand seals, two ninjutsu, a disappearing dash and a rolling double jump. It contains **39 clips / 231 frame slots**, separate effect layers and nine Kuji projectile sprites.

The assets live in [`Assets/_Project/Art/Characters/Player/Redesign`](../../../Assets/_Project/Art/Characters/Player/Redesign). They are an additive art delivery. The live player prefab, controller, animation clips, hitboxes and input code still use their existing setup. In particular, this PR does not switch the live five-hit combo to three hits or install the proposed special skills.

## Review

Download the repository/LFS objects and open these self-contained HTML files locally; GitHub displays their source rather than running them.

| Review | HTML | GIF |
|---|---|---|
| Rolling double jump | [Interactive](Preview.html) | [Normal](DoubleJump_Preview.gif) / [Half speed](DoubleJump_Slow_Preview.gif) |
| One-knee jump, corrected falling colors | [Interactive](Jump_Preview.html) | [Normal](Jump_Preview.gif) |
| Vanish, stationary silhouette, reappear and brake | [Interactive](Dash_Preview.html) | [Normal](Dash_Preview.gif) |
| Gama and Kuji | [Interactive, switch skill](Ninjutsu_Preview.html) | [Gama](Gama_Preview.gif) / [Kuji](Kuji_Preview.gif) |
| Three-hit katana combo | [Interactive](Combo_Preview.html) | — |
| Hand seals | [Interactive](HandSeal_Preview.html) | — |
| Separate landing smoke | — | [Effect only](LandingSmoke_Preview.gif) |

Interactive previews support their own playback/scrubbing controls. Dash and ninjutsu previews can hide individual object layers. All images needed by each HTML preview are embedded.

## Included moves

| Group | Authored clips / objects |
|---|---|
| Idle | Breathing idle; inspect katana and sheath it |
| Movement | Run, jump start/rise/apex, fall, land, forward rolling double jump |
| Ledges | Hang and climb |
| Damage | Sheathed and drawn-sword hurt, ready poses, death |
| Katana | Draw, horizontal Attack1, rising Attack2, forward multi-slash Attack3, sheathe and return to idle; separate front/back slash effects |
| Hand seals | Enter, hold, one horizontal sealing gesture per direction tap, cancel/exit |
| Gama | Ground-palm cast, separate giant toad, summoning/despawning smoke and ground impact |
| Kuji | Eye-level draw, backward jumping slash; **5 curved vertical + 4 original horizontal cuts**, each a separate sprite |
| Dash | Depart, invisible interval, stationary fading silhouette, reappearance/brake and separate small foot smoke |
| Landing effect | Separate six-frame smoke, triggered by ground contact |

**Still pending:** the redesigned `LedgeGrab` catch transition. Earlier wind-slash, smoke-dash and radial-burst concepts have no current-style skill art in this delivery; their roster/bindings remain unresolved. `MoveSet_Status.json` records this explicitly.

## Import and integration

- Every asset and folder has deterministic Unity `.meta` data. Sheets are pre-sliced, Point filtered, uncompressed and have mipmaps disabled. Texture size limits accommodate the widest sheet without downscaling.
- Imported at **43 PPU** (the art suggests 52): the standing ninja is about 111 px tall, ≈ 2.6 units in game, a bit shorter than Kagemusha in phases 1–2 (≈ 2.9 units). Existing procedural player art remains at16PPU. The new imports are isolated and do not change global import defaults.
- Use each clip's dimensions and pivot from `Animations.json`; they vary. The rolling double jump uses128×160 cells/root(64,151), while ordinary movement uses128×144/root(64,135). Its16px upper padding preserves the same world-space boundary pose.
- `Animations.json` contains39 active clips and declares the logical Dash via `DashSequence.json`. Four superseded continuous-dash clips are omitted.
- `Combo123.json`, `HandSeal_State.json`, `Ninjutsu.json`, `JumpSequence.json`, `DashSequence.json` and `DoubleJumpSequence.json` describe proposed clip/event timing. They are **not** the live `Player_Ninja_Animations.json` schema consumed by `PlayerArtSetup`; do not feed this manifest into that builder without an adapter.
- The seal proposal uses **E** to enter/cancel and WASD/arrows to perform one gesture while stationary. Skill-specific direction sequences are not assigned. Gama and Kuji are the authored ninjutsu; earlier skill concepts remain separately labeled.
- Movement tracks and jump arcs are preview-only. Gameplay must own velocity, collision, valid dash destinations, jump count, input response, attack windows and damage. Spawn landing smoke on actual contact. Keep the dash silhouette fixed at departure and foot smoke fixed at braking contact.
- The full double-jump rotation is already drawn in its sprites; do not apply an extra renderer rotation.
- Individual PNGs under `frames/`, `effects/` and `projectiles/` allow independent composition. `DeliveryHashes.json` records their delivered pixels. A few repeated hang-loop slots were extracted directly from their authoritative sheet so every frame slot is present.

## Validation

From the repository root, with Pillow installed:

```sh
python3 Tools/ArtGen/package_player_moveset.py --check
```

The check verifies sheet/frame pixel equality, dimensions, exposure sums, deterministic import metadata, unique GUIDs within the package, delivered image hashes, the three attack clips, five vertical/four horizontal Kuji cuts, and local preview links. GIF timing, interactive playback and the final artwork were also reviewed during authoring.

Unity import and Play Mode have **not** been tested for this additive package. Gameplay integration remains a separate task.
