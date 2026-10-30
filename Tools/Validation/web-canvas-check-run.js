async page => {
  const consoleLines = [];
  const pageErrors = [];
  let report;
  page.on("console", message => {
    const text = message.text();
    consoleLines.push(`[${message.type()}] ${text}`);
    const marker = "[WebCanvasCheckReport]";
    const index = text.indexOf(marker);
    if (index >= 0) {
      report = JSON.parse(text.substring(index + marker.length));
    }
  });
  page.on("pageerror", error => pageErrors.push(String(error)));

  await page.setViewportSize({ width: 1280, height: 800 });

  const canvas = page.locator("canvas").first();
  await canvas.waitFor({ state: "visible", timeout: 60000 });
  await page.waitForTimeout(2000);

  async function measureCanvas() {
    return page.evaluate(() => {
      const el = document.querySelector("canvas");
      if (!el) return null;
      const rect = el.getBoundingClientRect();
      return {
        cssWidth: Math.round(rect.width),
        cssHeight: Math.round(rect.height),
        bufferWidth: el.width,
        bufferHeight: el.height
      };
    });
  }

  const before = await measureCanvas();
  await page.screenshot({ path: "web-01-loaded.png" });

  const baseUrl = page.url();
  if (!baseUrl.includes("web-canvas-check=1")) {
    await page.goto(`${baseUrl}${baseUrl.includes("?") ? "&" : "?"}web-canvas-check=1`, { waitUntil: "load" });
    await page.locator("canvas").first().waitFor({ state: "visible", timeout: 60000 });
  }

  for (let attempt = 0; attempt < 480 && !report; attempt++) { // 120 s: the report now waits for a scene round trip
    await page.waitForTimeout(250);
  }
  if (!report) {
    throw new Error("Timed out waiting for the WebGL canvas check report.");
  }

  await page.waitForTimeout(500);
  const after = await measureCanvas();
  await page.screenshot({ path: "web-02-settings-validation.png" });

  if (pageErrors.length > 0) {
    throw new Error(`WebGL page errors: ${pageErrors.join(" | ")}`);
  }
  const missingGlyphWarnings = consoleLines.filter(line =>
    line.includes("was not found in the") || line.includes("Missing bundled TMP font"));
  if (missingGlyphWarnings.length > 0) {
    throw new Error(`WebGL font warnings: ${missingGlyphWarnings.join(" | ")}`);
  }
  if (!report.passed || (report.errors && report.errors.length > 0)) {
    throw new Error(`WebGL canvas check failed: ${(report.errors || []).join(" | ")}`);
  }
  if (report.fullscreenButtonActive || report.resolutionButtonActive || report.screenControlsSupported) {
    throw new Error("WebGL still exposes or applies screen controls.");
  }
  if (!report.settingsKoreanVisible) {
    throw new Error("Settings Korean text was not visible.");
  }
  if (!after) {
    throw new Error("Canvas size could not be measured.");
  }
  if (before && (before.cssWidth !== after.cssWidth || before.cssHeight !== after.cssHeight)) {
    throw new Error(
      `Canvas CSS size changed: ${before.cssWidth}x${before.cssHeight} -> ${after.cssWidth}x${after.cssHeight}`);
  }

  const ratio = after.cssWidth / after.cssHeight;
  if (Math.abs(ratio - 16 / 9) > 0.02) {
    throw new Error(`Canvas CSS aspect ${ratio.toFixed(4)} is not 16:9.`);
  }

  await page.evaluate(value => { window.__webCanvasCheckReport = value; }, { report, before, after });
  return { report, before, after, consoleLines };
}
