<!-- rts/docs/art/models/earth_fire_v2/README.md: the 31 Earth and Fire models delivered on 14 Dec 2026 (revision 2), what was put where, the checks run on them, and what the PC session still has to do in Unity. -->
# Earth and Fire models, revision 2 (14 Dec 2026)

Delivered by the developer as `RTSGame-Earth-Fire-V2.zip` (built against `94231cb`). 31 static low-poly models: every Earth and Fire unit and building in `rts/data/units/earth` and `rts/data/units/fire` (29 data IDs), plus the Uprooted state of each HQ (`earth.titan.uprooted`, `fire.caldera.uprooted`), named as the Skai HQ is (`skai.great_aerie.uprooted`).

## What is in the repository

| Path | Contents |
|---|---|
| `rts/src/Game/Assets/Resources/Models/earth.*.fbx`, `fire.*.fbx` | The 31 FBX files (2.7 MB in total). No `.meta` files: Unity creates them on import. `ModelLibrary` loads a model by its data ID, so no code or data names these files. |
| `Earth-Roster.jpg`, `Fire-Roster.jpg` | Orthographic preview sheets. Framing differs per model, so the sheets do not show relative size in play. |
| `inventory.csv` | Vertices, triangles and normalised width, depth and height per model. |
| `Earth-Fire.blend` | The editable Blender scene, one mesh per model, palette packed in. |
| `Source/build.py`, `Source/studio.py`, `Source/Strata.png` | The Blender 4.3 generator, the studio setup and the shared 256 x 128 palette. `blender -b -noaudio --python-exit-code 1 -P Source/build.py` rebuilds the assets (add `-- --studio` for the preview renders). |

Left out of the repository because they are duplicates or can be regenerated: the per-model GLB copies, the per-model preview PNGs and the Fire comparison sheet.

## Checks run in the cloud session

- **IDs:** the 29 file names match the 29 unit files of the two factions exactly; none is missing and none is extra apart from the two Uprooted HQ states.
- **No overwrite:** no Earth or Fire model existed before; no Skai or Water file was touched.
- **Format:** all 31 files carry the binary FBX header.
- **Normalisation rule** (`rts/docs/art/models/unity/README.md`: longest footprint side 1.0, footprint centred on the origin, lowest point at 0): checked on the delivery's GLB copy of each model by reading the position bounds, all 31 within 0.001. One mesh and one material each. The FBX files themselves were not opened (no Blender in the cloud session); the delivery states they were re-imported in Blender 4.3.2 with the same result.
- **Art brief** (`rts/docs/art/CONCEPT_BRIEF.md`): Earth matches the decided colours (pale cream stone, lapis plates, sapphire prisms, amber energy, hexagon build). Fire matches the brief's one line (obsidian black, ember orange, jagged, top-heavy); the brief has no approved Fire concept round, so these models are the first Fire art.

## For the PC session (Unity)

Not done and not checkable from the cloud session:

1. Open the project so Unity imports the 31 files and writes their `.meta` files, then run **RTS > Apply Model Import Settings**. It walks the whole Models folder, so review what it changes on the existing Skai and Water models before committing.
2. In the import log, check each new model reads one material, the 256 x 128 palette, longest side 1.0 and lowest point 0 (the menu reports "OFF" otherwise).
3. In a skirmish with Earth and Fire: the Rooted and Uprooted HQ swap, wall and gate spacing, unit facing (+Z), terrain contact, selection rings, and whether the two factions can be told apart from their team in a mirror match.
4. These are static models: no bones, clips, effects or team-colour masks. Units will slide without a walk cycle until they are rigged. The amber and magma colours are painted into the palette; a glow needs a shader pass.
