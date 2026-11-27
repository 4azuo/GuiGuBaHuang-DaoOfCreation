import React from "react";
import { AbsoluteFill, Audio, Easing, Img, interpolate, OffthreadVideo, Sequence, staticFile, useCurrentFrame } from "remotion";
import { BRUSH, DISPLAY, SANS, SERIF } from "./fonts";
import {
  BEAT, CHAPTERS, CREDIT, Chapter, DURATION, END_BEAT, FPS, MUSIC, OPENING, OUTRO, SHOTS, Shot, TITLES,
  captionOf, fileOf, frameOf, framesOf, zoomOf,
} from "./timeline";

// Night sky and gold leaf: the footage of the game full screen, the words in light over it.
const IVORY = "#f6eedc";
const GOLD = "#e9c97c";
const GOLD_DEEP = "#b8873a";
const NIGHT = "#070a14";

const clamp = { extrapolateLeft: "clamp", extrapolateRight: "clamp" } as const;
const ease = { easing: Easing.out(Easing.cubic), ...clamp };
const easeInOut = { easing: Easing.inOut(Easing.sin), ...clamp };
/** Deterministic 0..1 (the same frame renders the same). */
const rand = (i: number, seed: number) => {
  const x = Math.sin(i * 127.1 + seed * 311.7) * 43758.5453;
  return x - Math.floor(x);
};
const goldText = (glow = 24): React.CSSProperties => ({
  background: `linear-gradient(180deg, #fff6dc 0%, ${GOLD} 45%, ${GOLD_DEEP} 100%)`,
  WebkitBackgroundClip: "text",
  backgroundClip: "text",
  color: "transparent",
  filter: `drop-shadow(0 0 ${glow}px rgba(233,201,124,0.45)) drop-shadow(0 4px 10px rgba(0,0,0,0.8))`,
});

/** Frames a shot runs on under the next one (its way in plays over it). */
const TAIL = 14;
/** The sections where the picture hits on each beat (the drums, the climax). */
const PUNCH = [[76, 100], [104, 132]];

/** One shot of footage: the clip (or picture) full screen, moving slowly, coming in its way. */
const Footage: React.FC<{ shot: Shot; dur: number }> = ({ shot, dur }) => {
  const f = useCurrentFrame();
  const file = fileOf(shot);
  if (!file) return null;
  // a picture standing in for a clip: the whole window, no zoom
  const z = file.video ? zoomOf(shot) : { zoom: 1, focus: [50, 50] as [number, number] };
  const p = f / dur;
  const move = shot.move ?? "push";
  const scale = move === "push" ? interpolate(p, [0, 1], [1.02, 1.1]) : move === "pull" ? interpolate(p, [0, 1], [1.12, 1.03]) : move === "still" ? 1.02 : 1.1;
  const x = move === "left" ? interpolate(p, [0, 1], [30, -30]) : move === "right" ? interpolate(p, [0, 1], [-30, 30]) : 0;
  // a hit on each beat of the drums
  const beatNow = shot.at + f / BEAT;
  const inPunch = PUNCH.some(([a, b]) => beatNow >= a && beatNow < b);
  const sinceBeat = (beatNow % 1) * BEAT;
  const punch = inPunch ? 1 + 0.022 * Math.exp(-sinceBeat / 3.5) : 1;
  const enter = shot.enter ?? "fade";
  const opacity = enter === "cut" || enter === "flash" ? 1 : interpolate(f, [0, enter === "blur" ? 20 : 12], [0, 1], ease);
  const blur = enter === "blur" ? interpolate(f, [0, 22], [24, 0], ease) : 0;
  // a clip slowed down when what is left of it is shorter than the shot
  const from = shot.from ?? 0;
  const want = shot.rate ?? 1;
  const secs = (dur + TAIL) / FPS;
  const rate = file.video && file.length > 0 ? Math.min(want, Math.max(0.2, (file.length - from - 0.05) / secs)) : want;
  const style: React.CSSProperties = { width: "100%", height: "100%", objectFit: "cover" };
  return (
    <AbsoluteFill style={{ opacity, filter: blur > 0.2 ? `blur(${blur}px)` : undefined, backgroundColor: NIGHT }}>
      <AbsoluteFill style={{ transform: `translateX(${x}px) scale(${scale * punch * z.zoom})`, transformOrigin: `${z.focus[0]}% ${z.focus[1]}%` }}>
        {file.video
          ? <OffthreadVideo src={staticFile(file.src)} startFrom={Math.round(from * FPS)} playbackRate={rate} muted style={style} />
          : <Img src={staticFile(file.src)} style={style} />}
      </AbsoluteFill>
      {shot.dim ? <AbsoluteFill style={{ backgroundColor: NIGHT, opacity: shot.dim }} /> : null}
    </AbsoluteFill>
  );
};

/** The way in of a shot over the previous one: a flash of gold light, or a light leak sweeping across. */
const EnterLight: React.FC<{ kind: Shot["enter"] }> = ({ kind }) => {
  const f = useCurrentFrame();
  if (kind === "flash") {
    const o = interpolate(f, [0, 1, 9], [0.85, 0.7, 0], clamp);
    return <AbsoluteFill style={{ background: `radial-gradient(ellipse at 50% 50%, #fff8e6 0%, ${GOLD} 45%, rgba(233,201,124,0) 80%)`, opacity: o, mixBlendMode: "screen" }} />;
  }
  if (kind === "light") {
    const x = interpolate(f, [0, 26], [-40, 140], easeInOut);
    const o = interpolate(f, [0, 6, 20, 30], [0, 0.9, 0.6, 0], clamp);
    return (
      <AbsoluteFill style={{ opacity: o, mixBlendMode: "screen",
        background: `radial-gradient(ellipse 38% 90% at ${x}% 45%, rgba(255,226,170,0.95) 0%, rgba(255,170,90,0.45) 40%, rgba(0,0,0,0) 75%)` }} />
    );
  }
  return null;
};

/** The caption of a shot: a gold line drawn, then the words, low on the left. */
const Caption: React.FC<{ text: string; dur: number }> = ({ text, dur }) => {
  const f = useCurrentFrame();
  const line = interpolate(f, [4, 16], [0, 1], ease);
  const o = interpolate(f, [8, 18, dur - 8, dur], [0, 1, 1, 0], clamp);
  const y = interpolate(f, [8, 20], [16, 0], ease);
  return (
    <AbsoluteFill style={{ justifyContent: "flex-end", padding: "0 0 92px 110px" }}>
      {/* a shadow under the words: readable over the light windows of the game */}
      <div style={{ position: "absolute", left: 0, bottom: 0, width: 1500, height: 300, opacity: o,
        background: "radial-gradient(ellipse 60% 60% at 25% 85%, rgba(4,6,12,0.88) 0%, rgba(4,6,12,0.6) 45%, rgba(4,6,12,0) 100%)" }} />
      <div style={{ position: "relative", width: 120 * line, height: 2, background: `linear-gradient(90deg, ${GOLD}, rgba(233,201,124,0))`, marginBottom: 18 }} />
      <div style={{ position: "relative", opacity: o, transform: `translateY(${y}px)`, fontFamily: SERIF, fontStyle: "italic", fontSize: 46, color: IVORY,
        maxWidth: 1300, lineHeight: 1.25, textShadow: "0 2px 14px rgba(0,0,0,0.95), 0 0 40px rgba(0,0,0,0.7)" }}>
        {text}
      </div>
    </AbsoluteFill>
  );
};

/** A brush character written from the top (a stroke), blur to sharp. */
const Brush: React.FC<{ char: string; size: number; delay?: number; dur?: number; opacity?: number; style?: React.CSSProperties }> =
  ({ char, size, delay = 0, dur = 22, opacity = 1, style }) => {
    const f = useCurrentFrame() - delay;
    const p = interpolate(f, [0, dur], [0, 1], ease);
    const mask = `linear-gradient(180deg, #000 ${p * 120 - 20}%, transparent ${p * 120}%)`;
    return (
      <div style={{ fontFamily: BRUSH, fontSize: size, lineHeight: 1, opacity, WebkitMaskImage: mask, maskImage: mask,
        filter: `blur(${(1 - p) * 8}px)`, ...goldText(40), ...style }}>{char}</div>
    );
  };

/** A chapter title over the footage: the brush character behind, the numeral, the name, the line under it. */
const ChapterTitle: React.FC<{ c: Chapter; dur: number }> = ({ c, dur }) => {
  const f = useCurrentFrame();
  const out = interpolate(f, [dur - 10, dur], [1, 0], clamp);
  const track = interpolate(f, [4, 30], [0.6, 0.22], ease);
  const o = interpolate(f, [4, 16], [0, 1], ease);
  const sub = interpolate(f, [16, 30], [0, 1], ease);
  const line = interpolate(f, [10, 34], [0, 1], ease);
  return (
    <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", opacity: out }}>
      <AbsoluteFill style={{ background: "radial-gradient(ellipse 70% 55% at 50% 50%, rgba(4,6,12,0.75) 0%, rgba(4,6,12,0.35) 60%, rgba(4,6,12,0) 100%)",
        opacity: interpolate(f, [0, 10], [0, 1], clamp) }} />
      <AbsoluteFill style={{ alignItems: "center", justifyContent: "center" }}>
        <Brush char={c.glyph} size={620} opacity={0.32} dur={30} />
      </AbsoluteFill>
      <div style={{ position: "relative", display: "flex", flexDirection: "column", alignItems: "center" }}>
      <div style={{ fontFamily: DISPLAY, fontSize: 40, letterSpacing: "0.5em", color: GOLD, opacity: o, marginBottom: 6, textShadow: "0 0 20px rgba(0,0,0,0.9)" }}>
        {c.numeral}
      </div>
      <div style={{ fontFamily: DISPLAY, fontWeight: 700, fontSize: 132, letterSpacing: `${track}em`, opacity: o, ...goldText(30), paddingLeft: `${track}em` }}>
        {c.title.toUpperCase()}
      </div>
      <div style={{ width: 640 * line, height: 2, margin: "10px 0 22px", background: `linear-gradient(90deg, rgba(233,201,124,0), ${GOLD}, rgba(233,201,124,0))` }} />
      <div style={{ fontFamily: SERIF, fontStyle: "italic", fontSize: 44, color: IVORY, opacity: sub, textShadow: "0 2px 16px rgba(0,0,0,0.95)" }}>
        {c.subtitle}
      </div>
      </div>
    </AbsoluteFill>
  );
};

/** A line of the opening: from blur, held, gone. */
const Line: React.FC<{ text: string; small?: string; dur: number }> = ({ text, small, dur }) => {
  const f = useCurrentFrame();
  const o = interpolate(f, [0, 22, dur - 14, dur], [0, 1, 1, 0], clamp);
  const blur = interpolate(f, [0, 26], [14, 0], ease);
  const spread = interpolate(f, [0, dur], [0.04, 0.1]);
  return (
    <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", opacity: o, filter: `blur(${blur}px)` }}>
      <AbsoluteFill style={{ background: "radial-gradient(ellipse 55% 30% at 50% 50%, rgba(4,6,12,0.8) 0%, rgba(4,6,12,0.4) 55%, rgba(4,6,12,0) 100%)" }} />
      <div style={{ position: "relative", display: "flex", flexDirection: "column", alignItems: "center" }}>
      {small ? <div style={{ fontFamily: BRUSH, fontSize: 96, ...goldText(30), marginBottom: 8 }}>{small}</div> : null}
      <div style={{ fontFamily: small ? DISPLAY : SERIF, fontStyle: small ? "normal" : "italic", fontSize: small ? 46 : 74, color: IVORY,
        letterSpacing: `${small ? 0.35 : spread}em`, textShadow: "0 0 30px rgba(0,0,0,0.9)" }}>
        {small ? text.toUpperCase() : text}
      </div>
      </div>
    </AbsoluteFill>
  );
};

/** The title: 道 written large, DAO OF CREATION coming out of the light, the seal, the tagline. */
const Title: React.FC<{ dur: number; tagline: string }> = ({ dur, tagline }) => {
  const f = useCurrentFrame();
  const out = interpolate(f, [dur - 12, dur], [1, 0], clamp);
  // the first title takes its time (the soft end of the opening), the second one lands at once (the climax)
  const k = tagline ? 1 : 0.3;
  const t = interpolate(f, [BEAT * 2 * k, BEAT * 3.5 * k], [0, 1], ease);
  const sweep = interpolate(f, [BEAT * 3 * k, BEAT * 3 * k + BEAT * 3], [-30, 130], easeInOut);
  const seal = interpolate(f, [BEAT * 4 * k, BEAT * 4 * k + 6], [2.2, 1], ease);
  const sealO = interpolate(f, [BEAT * 4 * k, BEAT * 4 * k + 3], [0, 1], clamp);
  const tag = interpolate(f, [BEAT * 8, BEAT * 9.5], [0, 1], ease);
  return (
    <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", opacity: out }}>
      <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", top: -40 }}>
        <Brush char="道" size={560} opacity={0.42} dur={BEAT * 2.5 * k} />
      </AbsoluteFill>
      <div style={{ position: "relative", opacity: t, transform: `scale(${interpolate(t, [0, 1], [1.08, 1])})`, filter: `blur(${(1 - t) * 10}px)` }}>
        <div style={{ fontFamily: DISPLAY, fontWeight: 800, fontSize: 124, letterSpacing: "0.1em", ...goldText(40), whiteSpace: "nowrap" }}>
          DAO OF CREATION
        </div>
        {/* light running over the letters */}
        <div style={{ position: "absolute", inset: 0, fontFamily: DISPLAY, fontWeight: 800, fontSize: 124, letterSpacing: "0.1em", whiteSpace: "nowrap",
          color: "transparent", WebkitBackgroundClip: "text", backgroundClip: "text", mixBlendMode: "screen",
          backgroundImage: `linear-gradient(100deg, rgba(255,255,255,0) ${sweep - 12}%, rgba(255,255,255,0.95) ${sweep}%, rgba(255,255,255,0) ${sweep + 12}%)` }}>
          DAO OF CREATION
        </div>
        <div style={{ position: "absolute", right: -84, top: -30, width: 80, height: 80, opacity: sealO, transform: `scale(${seal}) rotate(-6deg)`,
          background: "#b3271e", borderRadius: 10, display: "flex", alignItems: "center", justifyContent: "center",
          boxShadow: "0 0 0 3px rgba(255,220,200,0.25) inset, 0 6px 18px rgba(0,0,0,0.6)", fontFamily: BRUSH, fontSize: 58, color: "#f9e3cf" }}>创</div>
      </div>
      {tagline ? (
        <div style={{ marginTop: 26, opacity: tag, fontFamily: SERIF, fontStyle: "italic", fontSize: 50, color: IVORY, letterSpacing: "0.06em",
          textShadow: "0 2px 16px rgba(0,0,0,0.95)", transform: `translateY(${(1 - tag) * 14}px)` }}>
          {tagline}
        </div>
      ) : null}
    </AbsoluteFill>
  );
};

/** End card: the title, where to get it, what it needs, the credit. */
const Outro: React.FC<{ dur: number }> = ({ dur }) => {
  const f = useCurrentFrame();
  const a = (b: number) => interpolate(f, [BEAT * b, BEAT * b + 16], [0, 1], ease);
  const out = interpolate(f, [dur - 40, dur - 6], [1, 0], clamp);
  return (
    <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", opacity: out }}>
      <div style={{ opacity: a(0), fontFamily: DISPLAY, fontWeight: 800, fontSize: 112, letterSpacing: "0.12em", ...goldText(30) }}>DAO OF CREATION</div>
      <div style={{ opacity: a(0.5), fontFamily: DISPLAY, fontSize: 30, letterSpacing: "0.5em", color: GOLD, marginTop: 4 }}>A TALE OF IMMORTAL MOD · 鬼谷八荒</div>
      <div style={{ width: 520 * a(1), height: 2, margin: "34px 0", background: `linear-gradient(90deg, rgba(233,201,124,0), ${GOLD}, rgba(233,201,124,0))` }} />
      <div style={{ opacity: a(2), fontFamily: SERIF, fontSize: 52, color: IVORY }}>Get it on Discord · discord.gg/XKaP3EYfw</div>
      <div style={{ opacity: a(3), fontFamily: SANS, fontSize: 30, color: "#cfc4a8", marginTop: 16, letterSpacing: "0.04em" }}>
        A supporter mod: your key on ko-fi.com/fouru
      </div>
      <div style={{ opacity: a(4), fontFamily: SANS, fontSize: 28, color: "#cfc4a8", marginTop: 10, letterSpacing: "0.04em" }}>
        Requires Fouru's ModLib (Steam Workshop) · works with Taoist
      </div>
      <div style={{ position: "absolute", bottom: 64, opacity: a(5) * 0.85, fontFamily: SANS, fontSize: 22, color: "#a99f88", letterSpacing: "0.06em" }}>{CREDIT}</div>
    </AbsoluteFill>
  );
};

/** Motes of light drifting up, flickering (over everything, faint). */
const Motes: React.FC<{ count?: number }> = ({ count = 46 }) => {
  const f = useCurrentFrame();
  return (
    <AbsoluteFill style={{ pointerEvents: "none", mixBlendMode: "screen" }}>
      {Array.from({ length: count }, (_, i) => {
        const speed = 0.6 + rand(i, 1) * 1.6;
        const life = 1080 + 200;
        const y = 1100 - ((f * speed + rand(i, 2) * life) % life);
        const x = rand(i, 3) * 1920 + Math.sin((f + i * 40) / (50 + rand(i, 4) * 60)) * 30;
        const r = 1.5 + rand(i, 5) * 3.5;
        const o = (0.25 + 0.5 * rand(i, 6)) * (0.6 + 0.4 * Math.sin(f / (6 + rand(i, 7) * 10) + i));
        return <div key={i} style={{ position: "absolute", left: x, top: y, width: r * 2, height: r * 2, borderRadius: "50%",
          background: GOLD, opacity: o, boxShadow: `0 0 ${r * 5}px ${r * 1.5}px rgba(233,201,124,0.6)` }} />;
      })}
    </AbsoluteFill>
  );
};

/** Cinema bars: closed during the opening, opening at the title (beats 38-40), back for the end card. */
const Letterbox: React.FC = () => {
  const f = useCurrentFrame();
  const h = interpolate(f, [frameOf(38), frameOf(40), frameOf(136), frameOf(138)], [132, 0, 0, 132], easeInOut);
  if (h < 0.5) return null;
  return (
    <>
      <div style={{ position: "absolute", left: 0, right: 0, top: 0, height: h, background: "#000" }} />
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: h, background: "#000" }} />
    </>
  );
};

export const DaoOfCreationVideo: React.FC = () => {
  const f = useCurrentFrame();
  const fadeIn = interpolate(f, [0, 20], [1, 0], clamp);
  const fadeOut = interpolate(f, [DURATION - 30, DURATION], [0, 1], clamp);
  return (
    <AbsoluteFill style={{ backgroundColor: NIGHT }}>
      <Audio src={staticFile(MUSIC)} volume={(fr) => interpolate(fr, [frameOf(END_BEAT) - 30, DURATION], [1, 0], clamp)} />
      {SHOTS.map((s, i) => {
        const dur = framesOf(s.at, s.beats);
        return (
          <Sequence key={`shot-${i}`} from={frameOf(s.at)} durationInFrames={dur + TAIL} name={`${s.at} ${s.name}`}>
            <Footage shot={s} dur={dur} />
          </Sequence>
        );
      })}
      {/* vignette: the eye to the middle, the words readable */}
      <AbsoluteFill style={{ background: "radial-gradient(ellipse 75% 70% at 50% 48%, rgba(0,0,0,0) 55%, rgba(0,0,0,0.65) 100%)" }} />
      <AbsoluteFill style={{ background: "linear-gradient(0deg, rgba(0,0,0,0.55) 0%, rgba(0,0,0,0) 28%)" }} />
      {SHOTS.map((s, i) => (
        <Sequence key={`light-${i}`} from={frameOf(s.at)} durationInFrames={32} name={`light ${s.at}`}>
          <EnterLight kind={s.enter} />
        </Sequence>
      ))}
      {SHOTS.map((s, i) => {
        const text = captionOf(s);
        if (!text || CHAPTERS.some((c) => c.at === s.at)) return null;
        return (
          <Sequence key={`cap-${i}`} from={frameOf(s.at)} durationInFrames={framesOf(s.at, s.beats)} name={`caption ${s.at}`}>
            <Caption text={text} dur={framesOf(s.at, s.beats)} />
          </Sequence>
        );
      })}
      {CHAPTERS.map((c) => (
        <Sequence key={`ch-${c.at}`} from={frameOf(c.at) - 4} durationInFrames={framesOf(c.at, c.beats) + 4} name={`chapter ${c.numeral}`}>
          <ChapterTitle c={c} dur={framesOf(c.at, c.beats) + 4} />
        </Sequence>
      ))}
      {OPENING.map((l) => (
        <Sequence key={`op-${l.at}`} from={frameOf(l.at)} durationInFrames={framesOf(l.at, l.beats)} name={`line ${l.at}`}>
          <Line text={l.text} small={l.small} dur={framesOf(l.at, l.beats)} />
        </Sequence>
      ))}
      {TITLES.map((t) => (
        <Sequence key={`title-${t.at}`} from={frameOf(t.at)} durationInFrames={framesOf(t.at, t.beats)} name={`title ${t.at}`}>
          <Title dur={framesOf(t.at, t.beats)} tagline={t.tagline} />
        </Sequence>
      ))}
      <Sequence from={frameOf(OUTRO.at)} durationInFrames={DURATION - frameOf(OUTRO.at)} name="outro">
        <Outro dur={DURATION - frameOf(OUTRO.at)} />
      </Sequence>
      <Motes />
      <Letterbox />
      <AbsoluteFill style={{ backgroundColor: "#000", opacity: Math.max(fadeIn, fadeOut) }} />
    </AbsoluteFill>
  );
};
