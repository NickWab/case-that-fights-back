/**
 * An original piece, played live: slow D minor, a soft pad, a plucked bass, a far-off vibraphone and, in the
 * interview room, a clock. It is written out rather than random, but leaves out different notes each time round.
 */
const beat = 60 / 63;
const barLength = beat * 4;
const pitch = (midi: number) => 440 * 2 ** ((midi - 69) / 12);

interface Bar { bass: number; pad: number[] }
const bars: Bar[] = [
  { bass: 38, pad: [57, 62, 65, 76] },   // Dm9
  { bass: 36, pad: [57, 62, 65, 72] },   // Dm7/C
  { bass: 34, pad: [58, 62, 65, 69] },   // Bbmaj7
  { bass: 31, pad: [58, 62, 64, 67] },   // Gm6
  { bass: 38, pad: [57, 62, 65, 69] },   // Dm
  { bass: 39, pad: [58, 62, 67, 70] },   // Ebmaj7
  { bass: 33, pad: [55, 61, 64, 70] },   // A7b9
  { bass: 33, pad: [57, 61, 64, 67] },   // A7
];

/** Beat within the eight bars, then the note. */
type Line = [number, number][];
const lines: Line[] = [
  [[2, 81], [3, 77], [4, 76], [7, 72], [10, 74], [13, 70], [14, 69], [18, 81], [19.5, 82], [20, 79], [24.5, 76], [26, 73], [28, 74]],
  [],
  [[1, 74], [2, 77], [3.5, 76], [6, 81], [9, 77], [11, 74], [12.5, 76], [17, 69], [18, 74], [20, 75], [22, 74], [25, 73], [27, 70], [29.5, 69]],
  [[8, 86], [11.5, 81], [20, 87], [23, 82], [28, 85]],
];

export type Scene = 'desk' | 'room';

export class Music {
  scene: Scene = 'desk';
  private readonly wet: ConvolverNode;
  private readonly dry: GainNode;
  private timer = 0;
  private next = 0;
  private bar = 0;

  constructor(private readonly context: BaseAudioContext, out: AudioNode) {
    this.dry = context.createGain();
    this.dry.connect(out);
    this.wet = context.createConvolver();
    this.wet.buffer = hall(context);
    const send = context.createGain();
    send.gain.value = 0.5;
    this.dry.connect(send).connect(this.wet).connect(out);
  }

  start() {
    if (this.timer) return;
    this.next = this.context.currentTime + 0.15;
    this.timer = setInterval(() => this.ahead(), 500);
    this.ahead();
  }

  stop() { clearInterval(this.timer); this.timer = 0; }

  /** Writes the next bar shortly before it is due. */
  private ahead() {
    // After the phone has slept, carry on from now instead of catching up.
    if (this.next < this.context.currentTime) this.next = this.context.currentTime + 0.1;
    while (this.next < this.context.currentTime + 2) this.playBar();
  }

  /** Plays one bar and moves on. Also used to write the piece out for a preview. */
  playBar(start = this.next) {
    const place = this.bar % bars.length;
    const round = Math.floor(this.bar / bars.length);
    const { bass, pad } = bars[place]!;
    const room = this.scene === 'room';

    for (const [i, midi] of pad.entries()) this.pad(start + i * 0.05, pitch(midi), 0.034);
    this.pluck(start, pitch(bass), 0.3);
    if (room || place % 2 === 1) this.pluck(start + beat * 2, pitch(place % 2 ? bass + 12 : bass + 7), 0.17);
    if (room) for (let i = 0; i < 4; i++) this.tick(start + i * beat, i % 2 ? 0.02 : 0.03);

    for (const [at, midi] of lines[round % lines.length]!) {
      if (Math.floor(at / 4) !== place || Math.random() < (room ? 0.6 : 0.1)) continue;
      this.bell(start + (at % 4) * beat + Math.random() * 0.03, pitch(midi), room ? 0.045 : 0.075);
    }
    this.bar++;
    this.next = start + barLength;
  }

  private swell(start: number, rise: number, length: number, loud: number) {
    const level = this.context.createGain();
    level.gain.setValueAtTime(0, start);
    level.gain.linearRampToValueAtTime(loud, start + rise);
    level.gain.setTargetAtTime(0, start + length * 0.7, length * 0.14);
    level.connect(this.dry);
    return level;
  }

  private tone(start: number, length: number, frequency: number, wave: OscillatorType, to: AudioNode, detune = 0) {
    const tone = this.context.createOscillator();
    tone.type = wave;
    tone.frequency.value = frequency;
    tone.detune.value = detune;
    tone.connect(to);
    tone.start(start);
    tone.stop(start + length);
    return tone;
  }

  private pad(start: number, frequency: number, loud: number) {
    const length = barLength * 1.7;
    const soft = this.context.createBiquadFilter();
    soft.type = 'lowpass';
    soft.frequency.setValueAtTime(420, start);
    soft.frequency.linearRampToValueAtTime(1000, start + barLength * 0.5);
    soft.frequency.linearRampToValueAtTime(380, start + length);
    soft.connect(this.swell(start, 1.5, length, loud));
    this.tone(start, length, frequency, 'sawtooth', soft, -7);
    this.tone(start, length, frequency, 'sawtooth', soft, 7);
  }

  private pluck(start: number, frequency: number, loud: number) {
    const level = this.context.createGain();
    level.gain.setValueAtTime(0.0001, start);
    level.gain.exponentialRampToValueAtTime(loud, start + 0.015);
    level.gain.exponentialRampToValueAtTime(0.0001, start + 2.2);
    level.connect(this.dry);
    this.tone(start, 2.3, frequency, 'triangle', level);
    // Phone speakers cannot play the lowest octave, so it is hinted at from above.
    const above = this.context.createGain();
    above.gain.value = 0.35;
    above.connect(level);
    this.tone(start, 2.3, frequency * 2, 'triangle', above);
  }

  private bell(start: number, frequency: number, loud: number) {
    for (const [ratio, share, length] of [[1, 1, 3.2], [4, 0.18, 1.1], [2, 0.12, 2]] as const) {
      const level = this.context.createGain();
      level.gain.setValueAtTime(0.0001, start);
      level.gain.exponentialRampToValueAtTime(loud * share, start + 0.01);
      level.gain.exponentialRampToValueAtTime(0.0001, start + length);
      level.connect(this.dry);
      this.tone(start, length + 0.05, frequency * ratio, 'sine', level);
    }
  }

  private tick(start: number, loud: number) {
    const level = this.context.createGain();
    level.gain.setValueAtTime(loud, start);
    level.gain.exponentialRampToValueAtTime(0.0001, start + 0.04);
    level.connect(this.dry);
    this.tone(start, 0.05, 1900, 'square', level);
  }
}

/** The echo of a large, dark room. */
function hall(context: BaseAudioContext) {
  const length = Math.floor(context.sampleRate * 2.8);
  const buffer = context.createBuffer(2, length, context.sampleRate);
  for (let side = 0; side < 2; side++) {
    const samples = buffer.getChannelData(side);
    let dull = 0;
    for (let i = 0; i < length; i++) {
      dull += (Math.random() * 2 - 1 - dull) * 0.32;
      samples[i] = dull * (1 - i / length) ** 3;
    }
  }
  return buffer;
}
