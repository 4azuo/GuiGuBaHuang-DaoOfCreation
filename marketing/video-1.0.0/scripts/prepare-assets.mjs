// Assets of the marketing video (none of them in git):
// - the pictures of 3844723387/ModProject/SteamImg/promo-<version> -> public/steam (served by Remotion);
// - the video clips of the promotion run (logs/promo-clips/promo-<version>/*.mp4, collect-promo.ps1) -> public/clips;
// - the fonts (Google Fonts, OFL: Ma Shan Zheng brush characters, Cinzel titles) -> public/fonts, downloaded once;
// - src/assets.generated.json: the captions of the "promo" entries of 3844723387/tests/scenarios.json and which pictures
//   and clips are there (a shot whose clip is missing shows its picture instead, src/timeline.ts).
// The music is played whole (public/<music file>, src/timeline.ts): nothing is cut.
import fs from "node:fs";
import path from "node:path";
import { execFileSync } from "node:child_process";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, "..");
const repo = path.resolve(root, "..", "..");
const VERSION = "1.0.00";
const SCENARIOS = ["TR-01", "TT-01"];
const steamImg = path.join(repo, "3844723387", "ModProject", "SteamImg", `promo-${VERSION}`);
const clipsDir = path.join(repo, "logs", "promo-clips", `promo-${VERSION}`);
const scenariosFile = path.join(repo, "3844723387", "tests", "scenarios.json");
const pub = path.join(root, "public");

const copyAll = (from, to, test) => {
  fs.rmSync(to, { recursive: true, force: true });
  fs.mkdirSync(to, { recursive: true });
  if (!fs.existsSync(from)) return [];
  const files = fs.readdirSync(from).filter(test);
  for (const f of files) fs.copyFileSync(path.join(from, f), path.join(to, f));
  return files;
};
const pictures = copyAll(steamImg, path.join(pub, "steam"), (f) => /\.(png|jpe?g)$/i.test(f));
const clips = copyAll(clipsDir, path.join(pub, "clips"), (f) => /\.mp4$/i.test(f));
if (pictures.length === 0) throw new Error(`No picture in ${steamImg} (run-promo.ps1 -Scenario TR-01)`);

// captions by promo name: "battle-volley" (picture) and "clip-battle-volley" (clip)
const scenarios = JSON.parse(fs.readFileSync(scenariosFile, "utf8").replace(/^﻿/, "")).scenarios ?? [];
const captions = {};
const files = {};
for (const s of scenarios.filter((x) => SCENARIOS.includes(x.id))) {
  for (const p of s.promo ?? []) {
    const file = `promo_${s.id}_${p.name}.${p.clip ? "mp4" : "jpg"}`;
    if (!(p.clip ? clips : pictures).includes(file)) continue;
    captions[p.name] = p.caption ?? "";
    files[p.name] = `${p.clip ? "clips" : "steam"}/${file}`;
  }
}
// length of each clip (seconds): a shot longer than what is left of its clip plays it slower (src/Video.tsx)
const ffprobe = path.join(root, "node_modules", "@remotion", "compositor-win32-x64-msvc", "ffprobe.exe");
const lengths = {};
for (const f of clips) {
  try {
    const out = execFileSync(ffprobe, ["-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path.join(pub, "clips", f)], { encoding: "utf8" });
    lengths[`clips/${f}`] = parseFloat(out);
  } catch (e) { console.warn(`ffprobe ${f}: ${e.message}`); }
}
fs.writeFileSync(path.join(root, "src", "assets.generated.json"), JSON.stringify({ version: VERSION, files, captions, lengths }, null, 2));
console.log(`assets: ${pictures.length} picture(s), ${clips.length} clip(s)${clips.length === 0 ? ` (none in ${clipsDir}: the pictures stand in)` : ""}`);

const fonts = {
  "MaShanZheng-Regular.ttf": "https://raw.githubusercontent.com/google/fonts/main/ofl/mashanzheng/MaShanZheng-Regular.ttf",
  "Cinzel.ttf": "https://raw.githubusercontent.com/google/fonts/main/ofl/cinzel/Cinzel%5Bwght%5D.ttf",
};
fs.mkdirSync(path.join(pub, "fonts"), { recursive: true });
for (const [name, url] of Object.entries(fonts)) {
  const file = path.join(pub, "fonts", name);
  if (fs.existsSync(file)) continue;
  const res = await fetch(url);
  if (!res.ok) throw new Error(`Font ${name}: HTTP ${res.status} (${url})`);
  fs.writeFileSync(file, Buffer.from(await res.arrayBuffer()));
  console.log(`font: ${name}`);
}
