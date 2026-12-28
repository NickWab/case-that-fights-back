/** Every sound in the game is made here, on the spot, from filtered noise and simple tones. */

export interface Studio { context: BaseAudioContext; out: AudioNode; noise: AudioBuffer }

export function studio(context: BaseAudioContext, out: AudioNode): Studio {
  const noise = context.createBuffer(1, context.sampleRate * 2, context.sampleRate);
  const samples = noise.getChannelData(0);
  for (let i = 0; i < samples.length; i++) samples[i] = Math.random() * 2 - 1;
  return { context, out, noise };
}

interface Rush { at?: number; for: number; from: number; to?: number; q?: number; loud: number; rise?: number; pass?: BiquadFilterType }
interface Note { at?: number; for: number; from: number; to?: number; loud: number; rise?: number; wave?: OscillatorType }

/** Loudness that swells for `rise` seconds and then dies away. */
function shape(s: Studio, start: number, { for: length, loud, rise = 0.004 }: { for: number; loud: number; rise?: number }) {
  const level = s.context.createGain();
  level.gain.setValueAtTime(0.0001, start);
  level.gain.exponentialRampToValueAtTime(loud, start + rise);
  level.gain.exponentialRampToValueAtTime(0.0001, start + length);
  level.connect(s.out);
  return level;
}

/** Rushing air: paper, cloth, wood sliding on wood. */
function rush(s: Studio, now: number, r: Rush) {
  const start = now + (r.at ?? 0);
  const source = s.context.createBufferSource();
  source.buffer = s.noise;
  source.loop = true;
  const filter = s.context.createBiquadFilter();
  filter.type = r.pass ?? 'bandpass';
  filter.Q.value = r.q ?? 0.8;
  filter.frequency.setValueAtTime(r.from, start);
  filter.frequency.exponentialRampToValueAtTime(r.to ?? r.from, start + r.for);
  // Filtering throws away most of the noise, so what is left is turned up to match the pitched sounds.
  source.connect(filter).connect(shape(s, start, { ...r, loud: r.loud * 2.8 }));
  source.start(start, Math.random() * 1.5);
  source.stop(start + r.for + 0.02);
}

/** Anything with a pitch: knocks, bells, strings. */
function note(s: Studio, now: number, n: Note) {
  const start = now + (n.at ?? 0);
  const tone = s.context.createOscillator();
  tone.type = n.wave ?? 'sine';
  tone.frequency.setValueAtTime(n.from, start);
  tone.frequency.exponentialRampToValueAtTime(n.to ?? n.from, start + n.for);
  tone.connect(shape(s, start, n));
  tone.start(start);
  tone.stop(start + n.for + 0.02);
}

const vary = (value: number, by = 0.12) => value * (1 + (Math.random() * 2 - 1) * by);

function knock(s: Studio, t: number, at: number, pitch: number, loud: number) {
  note(s, t, { at, for: 0.16, from: vary(pitch), to: pitch * 0.55, loud });
  rush(s, t, { at, for: 0.05, from: pitch * 7, loud: loud * 0.5 });
}

function key(s: Studio, t: number, at: number, loud = 0.4) {
  rush(s, t, { at, for: 0.03, from: vary(3400), q: 1.6, loud });
  note(s, t, { at, for: 0.05, from: vary(320), to: 150, loud: loud * 0.5, wave: 'triangle' });
}

function creak(s: Studio, t: number, at: number, length: number, from: number, to: number, loud: number) {
  // Wood sticks and slips: a run of tiny knocks that slides in pitch.
  const steps = Math.round(length / 0.022);
  for (let i = 0; i < steps; i++) {
    const along = i / steps;
    note(s, t, { at: at + along * length + Math.random() * 0.006, for: 0.03, from: vary(from + (to - from) * along, 0.05), loud: loud * Math.sin(Math.PI * (along * 0.9 + 0.05)), wave: 'sawtooth' });
  }
}

export const effects = {
  /** Any ordinary button. */
  tap: (s, t) => { rush(s, t, { for: 0.05, from: vary(1900), q: 1, loud: 0.42 }); note(s, t, { for: 0.07, from: 520, to: 260, loud: 0.3 }); },
  /** A heavy manila folder falls open. */
  folder: (s, t) => {
    rush(s, t, { for: 0.34, rise: 0.16, from: 900, to: 2600, loud: 0.5 });
    rush(s, t, { at: 0.26, for: 0.3, rise: 0.02, from: 1900, to: 500, loud: 0.5 });
    knock(s, t, 0.3, 120, 0.5);
    rush(s, t, { at: 0.5, for: 0.22, rise: 0.08, from: 3200, to: 4600, loud: 0.16 });
  },
  /** One sheet turned over. */
  page: (s, t) => {
    rush(s, t, { for: 0.24, rise: 0.1, from: vary(1700), to: 4800, q: 0.7, loud: 0.42 });
    rush(s, t, { at: 0.17, for: 0.12, rise: 0.01, from: 2800, to: 1300, loud: 0.3 });
  },
  /** A wooden drawer runs out on its rails and stops. */
  drawer: (s, t) => {
    rush(s, t, { for: 0.36, rise: 0.2, from: 320, to: 620, q: 1.4, loud: 0.95 });
    creak(s, t, 0.04, 0.24, 150, 210, 0.05);
    knock(s, t, 0.34, 150, 0.55);
  },
  /** Something put away. */
  shut: (s, t) => { rush(s, t, { for: 0.14, rise: 0.08, from: 1500, to: 600, loud: 0.28 }); knock(s, t, 0.12, 130, 0.42); },
  /** Hands going through someone's things. */
  search: (s, t) => {
    for (let i = 0; i < 5; i++) rush(s, t, { at: i * 0.12 + Math.random() * 0.04, for: 0.16, rise: 0.05, from: vary(1300, 0.4), to: vary(2300, 0.4), loud: vary(0.34, 0.3) });
    knock(s, t, 0.22, 210, 0.2);
    knock(s, t, 0.48, 170, 0.24);
  },
  /** An envelope torn open, and something sliding out. */
  envelope: (s, t) => {
    for (let i = 0; i < 9; i++) rush(s, t, { at: i * 0.028, for: 0.045, from: 2400 + i * 260, q: 1.4, loud: vary(0.42, 0.3) });
    rush(s, t, { at: 0.42, for: 0.42, rise: 0.2, from: 1100, to: 2900, loud: 0.4 });
    note(s, t, { at: 0.8, for: 1.3, from: 587, loud: 0.1 });
    note(s, t, { at: 0.92, for: 1.5, from: 880, loud: 0.08 });
  },
  /** Leaning in with a magnifying glass. */
  inspect: (s, t) => {
    note(s, t, { for: 0.55, from: 2350, loud: 0.2 });
    note(s, t, { for: 0.35, from: 3790, loud: 0.05 });
    rush(s, t, { for: 0.2, rise: 0.09, from: 800, to: 1500, loud: 0.2 });
  },
  /** Evidence put down in front of a suspect. */
  place: (s, t) => { rush(s, t, { for: 0.18, rise: 0.12, from: 2300, to: 1100, loud: 0.3 }); knock(s, t, 0.17, 105, 0.75); rush(s, t, { at: 0.2, for: 0.18, rise: 0.02, from: 2400, to: 900, loud: 0.2 }); },
  /** The question goes down on the typewriter. */
  type: (s, t) => {
    let at = 0;
    for (let i = 0; i < 7; i++) { key(s, t, at, vary(0.4)); at += vary(0.075, 0.35); }
    note(s, t, { at: at + 0.05, for: 0.8, from: 2093, loud: 0.09 });
  },
  /** A palm on the table. */
  press: (s, t) => { knock(s, t, 0, 92, 1); knock(s, t, 0.012, 160, 0.4); rush(s, t, { for: 0.12, from: 900, to: 300, loud: 0.5 }); },
  /** A story starts to give. */
  crack: (s, t) => {
    note(s, t, { for: 1.1, from: 98, to: 92, loud: 0.4, wave: 'triangle' });
    note(s, t, { at: 0.02, for: 1.3, rise: 0.25, from: 311, to: 294, loud: 0.09, wave: 'sawtooth' });
    knock(s, t, 0, 80, 0.5);
  },
  /** A lie is finished. */
  strike: (s, t) => {
    note(s, t, { for: 1.6, from: 73, to: 36, loud: 0.95 });
    rush(s, t, { for: 0.35, from: 700, to: 120, loud: 0.8 });
    for (const [i, pitch] of [146.8, 207.7, 293.7, 415.3].entries()) note(s, t, { at: 0.03 + i * 0.012, for: 2, rise: 0.03, from: pitch, to: pitch * 0.985, loud: 0.09, wave: 'sawtooth' });
  },
  /** A drawing pin pushed into cork. */
  pin: (s, t) => { rush(s, t, { for: 0.05, from: 1200, loud: 0.55 }); knock(s, t, 0.025, 260, 0.45); note(s, t, { at: 0.02, for: 0.09, from: 3100, loud: 0.05 }); },
  /** Red string pulled tight. */
  string: (s, t) => {
    rush(s, t, { for: 0.2, rise: 0.12, from: 2600, to: 5200, q: 2, loud: 0.2 });
    note(s, t, { at: 0.19, for: 0.6, from: 233, to: 220, loud: 0.34, wave: 'triangle' });
    note(s, t, { at: 0.19, for: 0.35, from: 466, to: 440, loud: 0.12, wave: 'triangle' });
  },
  snip: (s, t) => { for (const at of [0, 0.09]) { rush(s, t, { at, for: 0.06, from: 5200, to: 3800, q: 3, loud: 0.5 }); note(s, t, { at, for: 0.07, from: 2700, loud: 0.05 }); } },
  /** Paper balled up and thrown away. */
  crumple: (s, t) => { for (let i = 0; i < 12; i++) rush(s, t, { at: i * 0.035 + Math.random() * 0.02, for: 0.05, from: vary(2600, 0.5), q: 1.5, loud: vary(0.34, 0.5) }); },
  pen: (s, t) => { for (let i = 0; i < 5; i++) rush(s, t, { at: i * 0.085, for: 0.08, rise: 0.03, from: vary(4200, 0.2), to: vary(3200, 0.2), q: 2.5, loud: 0.3 }); },
  /** A door on old hinges. */
  door: (s, t) => {
    note(s, t, { for: 0.05, from: 1400, to: 700, loud: 0.12, wave: 'square' });
    knock(s, t, 0.02, 190, 0.35);
    creak(s, t, 0.1, 0.5, 190, 330, 0.09);
    knock(s, t, 0.68, 85, 0.45);
  },
  locked: (s, t) => { for (const at of [0, 0.11, 0.2]) { knock(s, t, at, 180, 0.45); note(s, t, { at, for: 0.06, from: 1250, loud: 0.08, wave: 'square' }); } },
  unlock: (s, t) => {
    for (const at of [0, 0.07, 0.14]) rush(s, t, { at, for: 0.04, from: 3600, q: 4, loud: 0.5 });
    note(s, t, { at: 0.26, for: 0.09, from: 900, to: 420, loud: 0.25, wave: 'square' });
    knock(s, t, 0.28, 170, 0.7);
  },
  /** A pencil tick on the charge sheet. */
  choose: (s, t) => { rush(s, t, { for: 0.06, from: 3000, q: 2, loud: 0.3 }); rush(s, t, { at: 0.07, for: 0.11, from: 3400, to: 5200, q: 2, loud: 0.34 }); },
  /** Two heartbeats while the accusation is held. */
  heartbeat: (s, t) => { for (const at of [0, 0.62]) { note(s, t, { at, for: 0.2, from: 74, to: 44, loud: 0.9 }); note(s, t, { at: at + 0.2, for: 0.24, from: 62, to: 38, loud: 0.65 }); } },
  /** A rubber stamp. */
  stamp: (s, t) => { knock(s, t, 0, 70, 1); rush(s, t, { for: 0.12, from: 1300, to: 300, loud: 0.8 }); rush(s, t, { at: 0.16, for: 0.1, rise: 0.05, from: 1900, loud: 0.14 }); },
  solved: (s, t) => { for (const [i, p] of [146.8, 220, 293.7, 370, 440, 587.3].entries()) note(s, t, { at: i * 0.13, for: 3.2 - i * 0.13, rise: 0.03, from: p, loud: 0.17, wave: 'triangle' }); },
  wrong: (s, t) => { for (const [i, p] of [293.7, 277.2, 233.1, 146.8].entries()) note(s, t, { at: i * 0.34, for: 1.9, rise: 0.03, from: p, to: p * 0.985, loud: 0.19, wave: 'triangle' }); },
  tick: (s, t) => { rush(s, t, { for: 0.04, from: 3600, q: 2, loud: 0.7 }); note(s, t, { for: 0.06, from: 1100, loud: 0.25 }); },
} satisfies Record<string, (s: Studio, now: number) => void>;

export type Effect = keyof typeof effects;
