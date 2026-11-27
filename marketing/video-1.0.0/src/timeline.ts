import assets from "./assets.generated.json";

/**
 * The video, beat by beat, on "Fantasy" by NastelBom (public/nastelbom-fantasy-454036.mp3, played whole, ~92 s):
 * 100.1 BPM, beat 0 at 0.94 s (onset analysis: a low hit every 8 beats from there). The sections of the song:
 *   0-40    intro, soft (strings, piano)             -> the opening: what Dao Insight is, the title
 *   40-72   the theme, bright                         -> chapter I: comprehend and shape an art (the windows)
 *   72-76   a quiet bar, a fill at its end            -> card of chapter II
 *   76-100  drums, darker                             -> chapter II: the arts in battle (clips, a cut on each bar)
 *   100-104 a rise                                    -> card of chapter III
 *   104-136 the climax                                -> chapter III: Arts Fusion, then the montage and the title
 *   136-152 the end, fading out                       -> end card
 */
export const FPS = 30;
export const BPM = 100.1;
export const FIRST_BEAT = 0.94;
export const MUSIC = "nastelbom-fantasy-454036.mp3";
export const CREDIT = "Music: \"Fantasy\" by NastelBom (Pixabay)";
export const END_BEAT = 152;

const BEAT_SEC = 60 / BPM;
/** Frame of a beat of the song (beat 0 = FIRST_BEAT seconds). */
export const frameOf = (beat: number) => Math.round((FIRST_BEAT + beat * BEAT_SEC) * FPS);
/** Frames of n beats starting at a beat. */
export const framesOf = (at: number, beats: number) => frameOf(at + beats) - frameOf(at);
export const BEAT = BEAT_SEC * FPS;
export const DURATION = frameOf(END_BEAT) + Math.round(0.6 * FPS);

export type Enter = "fade" | "blur" | "flash" | "cut" | "light";
export type Move = "push" | "pull" | "left" | "right" | "still";

/**
 * A shot of footage: a clip of the game (promo name "clip-<name>": the effects move) or a picture (promo name), with
 * the picture standing in when the clip was not recorded. `from`: seconds into the clip; `rate`: playback speed.
 */
export type Shot = {
  at: number; beats: number; name: string; clip?: boolean; from?: number; rate?: number;
  enter?: Enter; move?: Move; caption?: string | false; dim?: number;
  /** Closer on a part of the frame: zoom (default by kind, ZOOM) toward focus (% of the frame). */
  zoom?: number; focus?: [number, number];
};

/** Where the action is: the battle map is far (the casts between the player, left, and the foe); the previews are
 *  small squares in their windows. Used when a shot gives no zoom of its own (pictures of the windows: none). */
export const ZOOM: Record<string, { zoom: number; focus: [number, number] }> = {
  battle: { zoom: 1.4, focus: [37, 40] },
  "insight-preview": { zoom: 1.7, focus: [27, 38] },
  "fusion-preview": { zoom: 1.7, focus: [39, 43] },
};

export const SHOTS: Shot[] = [
  // every battle clip is a different art (TR-01 films 13); a clip comes back only slowed, dimmed, behind words
  // ---- opening (soft): a sword light slowed, a poison mist, then the title over the frost field
  { at: 6, beats: 10, name: "battle-swordlight", clip: true, rate: 0.45, from: 0.2, enter: "blur", move: "push", caption: false, dim: 0.5 },
  { at: 16, beats: 8, name: "battle-miasma", clip: true, rate: 0.5, from: 0.5, enter: "blur", move: "pull", caption: false, dim: 0.5 },
  { at: 24, beats: 16, name: "battle-field", clip: true, rate: 0.5, from: 0.5, enter: "light", move: "push", caption: false, dim: 0.55 },

  // ---- I. comprehend and shape (the theme): the Dao Insight window page by page, its preview
  { at: 40, beats: 4, name: "insight-effects", enter: "flash", move: "push", dim: 0.35 },
  { at: 44, beats: 4, name: "insight-effect", enter: "fade", move: "left" },
  { at: 48, beats: 4, name: "insight-settings", enter: "fade", move: "push" },
  { at: 52, beats: 4, name: "insight-tradeoffs", enter: "fade", move: "right" },
  { at: 56, beats: 4, name: "insight-create", enter: "fade", move: "push" },
  { at: 60, beats: 12, name: "insight-preview", clip: true, from: 0.2, enter: "light", move: "push" },

  // ---- II. into battle (the drums): a new art on each bar, then one on each beat
  { at: 72, beats: 4, name: "battle-spears", clip: true, rate: 0.4, from: 0.2, enter: "blur", move: "push", caption: false, dim: 0.72 },
  { at: 76, beats: 4, name: "battle-volley", clip: true, from: 0.25, enter: "flash", move: "push" },
  { at: 80, beats: 4, name: "battle-rain", clip: true, from: 0.3, enter: "flash", move: "pull" },
  { at: 84, beats: 4, name: "battle-pillar", clip: true, from: 0.2, enter: "flash", move: "push" },
  { at: 88, beats: 4, name: "battle-wind", clip: true, from: 0.25, rate: 0.75, enter: "flash", move: "left" },
  { at: 92, beats: 4, name: "battle-blades", clip: true, from: 0.15, rate: 0.6, enter: "flash", move: "push" },
  { at: 96, beats: 1, name: "battle-quake", clip: true, from: 0.4, enter: "cut", move: "push", caption: false },
  { at: 97, beats: 1, name: "battle-traps", clip: true, from: 1.0, enter: "cut", move: "pull", caption: false },
  { at: 98, beats: 1, name: "battle-spears", clip: true, from: 0.4, enter: "cut", move: "push", caption: false },
  { at: 99, beats: 1, name: "battle-summon", clip: true, from: 0.6, enter: "cut", move: "pull", caption: false },

  // ---- III. Arts Fusion (the climax), the montage, the title
  { at: 100, beats: 4, name: "fusion-pick", enter: "blur", move: "push", caption: false, dim: 0.72 },
  { at: 104, beats: 4, name: "fusion-pick", enter: "flash", move: "push" },
  { at: 108, beats: 4, name: "fusion-result", enter: "fade", move: "left" },
  { at: 112, beats: 6, name: "fusion-preview", clip: true, from: 0.2, enter: "light", move: "push" },
  { at: 118, beats: 6, name: "battle-fused", clip: true, from: 0.25, rate: 0.4, enter: "flash", move: "pull" },
  { at: 124, beats: 2, name: "battle-miasma", clip: true, from: 1.0, enter: "cut", move: "push", caption: false },
  { at: 126, beats: 2, name: "battle-traps", clip: true, from: 0.5, enter: "cut", move: "pull", caption: false },
  { at: 128, beats: 2, name: "battle-quake", clip: true, from: 0.3, enter: "cut", move: "push", caption: false },
  { at: 130, beats: 2, name: "battle-swordlight", clip: true, from: 0.3, rate: 0.7, enter: "cut", move: "pull", caption: false },
  { at: 132, beats: 6, name: "battle-summon", clip: true, rate: 0.6, from: 0.3, enter: "light", move: "push", caption: false, dim: 0.6 },
  { at: 138, beats: 14, name: "battle-field", clip: true, rate: 0.45, from: 0.6, enter: "blur", move: "pull", caption: false, dim: 0.72 },
];

/** A chapter title over the footage: the brush character, the numeral, the name, a line under it. */
export type Chapter = { at: number; beats: number; glyph: string; numeral: string; title: string; subtitle: string };

export const CHAPTERS: Chapter[] = [
  { at: 40, beats: 4, glyph: "悟", numeral: "I", title: "Comprehend", subtitle: "Every effect you witness in battle can become yours" },
  { at: 72, beats: 4, glyph: "战", numeral: "II", title: "Into Battle", subtitle: "Your own martial arts, cast with the effects of the game" },
  { at: 100, beats: 4, glyph: "合", numeral: "III", title: "Arts Fusion", subtitle: "Master two arts, forge them into one" },
];

/** Lines of the opening, written in turn. */
export const OPENING = [
  { at: 1, beats: 5, text: "Tale of Immortal", small: "鬼谷八荒" },
  { at: 7, beats: 8, text: "Every art you have ever seen…" },
  { at: 16, beats: 7, text: "…can become your own." },
];
/** The title: written at the end of the opening, again at the end of the montage. */
export const TITLES = [{ at: 24, beats: 16, tagline: "Create your own martial arts" }, { at: 132, beats: 6, tagline: "" }];
/** End card. */
export const OUTRO = { at: 138, beats: 14 };

const files = assets.files as Record<string, string>;
const captions = assets.captions as Record<string, string>;
const lengths = (assets as { lengths?: Record<string, number> }).lengths ?? {};

/** The file of a shot (public/...): its clip (with its length in seconds), else its picture, else null. */
export const fileOf = (s: Shot): { src: string; video: boolean; length: number } | null => {
  const clip = s.clip ? files[`clip-${s.name}`] : undefined;
  if (clip) return { src: clip, video: true, length: lengths[clip] ?? 0 };
  const picture = files[s.name] ?? files[STAND_IN[s.name] ?? ""];
  return picture ? { src: picture, video: false, length: 0 } : null;
};
/** The picture of a clip that has no picture of its own (when the clip was not recorded). */
const STAND_IN: Record<string, string> = { "insight-preview": "insight-create", "fusion-preview": "fusion-result" };
/** Caption of a shot: given, else the one of scenarios.json (the clip's, else the picture's). */
/** Zoom and focus of a shot. */
export const zoomOf = (s: Shot): { zoom: number; focus: [number, number] } => {
  const d = s.clip ? ZOOM[s.name] ?? (s.name.startsWith("battle-") ? ZOOM.battle : undefined) : undefined;
  return { zoom: s.zoom ?? d?.zoom ?? 1, focus: s.focus ?? d?.focus ?? [50, 50] };
};
export const captionOf = (s: Shot) =>
  s.caption === false ? "" : s.caption ?? (s.clip ? captions[`clip-${s.name}`] : undefined) ?? captions[s.name] ?? "";
