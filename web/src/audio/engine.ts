import { effects, studio, type Effect, type Studio } from './effects';
import { Music, type Scene } from './music';
import { audioSettings, onAudioChange } from './settings';

let context: AudioContext | undefined;
let desk: Studio;
let music: Music;
let musicLevel: GainNode;
let quieten = false;
let scene: Scene = 'desk';

export function mixer(to: BaseAudioContext) {
  // Catches loud moments when several sounds land together.
  const limit = to.createDynamicsCompressor();
  limit.threshold.value = -8;
  limit.ratio.value = 12;
  limit.attack.value = 0.002;
  limit.connect(to.destination);
  const effectLevel = to.createGain();
  effectLevel.gain.value = 0.8;
  effectLevel.connect(limit);
  const level = to.createGain();
  level.connect(limit);
  return { effectLevel, musicLevel: level };
}

/** Browsers only allow sound that begins with a touch, so this runs on every tap until it takes. */
function wake() {
  const { effects: on, music: playing } = audioSettings();
  if (!on && !playing) return;
  if (!context) {
    // Without this, an iPhone with its silent switch on plays nothing.
    const session = (navigator as { audioSession?: { type: string } }).audioSession;
    if (session) session.type = 'playback';
    context = new AudioContext();
    const mix = mixer(context);
    desk = studio(context, mix.effectLevel);
    musicLevel = mix.musicLevel;
    musicLevel.gain.value = 0;
    music = new Music(context, musicLevel);
    music.scene = scene;
  }
  if (context.state !== 'running' && !document.hidden) void context.resume();
  mixMusic();
}

function mixMusic() {
  if (!context) return;
  const { music: on, musicVolume } = audioSettings();
  if (on) music.start(); else music.stop();
  musicLevel.gain.cancelScheduledValues(context.currentTime);
  musicLevel.gain.setTargetAtTime(on ? musicVolume * 0.6 * (quieten ? 0.3 : 1) : 0, context.currentTime, quieten || !on ? 0.25 : 1);
}

export function play(effect: Effect) {
  if (!audioSettings().effects) return;
  wake();
  // A sound asked for while the phone still holds audio back would arrive late and all at once.
  if (context!.state !== 'running') {
    const asked = performance.now();
    void context!.resume().then(() => { if (performance.now() - asked < 400) effects[effect](desk, context!.currentTime + 0.01); });
    return;
  }
  effects[effect](desk, context!.currentTime + 0.005);
}

/** The music steps back while someone is talking. */
export function duck(on: boolean) { quieten = on; mixMusic(); }

export function setScene(next: Scene) { scene = next; if (music) music.scene = next; }

/**
 * Listens for taps everywhere. A control names its sound with `data-sound`; anything else gets a plain tap.
 * `data-sound="none"` is for controls that make their own sound.
 */
export function startAudio() {
  document.addEventListener('click', (e) => {
    wake();
    const control = (e.target as Element).closest<HTMLElement>('[data-sound], button, a, summary, input[type=radio], input[type=checkbox]');
    if (!control) return;
    const effect = control.dataset.sound ?? 'tap';
    if (effect in effects) play(effect as Effect);
  }, true);
  for (const touch of ['pointerup', 'touchend', 'keydown']) document.addEventListener(touch, wake, { capture: true, passive: true });
  document.addEventListener('visibilitychange', () => {
    if (!context) return;
    if (document.hidden) void context.suspend(); else void context.resume();
  });
  onAudioChange(() => { wake(); mixMusic(); });
}
