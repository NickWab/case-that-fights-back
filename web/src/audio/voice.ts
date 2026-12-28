import { useSyncExternalStore } from 'react';
import type { Suspect } from '../types';
import { duck } from './engine';
import { audioSettings, onAudioChange } from './settings';

/** Speech uses the voices that come with the phone or browser. They differ from one device to the next. */
const synth: SpeechSynthesis | undefined = window.speechSynthesis;

interface Part { voice?: SpeechSynthesisVoice; pitch: number; rate: number }
interface Line { key: string; who: string; text: string }

// ---- Casting ----------------------------------------------------------------------------------

const deepNames = /\b(male|daniel|arthur|oliver|george|ryan|thomas|gordon|aaron|alex|fred|tom|lee|rishi|evan|nathan|david|mark|james|guy|william|liam|connor|christopher|eric|roger|steffan|brian|andrew|reed|rocko|eddy|ralph|albert)\b/i;
const lightNames = /\b(female|samantha|karen|moira|tessa|serena|kate|martha|stephanie|fiona|susan|hazel|zira|catherine|sonia|libby|maisie|natasha|aria|jenny|michelle|ana|emily|clara|heera|neerja|allison|ava|joelle|noelle|nicky|victoria|shelley|sandy|flo|kathy|zoe|isha|veena|linda|heather)\b/i;
const noveltyNames = /\b(albert|bad news|bahh|bells|boing|bubbles|cellos|good news|jester|organ|superstar|trinoids|whisper|wobble|zarvox|junior|ralph|kathy|fred|grandma|grandpa|eddy|flo|reed|rocko|sandy|shelley)\b/i;

const depth = (v: SpeechSynthesisVoice) => (lightNames.test(v.name) ? 'light' : deepNames.test(v.name) ? 'deep' : undefined);

function quality(v: SpeechSynthesisVoice) {
  let points = 0;
  if (/natural|neural|premium/i.test(v.name)) points += 6;
  else if (/enhanced|siri|google/i.test(v.name)) points += 4;
  if (/^en[-_](gb|ie|za|au)/i.test(v.lang)) points += 2;
  if (noveltyNames.test(v.name)) points -= 10;
  return points;
}

let cast = new Map<string, Part>();
let castFor = '';
let castMembers: Suspect[] = [];

/** Gives everyone a voice of their own. When the device has too few, two people share one at different pitches. */
export function castVoices(suspects: Suspect[]) {
  castMembers = suspects;
  const voices = (synth?.getVoices() ?? []).filter((v) => /^en\b|^en[-_]/i.test(v.lang)).sort((a, b) => quality(b) - quality(a));
  const wanted = `${suspects.map((s) => s.id).join()}|${voices.length}`;
  if (wanted === castFor) return;
  castFor = wanted;
  cast = new Map();
  const uses = new Map<SpeechSynthesisVoice, number>();
  const parts = [
    { id: 'narrator', kind: 'deep' as const, pitch: 0.9, rate: 0.94 },
    ...suspects.map((s) => ({ id: s.id, kind: s.voice.kind, pitch: s.voice.pitch, rate: s.voice.pace })),
  ];
  for (const { id, kind, pitch, rate } of parts) {
    const score = (v: SpeechSynthesisVoice) => {
      const own = depth(v);
      return quality(v) + (own === kind ? 20 : own ? -20 : 0) - (uses.get(v) ?? 0) * 12;
    };
    const voice = voices.reduce<SpeechSynthesisVoice | undefined>((best, v) => (best && score(best) >= score(v) ? best : v), undefined);
    // A voice of the wrong depth, or of no known depth, is bent towards the right one.
    const fits = voice && depth(voice) === kind;
    const bend = fits ? 1 : kind === 'deep' ? 0.72 : 1.25;
    cast.set(id, { voice, pitch: Math.min(1.8, Math.max(0.4, pitch * bend)), rate });
    if (voice) uses.set(voice, (uses.get(voice) ?? 0) + 1);
  }
}
synth?.addEventListener?.('voiceschanged', () => castVoices(castMembers));

export const voicesExist = () => synth !== undefined && synth.getVoices().length > 0;

// ---- Speaking ---------------------------------------------------------------------------------

let queue: Line[] = [];
let current: { line: Line; utterance: SpeechSynthesisUtterance; timer: number } | undefined;
const listeners = new Set<() => void>();
const changed = () => { duck(current !== undefined); listeners.forEach((l) => l()); };

/** What is being read out now: the key it was started with. */
export const useSpeaking = () => useSyncExternalStore((l) => { listeners.add(l); return () => { listeners.delete(l); }; }, () => current?.line.key ?? queue[0]?.key);

const sentences = (text: string) => text.replaceAll('…', '...').split(/(?<!\b(?:Dr|Mr|Mrs|Ms|St|Prof))(?<=[.!?]["”’']*)\s+|\n+/).map((s) => s.trim()).filter(Boolean);

function next() {
  if (current || !synth) return;
  const line = queue.shift();
  if (!line) { changed(); return; }
  const part = cast.get(line.who) ?? cast.get('narrator');
  const utterance = new SpeechSynthesisUtterance(line.text);
  utterance.lang = part?.voice?.lang ?? 'en-GB';
  if (part?.voice) utterance.voice = part.voice;
  utterance.pitch = part?.pitch ?? 1;
  utterance.rate = part?.rate ?? 1;
  const done = () => {
    if (current?.utterance !== utterance) return;
    clearTimeout(current.timer);
    current = undefined;
    next();
  };
  utterance.onend = done;
  utterance.onerror = done;
  // Some browsers forget to say that they have finished.
  const timer = window.setTimeout(() => { if (current?.utterance === utterance) { synth.cancel(); done(); } }, 6000 + line.text.length * 130);
  current = { line, utterance, timer };
  changed();
  synth.speak(utterance);
}

export function hush() {
  queue = [];
  followed = undefined;
  if (current) { clearTimeout(current.timer); current = undefined; }
  synth?.cancel();
  changed();
}

/** Reads something out, in place of whatever was being said. */
export function say(key: string, text: string, who = 'narrator') {
  if (!audioSettings().voices) return;
  hush();
  queue = sentences(text).map((s) => ({ key, who, text: s }));
  next();
}

const read = new Set<string>();
/** Reads something out the first time it is opened, and not on every visit. */
export function sayOnce(key: string, text: string) {
  if (!audioSettings().voices || read.has(key)) return;
  read.add(key);
  // A suspect in the middle of a confession gets to finish.
  if (current?.line.key.startsWith('turn:')) queue.push(...sentences(text).map((s) => ({ key, who: 'narrator', text: s })));
  else say(key, text);
}

/** Stops one thing being read, and leaves anything else alone. */
export function hushOnly(key: string) {
  queue = queue.filter((l) => l.key !== key);
  if (current?.line.key === key) hush(); else changed();
}

let followed: { key: string; length: number } | undefined;
/** Speaks a reply while it is still arriving, one finished sentence at a time. */
export function follow(key: string, who: string, text: string, finished: boolean) {
  if (!audioSettings().voices) return;
  if (followed?.key !== key) { hush(); followed = { key, length: 0 }; }
  const fresh = text.slice(followed.length);
  const end = finished ? fresh.length : (/^[\s\S]*(?<!\b(?:Dr|Mr|Mrs|Ms|St|Prof))[.!?…]["”’']*(?=\s)/.exec(fresh)?.[0].length ?? 0);
  if (!end) return;
  followed.length += end;
  queue.push(...sentences(fresh.slice(0, end)).map((s) => ({ key, who, text: s })));
  next();
}

export function startVoices() {
  if (!synth) return;
  // An iPhone only lets a page speak by itself after it has spoken once in answer to a touch.
  let ready = false;
  document.addEventListener('click', () => {
    if (ready || !audioSettings().voices) return;
    ready = true;
    if (synth.speaking) return;
    const silent = new SpeechSynthesisUtterance(' ');
    silent.volume = 0;
    synth.speak(silent);
  });
  onAudioChange(() => { if (!audioSettings().voices && (current || queue.length)) hush(); });
  document.addEventListener('visibilitychange', () => { if (document.hidden) hush(); });
  window.addEventListener('pagehide', hush);
}
