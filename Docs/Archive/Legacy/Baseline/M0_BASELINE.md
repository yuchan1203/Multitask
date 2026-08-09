# M0 source and repository baseline

Status: complete on 2026-08-09 (Asia/Seoul)

This baseline identifies the read-only Scratch source, the Unity starting point, and the pre-existing working-tree changes. It does not reset, stage, commit, or publish any existing file.

## Scratch source of record

The large source files remain outside the Unity `Assets` directory. The unpacked directory is used for analysis; the SB3 is the canonical archive; the packaged HTML is the executable reference.

| Source | Workspace path | Bytes | SHA-256 |
|---|---|---:|---|
| SB3 archive | `C:/Users/USER/Desktop/임시 multitask 자료/Multitask Classic - sb3.sb3` | 61,539,145 | `44c5caf8efad0f1226332417ece544df3d0869eccc46dc9cc2472ced11b9354e` |
| Unpacked project JSON | `C:/Users/USER/Desktop/임시 multitask 자료/Multitask Classic - json/project.json` | 1,256,958 | `32776006a9acb901a8a283f0d64ba706d233f3f368c47a2babf8c79ad2f1df2b` |
| TurboWarp packaged HTML | `C:/Users/USER/Desktop/임시 multitask 자료/Multitask Classic - html.html` | 80,704,941 | `db7c5279df9b926e9793b5a55ac0727aa0c12420590184a06f825d7d5a4cd9f5` |

Integrity results:

- The SB3 contains 345 file entries: one `project.json` and 344 media files.
- The SB3 internal `project.json` is byte-for-byte identical to the unpacked JSON.
- The unpacked directory contains all 344 referenced media files.
- Missing referenced media: 0.
- Unreferenced media in the unpacked directory: 0.
- The HTML contains the TurboWarp Packager and embedded-project loader markers.

Regenerate and verify these values with `Tools/ScratchAudit/audit-scratch.mjs`. Generated evidence is in `Docs/SourceAudit/Generated`.

## Unity starting point

| Item | Baseline |
|---|---|
| Unity project | `C:/Users/USER/Desktop/Unity/01. Unity_Project_Files/2d_multitask_scratch/2d_multitask_scratch` |
| Unity editor | `6000.3.15f1 (c1aa84e375f6)` |
| Render pipeline | URP 17.3.0, 2D renderer template |
| Input package | Input System 1.19.0 |
| Initial scene | `Assets/Scenes/SampleScene.unity` |
| Git branch | `main` |
| Baseline commit | `00414ed322ac4abfbfc9914f6d901afd3412dd5b` (`초기 체크인`) |
| Remote | `https://github.com/yuchan1203/2d_multitask_scratch.git` |
| Remote comparison | `main` and `origin/main` point to the same baseline commit |
| Upstream config | Local `main` has no upstream branch configured |

The Unity `Assets` directory contained only the default scene, input-actions asset, volume profile, and URP settings before M0/M1 work. No gameplay implementation was present.

## Pre-existing working-tree state

The following changes were present before M0/M1 edits and were intentionally preserved:

| State | Path | Baseline interpretation |
|---|---|---|
| modified | `2d_multitask_scratch.slnx` | Unity/IDE generated editor project reference removed |
| deleted | `Assets/Editor.meta` | Package-resolve helper cleaned up its own folder |
| deleted | `Assets/Editor/HubForceResolve.cs` | Initial helper is explicitly self-deleting after package resolution |
| deleted | `Assets/Editor/HubForceResolve.cs.meta` | Companion metadata for the self-deleting helper |
| modified | `Assets/Settings/UniversalRP.asset` | URP serialized asset version upgrade |
| modified | `ProjectSettings/EditorBuildSettings.asset` | App UI package config object added |
| modified | `ProjectSettings/ProjectSettings.asset` | Unity cloud project link and project identity populated; editor define added |
| modified | `ProjectSettings/ShaderGraphSettings.asset` | Serialized Shader Graph setting added |
| modified | `ProjectSettings/URPProjectSettings.asset` | URP material/settings version upgrade |
| untracked | `ProjectSettings/PackageManagerSettings.asset` | Unity package manager project settings |
| untracked | `ProjectSettings/Packages/` | Package-specific project settings |

These files are not part of the Scratch audit implementation. Do not revert or include them in a future commit without reviewing their diff and deciding the intended baseline explicitly.

## Default remake decisions

- Primary development target: Windows PC.
- Primary input: keyboard and mouse through Unity Input System.
- Rendering target: responsive presentation with four clearly separated play regions; do not hard-code gameplay to the browser viewport.
- Source policy: keep the SB3/JSON/HTML read-only and outside `Assets`.
- Fidelity policy: preserve game rules and identity, while allowing documented changes to responsiveness, input feel, collision forgiveness, information hierarchy, and accessibility.
- Decision policy: every intentional behavior change goes in `Docs/SourceAudit/REMAKE_PORT_SPEC.md` or a later decision log.
- Validation policy: static analysis is evidence for scope; only Play Mode and build execution can validate Unity gameplay.

## Repository hygiene

- The existing `.gitattributes` already routes common image and audio formats through Git LFS.
- Unity-generated `Library`, `Temp`, `Obj`, `Logs`, builds, and user settings are ignored.
- Browser audit artifacts under `output/` are ignored.
- The 61 MB SB3 and 80 MB HTML should not be duplicated into the Unity repository.

## Reproduction command

From the Unity project root:

```powershell
node Tools/ScratchAudit/audit-scratch.mjs `
  --source-dir "C:\Users\USER\Desktop\임시 multitask 자료\Multitask Classic - json" `
  --sb3 "C:\Users\USER\Desktop\임시 multitask 자료\Multitask Classic - sb3.sb3" `
  --html "C:\Users\USER\Desktop\임시 multitask 자료\Multitask Classic - html.html" `
  --output-dir "Docs\SourceAudit\Generated"
```
