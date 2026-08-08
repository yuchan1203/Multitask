# Scratch audit tool

This repository keeps the large Scratch source files outside the Unity `Assets` directory. The audit tool verifies those files and regenerates a deterministic source inventory for the remake.

## Requirements

- Node.js 18 or newer
- The unpacked SB3 directory containing `project.json` and its media files

## Current workspace command

Run this from the Unity project root:

```powershell
node Tools/ScratchAudit/audit-scratch.mjs `
  --source-dir "C:\Users\USER\Desktop\임시 multitask 자료\Multitask Classic - json" `
  --sb3 "C:\Users\USER\Desktop\임시 multitask 자료\Multitask Classic - sb3.sb3" `
  --html "C:\Users\USER\Desktop\임시 multitask 자료\Multitask Classic - html.html" `
  --output-dir "Docs\SourceAudit\Generated"
```

The command exits with an error when required files are missing or the SB3 archive is malformed. Review `Docs/SourceAudit/Generated/README.md` after every source replacement.

Verify the generated report's internal consistency:

```powershell
node Tools/ScratchAudit/verify-audit.mjs
```

## Generated outputs

- `audit-summary.json`: machine-readable source and integrity report
- `README.md`: scale and integrity summary
- `targets.md`: target-level dependencies and technical risks
- `broadcasts.md`: sender/receiver map
- `variables-and-lists.md`: source session data
- `porting-matrix.md`: minigame implementation groups
- `assets.csv`: import manifest with Scratch costume pivots
- `opcode-usage.csv`: feature usage counts
- `scripts.csv`: top-level script entry points

Generated output may be overwritten by rerunning the tool. Hand-written remake decisions belong in `Docs/SourceAudit`, outside `Generated`.
