/** Three small sounds made on the spot. Off unless the player turns them on. */
const key = 'sound';
let context: AudioContext | undefined;

export const soundOn = () => { try { return localStorage.getItem(key) === 'on'; } catch { return false; } };
export function setSound(on: boolean) {
  try { localStorage.setItem(key, on ? 'on' : 'off'); } catch { /* Private browsing. */ }
  if (on) play('paper');
}

export function play(sound: 'paper' | 'envelope' | 'strike') {
  if (!soundOn()) return;
  context ??= new AudioContext();
  void context.resume();
  const now = context.currentTime;

  if (sound === 'strike') {
    const tone = context.createOscillator();
    const level = context.createGain();
    tone.frequency.setValueAtTime(110, now);
    tone.frequency.exponentialRampToValueAtTime(42, now + 0.25);
    level.gain.setValueAtTime(0.5, now);
    level.gain.exponentialRampToValueAtTime(0.001, now + 0.5);
    tone.connect(level).connect(context.destination);
    tone.start(now);
    tone.stop(now + 0.5);
    return;
  }

  const length = sound === 'envelope' ? 0.45 : 0.18;
  const noise = context.createBuffer(1, context.sampleRate * length, context.sampleRate);
  const samples = noise.getChannelData(0);
  for (let i = 0; i < samples.length; i++) samples[i] = (Math.random() * 2 - 1) * Math.sin((Math.PI * i) / samples.length) ** 2;
  const source = context.createBufferSource();
  source.buffer = noise;
  const filter = context.createBiquadFilter();
  filter.type = 'bandpass';
  filter.frequency.setValueAtTime(2600, now);
  filter.frequency.linearRampToValueAtTime(1400, now + length);
  const level = context.createGain();
  level.gain.value = 0.18;
  source.connect(filter).connect(level).connect(context.destination);
  source.start();
}
