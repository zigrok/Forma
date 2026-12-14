import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { copyFileSync, mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { chromium } from "playwright";
import { PNG } from "pngjs";

const fixture = new URL("../../Forma.Xaml.Build.Integration/Views/SvgObjectFitCoverView.html", import.meta.url);
const chromiumPath = chromium.executablePath();
const scratch = mkdtempSync(join(tmpdir(), "forma-object-fit-cover-"));
const screenshot = join(scratch, "cover.png");
try {
  execFileSync(chromiumPath, [
    "--headless", "--disable-gpu", "--no-first-run", "--no-default-browser-check",
    "--disable-background-networking", "--disable-component-update",
    "--host-resolver-rules=MAP * ~NOTFOUND", "--force-color-profile=srgb",
    "--force-device-scale-factor=1", "--window-size=144,48",
    `--user-data-dir=${join(scratch, "profile")}`, `--screenshot=${screenshot}`, fixture.href,
  ], { stdio: "pipe", timeout: 30_000 });

  const png = PNG.sync.read(readFileSync(screenshot));
  assert.deepEqual([png.width, png.height], [144, 48]);
  const colors = {
    paper: [255, 255, 255, 255],
    frame: [112, 32, 128, 255],
    red: [224, 32, 32, 255],
    green: [32, 128, 32, 255],
    blue: [32, 64, 224, 255],
    orange: [224, 128, 32, 255],
  };
  const probes = [
    // Tall crop removes the vertical sides of the frame.
    [0, 0, "frame"], [0, 8, "red"], [31, 8, "green"],
    [0, 23, "blue"], [31, 23, "orange"], [31, 31, "frame"],
    // Wide crop removes the horizontal sides of the frame.
    [32, 0, "frame"], [48, 0, "red"], [79, 0, "green"],
    [48, 15, "blue"], [79, 15, "orange"], [95, 15, "frame"],
    // The outer edges clip, including where a neighboring grid cell is empty.
    [40, 16, "paper"], [40, 31, "paper"], [16, 32, "paper"],
    // Same box and asset as Tall, with contain instead of cover.
    [96, 7, "paper"], [96, 8, "frame"], [104, 12, "red"],
    [119, 19, "orange"], [127, 23, "frame"], [127, 24, "paper"],
  ];
  // Normalize the browser's default 8px body margin to fixture coordinates.
  function pixel(x, y) {
    const offset = ((y + 8) * png.width + x + 8) * 4;
    return [...png.data.subarray(offset, offset + 4)];
  }
  for (const [x, y, color] of probes) {
    assert.deepEqual(pixel(x, y), colors[color], `pixel (${x}, ${y}): ${color}`);
  }
  for (const [left, top, width, height] of [[0, 0, 32, 32], [32, 0, 64, 16], [96, 8, 32, 16]]) {
    for (let y = 0; y < 40; y++) {
      for (let x = left; x < left + width; x++) {
        const paints = pixel(x, y).some((channel, index) => channel !== colors.paper[index]);
        assert.equal(paints, y >= top && y < top + height, `visible geometry at (${x}, ${y})`);
      }
    }
  }
  if (process.argv[2]) copyFileSync(screenshot, process.argv[2]);
  const version = execFileSync(chromiumPath, ["--version"], { encoding: "utf8" }).trim();
  console.log(`${version}: three visible rectangles and ${probes.length} exact object-fit color probes passed`);
} finally {
  rmSync(scratch, { recursive: true, force: true });
}
