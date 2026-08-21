async page => {
  const baseUrl = page.url();
  const consoleLines = [];
  const pageErrors = [];
  page.on("console", message => consoleLines.push(`[${message.type()}] ${message.text()}`));
  page.on("pageerror", error => pageErrors.push(String(error)));

  const canvas = page.locator("canvas").first();
  await canvas.waitFor({ state: "visible", timeout: 30000 });
  await page.waitForTimeout(2500);
  await page.screenshot({ path: "web-01-intro.png" });
  const beforeShift = await canvas.screenshot();

  await canvas.click({ position: { x: 8, y: 8 } });
  await page.keyboard.press("ShiftRight");
  await page.waitForTimeout(1000);
  const afterShift = await canvas.screenshot();
  await page.screenshot({ path: "web-02-after-shift-right.png" });
  if (beforeShift.equals(afterShift)) {
    throw new Error("ShiftRight did not change the rendered game screen.");
  }

  let report;
  page.on("console", message => {
    const text = message.text();
    const marker = "[Phase3ValidationReport]";
    const index = text.indexOf(marker);
    if (index >= 0) report = JSON.parse(text.substring(index + marker.length));
  });

  await page.goto(`${baseUrl}${baseUrl.includes("?") ? "&" : "?"}phase3-validation=1`, { waitUntil: "load" });
  await page.locator("canvas").first().waitFor({ state: "visible", timeout: 30000 });
  for (let attempt = 0; attempt < 120 && !report; attempt++) {
    await page.waitForTimeout(250);
  }
  if (!report) {
    throw new Error("Timed out waiting for the WebGL self-validation report.");
  }
  await page.screenshot({ path: "web-03-self-validation-result.png" });
  await page.evaluate(value => { window.__phase3ValidationReport = value; }, report);

  if (pageErrors.length > 0) {
    throw new Error(`WebGL page errors: ${pageErrors.join(" | ")}`);
  }
  const missingGlyphWarnings = consoleLines.filter(line => line.includes("was not found in the") || line.includes("Missing bundled TMP font"));
  if (missingGlyphWarnings.length > 0) {
    throw new Error(`WebGL font warnings: ${missingGlyphWarnings.join(" | ")}`);
  }
  if (!report.passed || report.errors.length > 0) {
    throw new Error(`WebGL self-validation failed: ${report.errors.join(" | ")}`);
  }

  return { report, consoleLines };
}
