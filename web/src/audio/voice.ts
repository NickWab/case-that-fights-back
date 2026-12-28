import { useSyncExternalStore } from 'react';
import type { Suspect } from '../types';
import { duck, playSpeech } from './engine';
import { audioSettings, onAudioChange } from './settings';

/**
 * Speech is made by the game's own computer when it can. Otherwise it uses the voices that come with the phone
 * or browser, which differ from one device to the next.
 */
const synth: SpeechSynthesis | undefined = window.speechSynthesis;

interface Part { voice?: SpeechSynthesisVoice; pitch: number; rate: number; natural: string; pace: number }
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

/** The computer's voices, lowest first. The narrator has one that nobody else is given while there are others. */
const naturalNarrator = 'george';
const naturalVoices = { deep: ['lewis', 'daniel', 'fable', 'michael'], light: ['isabella', 'emma', 'lily', 'alice'] };

/** Everyone gets a natural voice of the right depth. Lower-pitched people get lower voices. */
export function castNatural(suspects: Pick<Suspect, 'id' | 'voice'>[]) {
  const chosen = new Map<string, string>();
  for (const kind of ['deep', 'light'] as const) {
    const people = suspects.filter((s) => s.voice.kind === kind).sort((a, b) => a.voice.pitch - b.voice.pitch);
    // The last voice on each list is a spare, for when all four suspects are of one kind.
    const voices = naturalVoices[kind].slice(0, Math.max(3, people.length));
    // Spread across the range, so that two people sound as different as they can.
    people.forEach((s, i) => chosen.set(s.id, voices[people.length < 2 ? 1 : Math.round((i * (voices.length - 1)) / (people.length - 1))]!));
  }
  return chosen;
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
  const natural = castNatural(suspects);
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
    cast.set(id, { voice, pitch: Math.min(1.8, Math.max(0.4, pitch * bend)), rate, natural: natural.get(id) ?? naturalNarrator, pace: rate });
    if (voice) uses.set(voice, (uses.get(voice) ?? 0) + 1);
  }
}
synth?.addEventListener?.('voiceschanged', () => castVoices(castMembers));

export const voicesExist = () => synth !== undefined && synth.getVoices().length > 0;

// ---- The computer's voices ---------------------------------------------------------------------

export interface NaturalStatus { state: 'off' | 'downloading' | 'starting' | 'ready' | 'failed'; percent: number }
let natural: NaturalStatus = { state: 'off', percent: 0 };
let asking = false;
const watchers = new Set<() => void>();
export const useNatural = () => useSyncExternalStore((l) => { watchers.add(l); return () => { watchers.delete(l); }; }, () => natural);

/** Asks how the computer's voices are coming along, until they are ready or known not to be. */
async function watchNatural() {
  if (asking || !audioSettings().voices) return;
  asking = true;
  while (audioSettings().voices) {
    try {
      const response = await fetch('/api/voices', { signal: AbortSignal.timeout(8000) });
      if (response.ok) { natural = (await response.json()) as NaturalStatus; watchers.forEach((l) => l()); }
    } catch { /* Out of reach for now. */ }
    if (natural.state === 'ready' || natural.state === 'off' || natural.state === 'failed') break;
    await new Promise((done) => setTimeout(done, 3000));
  }
  asking = false;
}

const fetched = new Map<Line, Promise<ArrayBuffer | undefined>>();
let wanted = new AbortController();
/** Gets a line ready ahead of time, so there is no gap before it is said. */
function fetchLine(line: Line) {
  if (natural.state !== 'ready') return undefined;
  let sound = fetched.get(line);
  if (!sound) {
    const part = cast.get(line.who) ?? cast.get('narrator');
    sound = fetch('/api/speech', {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, signal: AbortSignal.any([wanted.signal, AbortSignal.timeout(20000)]),
      body: JSON.stringify({ voice: part?.natural ?? naturalNarrator, pace: part?.pace ?? 0.95, text: spoken(line.text) }),
    }).then((r) => (r.ok ? r.arrayBuffer() : undefined)).catch(() => undefined);
    fetched.set(line, sound);
  }
  return sound;
}

const numbers = ['', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine', 'ten', 'eleven', 'twelve', 'thirteen', 'fourteen', 'fifteen', 'sixteen', 'seventeen', 'eighteen', 'nineteen'];
const tens = ['', '', 'twenty', 'thirty', 'forty', 'fifty'];
const inWords = (n: number) => (n < 20 ? numbers[n]! : `${tens[Math.floor(n / 10)]}${n % 10 ? `-${numbers[n % 10]}` : ''}`);

/** Writes things the way people say them: 21:07 becomes "nine oh seven". */
export function spoken(text: string) {
  return text.replace(/\b([0-3]\d):([0-5]\d)\b/g, (_, h: string, m: string) => {
    const [hour, minute] = [Number(h) % 24, Number(m)];
    if (hour === 0 && minute === 0) return 'midnight';
    const name = inWords(hour % 12 || 12);
    return minute === 0 ? `${name} o'clock` : minute < 10 ? `${name} oh ${numbers[minute]}` : `${name} ${inWords(minute)}`;
  }).replace(/\bDr\.?(?=\s[A-Z])/g, 'Doctor').replace(/\bProf\.?(?=\s[A-Z])/g, 'Professor').replace(/[“”]/g, '"').replaceAll('…', '...');
}

// ---- Speaking ---------------------------------------------------------------------------------

let queue: Line[] = [];
let current: { line: Line; stop: () => void } | undefined;
const listeners = new Set<() => void>();
const changed = () => { duck(current !== undefined); listeners.forEach((l) => l()); };

/** What is being read out now: the key it was started with. */
export const useSpeaking = () => useSyncExternalStore((l) => { listeners.add(l); return () => { listeners.delete(l); }; }, () => current?.line.key ?? queue[0]?.key);

/** One sentence at a time. A long one is broken at a pause near its middle, so the first words are not kept waiting. */
export function sentences(text: string) {
  return text.replaceAll('…', '...').split(/(?<!\b(?:Dr|Mr|Mrs|Ms|St|Prof))(?<=[.!?]["”’']*)\s+|\n+/).map((s) => s.trim()).filter(Boolean).flatMap(shorten);
}

function shorten(sentence: string): string[] {
  if (sentence.length <= 170) return [sentence];
  const pauses = [...sentence.matchAll(/[,;:–—]\s/g)].map((m) => m.index + 1);
  const middle = pauses.filter((p) => p > 40 && p < sentence.length - 40).sort((a, b) => Math.abs(a - sentence.length / 2) - Math.abs(b - sentence.length / 2))[0]
    ?? sentence.lastIndexOf(' ', sentence.length / 2);
  return middle > 0 ? [...shorten(sentence.slice(0, middle).trim()), ...shorten(sentence.slice(middle).trim())] : [sentence];
}

function next() {
  if (current) return;
  const line = queue.shift();
  if (!line) { changed(); return; }
  const mine = { line, stop: () => {} };
  current = mine;
  changed();
  const done = () => {
    if (current !== mine) return;
    mine.stop();
    fetched.delete(line);
    current = undefined;
    next();
  };
  const sound = fetchLine(line);
  if (!sound) { mine.stop = speakOnPhone(line, done); return; }
  void (async () => {
    const wav = await sound;
    if (current !== mine) return;
    queue.slice(0, 2).forEach(fetchLine);
    let pause = 0;
    // A breath between sentences.
    const stop = wav && await playSpeech(wav, () => { pause = window.setTimeout(done, 160); }).catch(() => undefined);
    if (current !== mine) { stop?.(); return; }
    mine.stop = stop ? () => { clearTimeout(pause); stop(); } : speakOnPhone(line, done);
  })();
}

/** Uses the phone's own voices. Returns a way to stop. */
function speakOnPhone(line: Line, done: () => void): () => void {
  if (!synth) { queueMicrotask(done); return () => {}; }
  const part = cast.get(line.who) ?? cast.get('narrator');
  const utterance = new SpeechSynthesisUtterance(spoken(line.text));
  utterance.lang = part?.voice?.lang ?? 'en-GB';
  if (part?.voice) utterance.voice = part.voice;
  utterance.pitch = part?.pitch ?? 1;
  utterance.rate = part?.rate ?? 1;
  let over = false;
  const finish = () => { if (!over) { over = true; clearTimeout(timer); done(); } };
  utterance.onend = finish;
  utterance.onerror = finish;
  // Some browsers forget to say that they have finished.
  const timer = window.setTimeout(() => { synth.cancel(); finish(); }, 6000 + line.text.length * 130);
  synth.speak(utterance);
  return () => { if (!over) { over = true; clearTimeout(timer); synth.cancel(); } };
}

export function hush() {
  queue = [];
  followed = undefined;
  fetched.clear();
  // Lines nobody will hear must not hold up the next one.
  wanted.abort();
  wanted = new AbortController();
  const speaking = current;
  current = undefined;
  speaking?.stop();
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
  queue.slice(0, 2).forEach(fetchLine);
  next();
}

export function startVoices() {
  void watchNatural();
  onAudioChange(() => { void watchNatural(); if (!audioSettings().voices && (current || queue.length)) hush(); });
  document.addEventListener('visibilitychange', () => { if (document.hidden) hush(); else void watchNatural(); });
  window.addEventListener('pagehide', hush);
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
}
