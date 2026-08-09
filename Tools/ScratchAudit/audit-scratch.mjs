#!/usr/bin/env node

import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import zlib from "node:zlib";

const MEDIA_EXTENSIONS = new Set([".svg", ".png", ".jpg", ".jpeg", ".webp", ".wav", ".mp3"]);

function fail(message) {
  console.error(`[scratch-audit] ${message}`);
  process.exit(1);
}

function parseArguments(argv) {
  const values = new Map();
  for (let index = 0; index < argv.length; index += 1) {
    const argument = argv[index];
    if (!argument.startsWith("--")) {
      fail(`Unexpected argument: ${argument}`);
    }
    const key = argument.slice(2);
    const value = argv[index + 1];
    if (!value || value.startsWith("--")) {
      fail(`Missing value for --${key}`);
    }
    values.set(key, value);
    index += 1;
  }

  const sourceDir = values.get("source-dir");
  const outputDir = values.get("output-dir");
  if (!sourceDir || !outputDir) {
    fail(
      "Usage: node audit-scratch.mjs --source-dir <directory containing project.json> " +
        "--sb3 <project.sb3> --html <packaged.html> --output-dir <directory>",
    );
  }

  return {
    sourceDir: path.resolve(sourceDir),
    outputDir: path.resolve(outputDir),
    sb3Path: values.has("sb3") ? path.resolve(values.get("sb3")) : null,
    htmlPath: values.has("html") ? path.resolve(values.get("html")) : null,
  };
}

function sha256Buffer(buffer) {
  return crypto.createHash("sha256").update(buffer).digest("hex");
}

function sha256File(filePath) {
  return sha256Buffer(fs.readFileSync(filePath));
}

function normalizePath(filePath) {
  return filePath.replaceAll("\\", "/");
}

function listFilesRecursive(rootDirectory) {
  if (!fs.existsSync(rootDirectory)) {
    fail(`Source directory not found: ${rootDirectory}`);
  }

  const files = [];
  const pending = [rootDirectory];
  while (pending.length > 0) {
    const current = pending.pop();
    for (const entry of fs.readdirSync(current, { withFileTypes: true })) {
      const fullPath = path.join(current, entry.name);
      if (entry.isDirectory()) {
        pending.push(fullPath);
      } else if (entry.isFile()) {
        files.push(fullPath);
      }
    }
  }
  return files.sort();
}

function findProjectJson(sourceDirectory) {
  const direct = path.join(sourceDirectory, "project.json");
  if (fs.existsSync(direct)) {
    return direct;
  }

  const matches = listFilesRecursive(sourceDirectory).filter((filePath) => path.basename(filePath) === "project.json");
  if (matches.length === 0) {
    fail(`project.json not found in ${sourceDirectory}`);
  }
  if (matches.length > 1) {
    fail(`Multiple project.json files found in ${sourceDirectory}: ${matches.map(normalizePath).join(", ")}`);
  }
  return matches[0];
}

function csvCell(value) {
  const text = value === null || value === undefined ? "" : String(value);
  return /[",\r\n]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
}

function toCsv(headers, rows) {
  return [
    headers.map(csvCell).join(","),
    ...rows.map((row) => headers.map((header) => csvCell(row[header])).join(",")),
  ].join("\n") + "\n";
}

function markdownDocument(lines) {
  while (lines.at(-1) === "") {
    lines.pop();
  }
  return lines.join("\n") + "\n";
}

function findEndOfCentralDirectory(archive) {
  const minimumOffset = Math.max(0, archive.length - 65_557);
  for (let offset = archive.length - 22; offset >= minimumOffset; offset -= 1) {
    if (archive.readUInt32LE(offset) === 0x06054b50) {
      return offset;
    }
  }
  fail("The SB3 file is not a readable ZIP archive (end record not found). ");
}

function readZipArchive(filePath) {
  const archive = fs.readFileSync(filePath);
  const endOffset = findEndOfCentralDirectory(archive);
  const totalEntries = archive.readUInt16LE(endOffset + 10);
  const centralDirectoryOffset = archive.readUInt32LE(endOffset + 16);
  const entries = [];
  let offset = centralDirectoryOffset;

  for (let index = 0; index < totalEntries; index += 1) {
    if (archive.readUInt32LE(offset) !== 0x02014b50) {
      fail(`Invalid SB3 central directory entry at index ${index}.`);
    }
    const compressionMethod = archive.readUInt16LE(offset + 10);
    const compressedSize = archive.readUInt32LE(offset + 20);
    const uncompressedSize = archive.readUInt32LE(offset + 24);
    const fileNameLength = archive.readUInt16LE(offset + 28);
    const extraLength = archive.readUInt16LE(offset + 30);
    const commentLength = archive.readUInt16LE(offset + 32);
    const localHeaderOffset = archive.readUInt32LE(offset + 42);
    const fileName = archive.subarray(offset + 46, offset + 46 + fileNameLength).toString("utf8");
    entries.push({
      fileName,
      compressionMethod,
      compressedSize,
      uncompressedSize,
      localHeaderOffset,
    });
    offset += 46 + fileNameLength + extraLength + commentLength;
  }

  function extract(entry) {
    const localOffset = entry.localHeaderOffset;
    if (archive.readUInt32LE(localOffset) !== 0x04034b50) {
      fail(`Invalid local ZIP header for ${entry.fileName}.`);
    }
    const fileNameLength = archive.readUInt16LE(localOffset + 26);
    const extraLength = archive.readUInt16LE(localOffset + 28);
    const dataOffset = localOffset + 30 + fileNameLength + extraLength;
    const compressed = archive.subarray(dataOffset, dataOffset + entry.compressedSize);
    if (entry.compressionMethod === 0) {
      return Buffer.from(compressed);
    }
    if (entry.compressionMethod === 8) {
      return zlib.inflateRawSync(compressed);
    }
    fail(`Unsupported ZIP compression method ${entry.compressionMethod} for ${entry.fileName}.`);
  }

  return { archive, entries, extract };
}

function addCount(map, key, amount = 1) {
  if (key === null || key === undefined || key === "") {
    return;
  }
  map.set(key, (map.get(key) ?? 0) + amount);
}

function sortedCountObject(map) {
  return Object.fromEntries(
    [...map.entries()].sort((left, right) => right[1] - left[1] || String(left[0]).localeCompare(String(right[0]))),
  );
}

function getField(block, fieldName) {
  return block?.fields?.[fieldName]?.[0] ?? null;
}

function getInputBlockIds(input) {
  if (!Array.isArray(input)) {
    return [];
  }
  const ids = [];
  for (const value of input.slice(1)) {
    if (typeof value === "string") {
      ids.push(value);
    }
  }
  return ids;
}

function resolveBroadcastName(target, block, broadcastById) {
  const direct = getField(block, "BROADCAST_OPTION");
  if (direct) {
    return direct;
  }
  const input = block?.inputs?.BROADCAST_INPUT;
  if (!Array.isArray(input)) {
    return "(dynamic/unknown)";
  }
  for (const value of input.slice(1)) {
    if (typeof value === "string") {
      const menuBlock = target.blocks?.[value];
      const menuValue = getField(menuBlock, "BROADCAST_OPTION");
      if (menuValue) {
        return menuValue;
      }
    } else if (Array.isArray(value) && value[0] === 11) {
      return value[1] ?? broadcastById.get(value[2]) ?? "(dynamic/unknown)";
    }
  }
  return "(dynamic/unknown)";
}

function describeHat(target, block, broadcastById) {
  switch (block.opcode) {
    case "event_whenflagclicked":
      return "green flag";
    case "event_whenbroadcastreceived":
      return `broadcast: ${resolveBroadcastName(target, block, broadcastById)}`;
    case "event_whenbackdropswitchesto":
      return `backdrop: ${getField(block, "BACKDROP") ?? "(unknown)"}`;
    case "event_whenkeypressed":
      return `key: ${getField(block, "KEY_OPTION") ?? "(unknown)"}`;
    case "control_start_as_clone":
      return "clone start";
    case "procedures_definition": {
      const prototypeId = getInputBlockIds(block.inputs?.custom_block)[0];
      const prototype = prototypeId ? target.blocks?.[prototypeId] : null;
      return `procedure: ${prototype?.mutation?.proccode ?? "(unknown)"}`;
    }
    default:
      return block.opcode;
  }
}

function countReachableBlocks(target, rootId) {
  const visited = new Set();
  const visit = (blockId) => {
    if (!blockId || visited.has(blockId)) {
      return;
    }
    const block = target.blocks?.[blockId];
    if (!block) {
      return;
    }
    visited.add(blockId);
    visit(block.next);
    for (const input of Object.values(block.inputs ?? {})) {
      for (const inputBlockId of getInputBlockIds(input)) {
        visit(inputBlockId);
      }
    }
  };
  visit(rootId);
  return visited.size;
}

function classifyTarget(targetName, isStage) {
  if (isStage) return "stage";
  if (targetName.startsWith("게임//")) return "gameplay";
  if (targetName.startsWith("게임도감//")) return "catalog";
  if (targetName.startsWith("숫자표시//")) return "hud";
  if (targetName.startsWith("안필요//")) return "legacy-candidate";
  return "shared-ui-or-system";
}

function getMinigameFamily(targetName) {
  const match = /^게임\/\/(.+?)(?:\s+\d+)?$/.exec(targetName);
  if (!match || match[1] === "실패표시") {
    return null;
  }
  return match[1];
}

function makeRiskLabels(targetSummary) {
  const risks = [];
  if (targetSummary.cloneCreates > 0 || targetSummary.cloneStarts > 0) risks.push("clone/pooling");
  if (targetSummary.touchingObject > 0) risks.push("object collision");
  if (targetSummary.touchingColor > 0) risks.push("pixel/color collision");
  if (targetSummary.mouseInputs > 0) risks.push("mouse input");
  if (targetSummary.keyboardInputs > 0) risks.push("keyboard input");
  if (targetSummary.penBlocks > 0) risks.push("pen rendering");
  if (targetSummary.musicBlocks > 0) risks.push("music extension");
  if (targetSummary.graphicEffects > 0) risks.push("graphic effects");
  if (targetSummary.blocks >= 150) risks.push("large script set");
  return risks;
}

function analyzeProject(project, sourceDir, sb3MediaEntries = []) {
  const stage = project.targets.find((target) => target.isStage);
  if (!stage) {
    fail("project.json does not contain a Scratch stage target.");
  }
  const broadcastById = new Map(Object.entries(stage.broadcasts ?? {}));
  const opcodeCounts = new Map();
  const categoryCounts = new Map();
  const assetRows = [];
  const scriptRows = [];
  const targetSummaries = [];
  const broadcastSenders = new Map();
  const broadcastReceivers = new Map();
  const keyUsage = new Map();
  const touchTargetUsage = new Map();
  const referencedAssets = new Set();
  const diskMediaFiles = listFilesRecursive(sourceDir)
    .filter((filePath) => MEDIA_EXTENSIONS.has(path.extname(filePath).toLowerCase()));
  const diskMediaByName = new Map();
  for (const filePath of diskMediaFiles) {
    const fileName = path.basename(filePath);
    if (!diskMediaByName.has(fileName)) {
      diskMediaByName.set(fileName, { bytes: fs.statSync(filePath).size, path: filePath });
    }
  }
  const archiveMediaByName = new Map();
  for (const entry of sb3MediaEntries) {
    if (entry.fileName.endsWith("/")) continue;
    const fileName = path.basename(entry.fileName);
    if (MEDIA_EXTENSIONS.has(path.extname(fileName).toLowerCase())) {
      archiveMediaByName.set(fileName, { bytes: entry.uncompressedSize, path: entry.fileName });
    }
  }
  const mediaByName = archiveMediaByName.size > 0 ? archiveMediaByName : diskMediaByName;

  let totalBlocks = 0;
  let totalVariables = 0;
  let totalLists = 0;
  let totalComments = 0;
  let totalCostumes = 0;
  let totalSounds = 0;

  for (const target of project.targets) {
    const blocks = target.blocks ?? {};
    const blockEntries = Object.entries(blocks);
    const localOpcodeCounts = new Map();
    const sent = new Set();
    const received = new Set();
    const keys = new Set();
    const touchTargets = new Set();
    const procedures = [];
    let cloneCreates = 0;
    let cloneStarts = 0;
    let touchingObject = 0;
    let touchingColor = 0;
    let mouseInputs = 0;
    let keyboardInputs = 0;
    let penBlocks = 0;
    let musicBlocks = 0;
    let graphicEffects = 0;

    for (const [blockId, block] of blockEntries) {
      addCount(opcodeCounts, block.opcode);
      addCount(localOpcodeCounts, block.opcode);
      addCount(categoryCounts, block.opcode.includes("_") ? block.opcode.split("_")[0] : "other");
      if (block.opcode === "event_broadcast" || block.opcode === "event_broadcastandwait") {
        const name = resolveBroadcastName(target, block, broadcastById);
        sent.add(name);
        if (!broadcastSenders.has(name)) broadcastSenders.set(name, new Set());
        broadcastSenders.get(name).add(target.name);
      }
      if (block.opcode === "event_whenbroadcastreceived") {
        const name = resolveBroadcastName(target, block, broadcastById);
        received.add(name);
        if (!broadcastReceivers.has(name)) broadcastReceivers.set(name, new Set());
        broadcastReceivers.get(name).add(target.name);
      }
      if (block.opcode === "event_whenkeypressed" || block.opcode === "sensing_keyoptions") {
        const key = getField(block, "KEY_OPTION");
        if (key) {
          keys.add(key);
          addCount(keyUsage, key);
        }
      }
      if (block.opcode === "sensing_touchingobjectmenu") {
        const touchTarget = getField(block, "TOUCHINGOBJECTMENU");
        if (touchTarget) {
          touchTargets.add(touchTarget);
          addCount(touchTargetUsage, touchTarget);
        }
      }
      if (block.opcode === "control_create_clone_of") cloneCreates += 1;
      if (block.opcode === "control_start_as_clone") cloneStarts += 1;
      if (block.opcode === "sensing_touchingobject") touchingObject += 1;
      if (block.opcode === "sensing_touchingcolor" || block.opcode === "sensing_coloristouchingcolor") touchingColor += 1;
      if (["sensing_mousedown", "sensing_mousex", "sensing_mousey"].includes(block.opcode)) mouseInputs += 1;
      if (block.opcode === "sensing_keypressed" || block.opcode === "event_whenkeypressed") keyboardInputs += 1;
      if (block.opcode.startsWith("pen_")) penBlocks += 1;
      if (block.opcode.startsWith("music_")) musicBlocks += 1;
      if (block.opcode === "looks_seteffectto" || block.opcode === "looks_changeeffectby") graphicEffects += 1;
      if (block.opcode === "procedures_prototype") {
        procedures.push({
          name: block.mutation?.proccode ?? "(unknown)",
          warp: block.mutation?.warp === true || block.mutation?.warp === "true",
        });
      }
      if (block.topLevel && block.parent === null) {
        scriptRows.push({
          target: target.name,
          targetType: classifyTarget(target.name, target.isStage),
          rootBlockId: blockId,
          hatOpcode: block.opcode,
          trigger: describeHat(target, block, broadcastById),
          reachableBlocks: countReachableBlocks(target, blockId),
          x: block.x ?? "",
          y: block.y ?? "",
        });
      }
    }

    for (const costume of target.costumes ?? []) {
      referencedAssets.add(costume.md5ext);
      assetRows.push({
        target: target.name,
        kind: "costume",
        name: costume.name,
        file: costume.md5ext,
        dataFormat: costume.dataFormat,
        bytes: mediaByName.get(costume.md5ext)?.bytes ?? "",
        rotationCenterX: costume.rotationCenterX ?? "",
        rotationCenterY: costume.rotationCenterY ?? "",
        bitmapResolution: costume.bitmapResolution ?? "",
        sampleRate: "",
        sampleCount: "",
      });
    }
    for (const sound of target.sounds ?? []) {
      referencedAssets.add(sound.md5ext);
      assetRows.push({
        target: target.name,
        kind: "sound",
        name: sound.name,
        file: sound.md5ext,
        dataFormat: sound.dataFormat,
        bytes: mediaByName.get(sound.md5ext)?.bytes ?? "",
        rotationCenterX: "",
        rotationCenterY: "",
        bitmapResolution: "",
        sampleRate: sound.rate ?? "",
        sampleCount: sound.sampleCount ?? "",
      });
    }

    const topScripts = blockEntries.filter(([, block]) => block.topLevel && block.parent === null).length;
    const summary = {
      name: target.name,
      type: classifyTarget(target.name, target.isStage),
      isStage: target.isStage,
      blocks: blockEntries.length,
      topScripts,
      variables: Object.keys(target.variables ?? {}).length,
      cloudVariables: Object.values(target.variables ?? {}).filter((value) => value[2] === true).length,
      lists: Object.keys(target.lists ?? {}).length,
      costumes: (target.costumes ?? []).length,
      sounds: (target.sounds ?? []).length,
      comments: Object.keys(target.comments ?? {}).length,
      cloneCreates,
      cloneStarts,
      touchingObject,
      touchingColor,
      mouseInputs,
      keyboardInputs,
      penBlocks,
      musicBlocks,
      graphicEffects,
      sentBroadcasts: [...sent].sort(),
      receivedBroadcasts: [...received].sort(),
      keys: [...keys].sort(),
      touchTargets: [...touchTargets].sort(),
      procedures: procedures.sort((left, right) => left.name.localeCompare(right.name)),
      opcodeCounts: sortedCountObject(localOpcodeCounts),
    };
    summary.risks = makeRiskLabels(summary);
    targetSummaries.push(summary);

    totalBlocks += blockEntries.length;
    totalVariables += summary.variables;
    totalLists += summary.lists;
    totalComments += summary.comments;
    totalCostumes += summary.costumes;
    totalSounds += summary.sounds;
  }

  const sourceMediaFiles = [...mediaByName.keys()].sort();
  const missingAssets = [...referencedAssets].filter((asset) => !mediaByName.has(asset)).sort();
  const orphanAssets = sourceMediaFiles.filter((asset) => !referencedAssets.has(asset));

  const broadcastNames = new Set([
    ...Object.values(stage.broadcasts ?? {}),
    ...broadcastSenders.keys(),
    ...broadcastReceivers.keys(),
  ]);
  const broadcastRows = [...broadcastNames]
    .sort()
    .map((name) => ({
      name,
      senders: [...(broadcastSenders.get(name) ?? [])].sort(),
      receivers: [...(broadcastReceivers.get(name) ?? [])].sort(),
    }));

  const minigameFamilies = new Map();
  for (const target of targetSummaries) {
    const family = getMinigameFamily(target.name);
    if (!family) continue;
    if (!minigameFamilies.has(family)) {
      minigameFamilies.set(family, {
        family,
        targets: [],
        blocks: 0,
        topScripts: 0,
        costumes: 0,
        sounds: 0,
        risks: new Set(),
        keys: new Set(),
        broadcasts: new Set(),
      });
    }
    const item = minigameFamilies.get(family);
    item.targets.push(target.name);
    item.blocks += target.blocks;
    item.topScripts += target.topScripts;
    item.costumes += target.costumes;
    item.sounds += target.sounds;
    target.risks.forEach((risk) => item.risks.add(risk));
    target.keys.forEach((key) => item.keys.add(key));
    [...target.sentBroadcasts, ...target.receivedBroadcasts].forEach((broadcast) => item.broadcasts.add(broadcast));
  }

  const familyRows = [...minigameFamilies.values()]
    .map((family) => ({
      ...family,
      targets: family.targets.sort(),
      risks: [...family.risks].sort(),
      keys: [...family.keys].sort(),
      broadcasts: [...family.broadcasts].sort(),
    }))
    .sort((left, right) => left.family.localeCompare(right.family));

  return {
    meta: project.meta ?? {},
    extensions: project.extensions ?? [],
    stage: {
      name: stage.name,
      backdrops: (stage.costumes ?? []).map((costume) => costume.name),
      sounds: (stage.sounds ?? []).map((sound) => sound.name),
      variables: Object.values(stage.variables ?? {}).map(([name, value, cloud]) => ({ name, initialValue: value, cloud: cloud === true })),
      lists: Object.values(stage.lists ?? {}).map(([name, values]) => ({ name, length: Array.isArray(values) ? values.length : 0, initialValues: values })),
      broadcasts: Object.values(stage.broadcasts ?? {}),
    },
    totals: {
      targets: project.targets.length,
      sprites: project.targets.filter((target) => !target.isStage).length,
      blocks: totalBlocks,
      topScripts: scriptRows.length,
      variables: totalVariables,
      lists: totalLists,
      comments: totalComments,
      costumes: totalCostumes,
      sounds: totalSounds,
      monitors: (project.monitors ?? []).length,
      uniqueAssetReferences: referencedAssets.size,
      sourceMediaFiles: sourceMediaFiles.length,
      missingAssets: missingAssets.length,
      orphanAssets: orphanAssets.length,
    },
    opcodeCounts: sortedCountObject(opcodeCounts),
    categoryCounts: sortedCountObject(categoryCounts),
    targetSummaries,
    broadcastRows,
    keyUsage: sortedCountObject(keyUsage),
    touchTargetUsage: sortedCountObject(touchTargetUsage),
    minigameFamilies: familyRows,
    assetRows,
    scriptRows: scriptRows.sort((left, right) => left.target.localeCompare(right.target) || left.y - right.y || left.x - right.x),
    sourceMediaFiles,
    missingAssets,
    orphanAssets,
  };
}

function buildSummaryMarkdown(audit) {
  const totals = audit.project.totals;
  return `# Scratch source audit

This report is generated by \`Tools/ScratchAudit/audit-scratch.mjs\`. Do not edit it manually.

## Integrity

| Check | Result |
|---|---:|
| Unpacked project JSON SHA-256 | \`${audit.integrity.projectJson.sha256}\` |
| SB3 SHA-256 | ${audit.integrity.sb3 ? `\`${audit.integrity.sb3.sha256}\`` : "not supplied"} |
| SB3 internal JSON matches unpacked JSON | ${audit.integrity.sb3 ? (audit.integrity.sb3.projectJsonExactMatch ? "yes" : "**no**") : "not checked"} |
| Packaged HTML SHA-256 | ${audit.integrity.html ? `\`${audit.integrity.html.sha256}\`` : "not supplied"} |
| Missing referenced assets | ${totals.missingAssets} |
| Unreferenced media files | ${totals.orphanAssets} |

## Project scale

| Metric | Count |
|---|---:|
| Stage + sprites | ${totals.targets} (${totals.sprites} sprites) |
| Blocks | ${totals.blocks} |
| Top-level scripts | ${totals.topScripts} |
| Variables / lists | ${totals.variables} / ${totals.lists} |
| Broadcast messages | ${audit.project.stage.broadcasts.length} |
| Costumes / sounds | ${totals.costumes} / ${totals.sounds} |
| Unique referenced media | ${totals.uniqueAssetReferences} |
| Monitors | ${totals.monitors} |

## Runtime features that affect the Unity remake

- Scratch extensions: ${audit.project.extensions.length ? audit.project.extensions.map((value) => `\`${value}\``).join(", ") : "none"}
- Input keys: ${Object.keys(audit.project.keyUsage).map((value) => `\`${value}\``).join(", ")}
- Clone creation blocks: ${audit.project.opcodeCounts.control_create_clone_of ?? 0}
- Broadcast receiver scripts: ${audit.project.opcodeCounts.event_whenbroadcastreceived ?? 0}
- Object-touch reporters: ${audit.project.opcodeCounts.sensing_touchingobject ?? 0}
- Color/pixel-touch reporters: ${(audit.project.opcodeCounts.sensing_touchingcolor ?? 0) + (audit.project.opcodeCounts.sensing_coloristouchingcolor ?? 0)}
- Graphic-effect changes: ${(audit.project.opcodeCounts.looks_seteffectto ?? 0) + (audit.project.opcodeCounts.looks_changeeffectby ?? 0)}

## Generated files

- \`audit-summary.json\`: machine-readable complete audit
- \`targets.md\`: target-by-target implementation surface
- \`broadcasts.md\`: Scratch broadcast dependency map
- \`variables-and-lists.md\`: initial session data
- \`porting-matrix.md\`: minigame family and risk matrix
- \`assets.csv\`: costume and sound import manifest
- \`opcode-usage.csv\`: Scratch feature usage counts
- \`scripts.csv\`: top-level script entry points
`;
}

function buildTargetsMarkdown(project) {
  const lines = [
    "# Target inventory",
    "",
    "Generated from the Scratch project. Counts describe the source, not completed Unity work.",
    "",
    "| Target | Role | Blocks | Scripts | Costumes | Sounds | Variables | Lists | Risks |",
    "|---|---|---:|---:|---:|---:|---:|---:|---|",
  ];
  for (const target of project.targetSummaries) {
    lines.push(
      `| ${target.name} | ${target.type} | ${target.blocks} | ${target.topScripts} | ${target.costumes} | ${target.sounds} | ${target.variables} | ${target.lists} | ${target.risks.join(", ") || "-"} |`,
    );
  }
  lines.push("", "## Per-target dependencies", "");
  for (const target of project.targetSummaries) {
    lines.push(
      `### ${target.name.trimEnd()}`,
      "",
      `- Sends: ${target.sentBroadcasts.join(", ") || "none"}`,
      `- Receives: ${target.receivedBroadcasts.join(", ") || "none"}`,
      `- Keys: ${target.keys.join(", ") || "none"}`,
      `- Touch targets: ${target.touchTargets.join(", ") || "none"}`,
      `- Custom blocks: ${target.procedures.map((procedure) => `${procedure.name}${procedure.warp ? " (warp)" : ""}`).join(", ") || "none"}`,
      "",
    );
  }
  return markdownDocument(lines);
}

function buildBroadcastsMarkdown(project) {
  const lines = [
    "# Broadcast dependency map",
    "",
    "Scratch broadcasts will become typed events or explicit session transitions in Unity.",
    "",
    "| Broadcast | Senders | Receivers |",
    "|---|---|---|",
  ];
  for (const row of project.broadcastRows) {
    lines.push(`| ${row.name} | ${row.senders.join(", ") || "not statically found"} | ${row.receivers.join(", ") || "none"} |`);
  }
  return markdownDocument(lines);
}

function formatInitialValue(value) {
  if (Array.isArray(value)) return JSON.stringify(value);
  if (typeof value === "string") return `\`${value.replaceAll("`", "\\`")}\``;
  return `\`${JSON.stringify(value)}\``;
}

function buildVariablesMarkdown(project) {
  const lines = [
    "# Variables and lists",
    "",
    "## Stage variables",
    "",
    "| Variable | Initial value | Cloud |",
    "|---|---|---|",
  ];
  for (const variable of project.stage.variables) {
    lines.push(`| ${variable.name} | ${formatInitialValue(variable.initialValue)} | ${variable.cloud ? "yes" : "no"} |`);
  }
  lines.push("", "## Stage lists", "", "| List | Items | Initial values |", "|---|---:|---|");
  for (const list of project.stage.lists) {
    lines.push(`| ${list.name} | ${list.length} | ${formatInitialValue(list.initialValues)} |`);
  }
  lines.push("", "## Backdrops", "", ...project.stage.backdrops.map((name, index) => `${index + 1}. ${name}`));
  return markdownDocument(lines);
}

function buildPortingMatrixMarkdown(project) {
  const lines = [
    "# Minigame porting matrix",
    "",
    "This is a static-analysis starting point. Runtime behavior still has to be checked against the packaged HTML.",
    "",
    "| Family | Scratch targets | Blocks | Scripts | Art | Audio | Inputs | Main risks |",
    "|---|---|---:|---:|---:|---:|---|---|",
  ];
  for (const family of project.minigameFamilies) {
    lines.push(
      `| ${family.family} | ${family.targets.join(", ")} | ${family.blocks} | ${family.topScripts} | ${family.costumes} | ${family.sounds} | ${family.keys.join(", ") || "mouse/implicit"} | ${family.risks.join(", ") || "basic"} |`,
    );
  }
  lines.push(
    "",
    "## Recommended implementation waves",
    "",
    "1. Vertical slice: 피하기 + 클릭",
    "2. Movement/collision: 칸피하기, 칸피하기XY, 날기, 점프",
    "3. Projectile/target: 쏘기, 받기, 양궁",
    "4. Precision/control: 균형, 들어가기",
    "5. Shared failure display, guide overlays, catalog, and number HUD",
    "",
  );
  return markdownDocument(lines);
}

function writeAuditFiles(outputDir, audit) {
  fs.mkdirSync(outputDir, { recursive: true });
  const project = audit.project;
  fs.writeFileSync(path.join(outputDir, "audit-summary.json"), JSON.stringify(audit, null, 2) + "\n");
  fs.writeFileSync(path.join(outputDir, "README.md"), buildSummaryMarkdown(audit));
  fs.writeFileSync(path.join(outputDir, "targets.md"), buildTargetsMarkdown(project));
  fs.writeFileSync(path.join(outputDir, "broadcasts.md"), buildBroadcastsMarkdown(project));
  fs.writeFileSync(path.join(outputDir, "variables-and-lists.md"), buildVariablesMarkdown(project));
  fs.writeFileSync(path.join(outputDir, "porting-matrix.md"), buildPortingMatrixMarkdown(project));
  fs.writeFileSync(
    path.join(outputDir, "assets.csv"),
    toCsv(
      ["target", "kind", "name", "file", "dataFormat", "bytes", "rotationCenterX", "rotationCenterY", "bitmapResolution", "sampleRate", "sampleCount"],
      project.assetRows,
    ),
  );
  fs.writeFileSync(
    path.join(outputDir, "opcode-usage.csv"),
    toCsv(
      ["opcode", "count"],
      Object.entries(project.opcodeCounts).map(([opcode, count]) => ({ opcode, count })),
    ),
  );
  fs.writeFileSync(
    path.join(outputDir, "scripts.csv"),
    toCsv(["target", "targetType", "rootBlockId", "hatOpcode", "trigger", "reachableBlocks", "x", "y"], project.scriptRows),
  );
}

const argumentsValue = parseArguments(process.argv.slice(2));
const projectJsonPath = findProjectJson(argumentsValue.sourceDir);

const projectJsonBuffer = fs.readFileSync(projectJsonPath);
let project;
try {
  project = JSON.parse(projectJsonBuffer.toString("utf8"));
} catch (error) {
  fail(`project.json is not valid JSON: ${error.message}`);
}

const integrity = {
  projectJson: {
    path: normalizePath(projectJsonPath),
    bytes: projectJsonBuffer.length,
    sha256: sha256Buffer(projectJsonBuffer),
  },
  sb3: null,
  html: null,
};

let sb3MediaEntries = [];

if (argumentsValue.sb3Path) {
  if (!fs.existsSync(argumentsValue.sb3Path)) fail(`SB3 file not found: ${argumentsValue.sb3Path}`);
  const zip = readZipArchive(argumentsValue.sb3Path);
  const projectEntry = zip.entries.find((entry) => entry.fileName === "project.json");
  if (!projectEntry) fail("SB3 does not contain project.json.");
  const archivedProjectJson = zip.extract(projectEntry);
  integrity.sb3 = {
    path: normalizePath(argumentsValue.sb3Path),
    bytes: zip.archive.length,
    sha256: sha256Buffer(zip.archive),
    entries: zip.entries.length,
    mediaEntries: zip.entries.filter((entry) => entry.fileName !== "project.json" && !entry.fileName.endsWith("/")).length,
    projectJsonBytes: archivedProjectJson.length,
    projectJsonSha256: sha256Buffer(archivedProjectJson),
    projectJsonExactMatch: archivedProjectJson.equals(projectJsonBuffer),
  };
  sb3MediaEntries = zip.entries.filter((entry) => entry.fileName !== "project.json" && !entry.fileName.endsWith("/"));
}

if (argumentsValue.htmlPath) {
  if (!fs.existsSync(argumentsValue.htmlPath)) fail(`HTML file not found: ${argumentsValue.htmlPath}`);
  const htmlBuffer = fs.readFileSync(argumentsValue.htmlPath);
  const htmlText = htmlBuffer.toString("utf8");
  integrity.html = {
    path: normalizePath(argumentsValue.htmlPath),
    bytes: htmlBuffer.length,
    sha256: sha256Buffer(htmlBuffer),
    turboWarpPackagerMarker: htmlText.includes("Created with https://packager.turbowarp.org/"),
    embeddedProjectLoaderMarker: htmlText.includes("getProjectData"),
  };
}

const audit = {
  schemaVersion: 1,
  integrity,
  project: analyzeProject(project, argumentsValue.sourceDir, sb3MediaEntries),
};

writeAuditFiles(argumentsValue.outputDir, audit);
console.log(`[scratch-audit] Wrote audit to ${argumentsValue.outputDir}`);
console.log(`[scratch-audit] ${audit.project.totals.blocks} blocks, ${audit.project.totals.targets} targets, ${audit.project.totals.missingAssets} missing assets`);
