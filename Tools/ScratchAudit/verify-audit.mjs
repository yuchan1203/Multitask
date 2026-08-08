#!/usr/bin/env node

import fs from "node:fs";
import path from "node:path";

const reportPath = path.resolve(process.argv[2] ?? "Docs/SourceAudit/Generated/audit-summary.json");

function assert(condition, message) {
  if (!condition) {
    throw new Error(message);
  }
}

if (!fs.existsSync(reportPath)) {
  throw new Error(`Audit report not found: ${reportPath}`);
}

const audit = JSON.parse(fs.readFileSync(reportPath, "utf8"));
const project = audit.project;
const totals = project.totals;

assert(audit.schemaVersion === 1, `Unsupported schema version: ${audit.schemaVersion}`);
assert(audit.integrity.projectJson?.sha256?.length === 64, "Project JSON SHA-256 is missing or invalid.");

if (audit.integrity.sb3) {
  assert(audit.integrity.sb3.projectJsonExactMatch === true, "SB3 project.json differs from the unpacked project.json.");
  assert(audit.integrity.sb3.entries === audit.integrity.sb3.mediaEntries + 1, "SB3 entry counts are inconsistent.");
}

if (audit.integrity.html) {
  assert(audit.integrity.html.turboWarpPackagerMarker === true, "HTML is missing the TurboWarp Packager marker.");
  assert(audit.integrity.html.embeddedProjectLoaderMarker === true, "HTML is missing the embedded project loader marker.");
}

assert(totals.missingAssets === 0, `Missing referenced assets: ${totals.missingAssets}`);
assert(totals.orphanAssets === 0, `Unreferenced source media: ${totals.orphanAssets}`);
assert(project.targetSummaries.length === totals.targets, "Target total does not match targetSummaries.");
assert(project.scriptRows.length === totals.topScripts, "Top-level script total does not match scripts.csv data.");
assert(project.assetRows.length === totals.costumes + totals.sounds, "Costume and sound totals do not match assets.csv data.");
assert(new Set(project.assetRows.map((asset) => asset.file)).size === totals.uniqueAssetReferences, "Unique asset count is inconsistent.");

const opcodeTotal = Object.values(project.opcodeCounts).reduce((sum, count) => sum + count, 0);
const categoryTotal = Object.values(project.categoryCounts).reduce((sum, count) => sum + count, 0);
assert(opcodeTotal === totals.blocks, `Opcode total ${opcodeTotal} does not match block total ${totals.blocks}.`);
assert(categoryTotal === totals.blocks, `Category total ${categoryTotal} does not match block total ${totals.blocks}.`);
assert(project.broadcastRows.every((row) => row.name !== "(dynamic/unknown)"), "A broadcast name could not be resolved statically.");

console.log(`[scratch-audit] Verification passed: ${reportPath}`);
console.log(`[scratch-audit] ${totals.targets} targets, ${totals.blocks} blocks, ${totals.uniqueAssetReferences} unique media files`);
