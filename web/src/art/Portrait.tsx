import type { Look, Mood } from '../types';

const ink = '#241c14';
const skins = ['#e8c9a2', '#e2bd92', '#d3a577', '#b07d52', '#8a5b3a', '#5f3d28'];
const hairs = { black: '#2a221d', brown: '#553823', auburn: '#7d3f22', grey: '#8d857a', white: '#cfc7b6' };

const faces = {
  oval: 'M64 94C64 60 80 46 100 46s36 14 36 48c0 32-16 58-36 58S64 126 64 94Z',
  square: 'M62 92C62 60 78 46 100 46s38 14 38 46l-2 27c-2 19-18 33-36 33s-34-14-36-33Z',
  long: 'M66 92C66 58 80 44 100 44s34 14 34 48c0 38-15 68-34 68S66 130 66 92Z',
  round: 'M59 98C59 62 77 48 100 48s41 14 41 50c0 32-19 53-41 53S59 130 59 98Z',
};

/** Hair behind the head, then in front of it. */
const hairShapes: Record<Look['hair'], [string, string]> = {
  cropped: ['', 'M62 92C58 56 76 36 102 36c26 0 40 18 36 56-3-6-4-14-6-20-10-2-18-8-24-14-10 8-26 12-38 13-3 6-5 14-8 21Z'],
  sidePart: ['', 'M61 94C54 54 78 34 104 35c28 1 40 24 35 59-3-8-5-16-9-22-18-1-32-8-41-18-3 9-12 15-20 18-4 7-6 15-8 22Z'],
  receding: ['', 'M61 98c-4-18-1-36 9-47-1 12-2 20-4 28-1 7-3 13-5 19ZM139 98c4-18 1-36-9-47 1 12 2 20 4 28 1 7 3 13 5 19ZM72 49c14-13 42-13 56 0-16-6-40-6-56 0Z'],
  bun: ['M100 12c15 0 24 9 24 20s-9 18-24 18-24-7-24-18 9-20 24-20Z', 'M61 96C54 56 74 37 100 37s46 19 39 59c-4-18-14-34-39-40-25 6-35 22-39 40Z'],
  waves: ['M56 134C42 88 52 34 100 33c48 1 58 55 44 101 8 12 2 24-10 24H66c-12 0-18-12-10-24Z', 'M61 96C56 58 74 40 98 40c26 0 44 16 41 56-6-10-9-22-22-32-14 8-34 6-42 10-7 5-10 14-14 22Z'],
  bob: ['M54 142C46 84 56 34 100 33c44 1 54 51 46 109-8 6-18 6-24 2H78c-6 4-16 4-24-2Z', 'M60 100C54 58 74 38 100 38s46 20 40 62c-3-12-6-22-10-29-20 3-42 3-60 0-4 7-7 17-10 29Z'],
};

const outfits: Record<Look['outfit'], { colour: string; lines: string; front?: string; frontColour?: string }> = {
  workShirt: { colour: '#5b6257', lines: 'M84 172l16 20 16-20M100 192v48M126 206h20v18h-20zM60 196l8 44', front: 'M82 164l18 26-22 6-8-22ZM118 164l-18 26 22 6 8-22Z', frontColour: '#6d7568' },
  highCollar: { colour: '#3b3230', lines: 'M100 176v64M62 198l6 42M138 198l-6 42', front: 'M80 158h40l3 18H77Z', frontColour: '#d9cdb2' },
  turtleneck: { colour: '#26302f', lines: 'M80 166c12 5 28 5 40 0M79 174c13 5 29 5 42 0M58 200l8 40M142 200l-8 40', front: 'M80 154c12 6 28 6 40 0l3 24c-14 6-32 6-46 0Z', frontColour: '#313d3b' },
  suitAndTie: { colour: '#3a3330', lines: 'M82 168l14 40M118 168l-14 40M58 200l8 40M142 200l-8 40', front: 'M82 162l18 14 18-14-6 78H88Z', frontColour: '#dccfb2' },
  shawl: { colour: '#5a3a33', lines: 'M70 182c12 18 20 34 26 58M130 182c-12 18-20 34-26 58M56 206c10 8 18 20 22 34M144 206c-10 8-18 20-22 34', front: 'M82 164c6 10 12 16 18 20 6-4 12-10 18-20l4 14-22 26-22-26Z', frontColour: '#cbb994' },
};

/** How each state sits on the face: brows, lids, gaze, mouth and the set of the head. */
const expressions = {
  composed: { inner: 0, outer: 0, open: 1, gaze: [0, 0], tilt: 0, mouth: 'M88 134c7 2 17 2 24 0', open2: '' },
  thinking: { inner: -2, outer: -1, open: 0.8, gaze: [-3, 2], tilt: -2, mouth: 'M89 135c7 0 15 1 21-1', open2: '' },
  defensive: { inner: 5, outer: -2, open: 0.68, gaze: [0, 0], tilt: 2.5, mouth: 'M88 136c6-3 18-3 24 0', open2: 'M86 139c-2-1-2-3-1-5M114 139c2-1 2-3 1-5' },
  shaken: { inner: -6, outer: 3, open: 1.18, gaze: [3, 1], tilt: -3, mouth: 'M90 136c4-2 6 1 10-1s6 1 10-1', open2: 'M96 143c3 1 5 1 8 0' },
  exposed: { inner: -7, outer: 5, open: 0.55, gaze: [0, 4], tilt: -5, mouth: 'M90 139c5-5 15-5 20 0', open2: 'M85 142c-2-2-2-4 0-6M115 142c2-2 2-4 0-6' },
} as const;

export type Expression = keyof typeof expressions;
const words: Record<Mood, string> = { composed: 'composed', defensive: 'defensive', shaken: 'shaken', exposed: 'caught out' };

export function Portrait({ look, mood, name, thinking = false, className = '' }:
  { look: Look; mood: Mood; name: string; thinking?: boolean; className?: string }) {
  const e = expressions[thinking && mood === 'composed' ? 'thinking' : mood];
  const skin = skins[look.skin] ?? skins[2]!;
  const hair = hairs[look.hairColour];
  const [back, front] = hairShapes[look.hair];
  const outfit = outfits[look.outfit];
  const face = faces[look.face];
  const drop = look.face === 'long' ? 5 : 0;
  const clip = `face-${look.face}`;

  return (
    <svg className={`portrait ${className}`} viewBox="0 0 200 240" preserveAspectRatio="xMidYMin slice" role="img" aria-label={`${name}, ${thinking ? 'thinking' : words[mood]}`}>
      <defs>
        <clipPath id={clip}><path d={face} /></clipPath>
        <linearGradient id="wash" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0" stopColor="#b9a47a" /><stop offset=".55" stopColor="#93805c" /><stop offset="1" stopColor="#5f5039" />
        </linearGradient>
        <pattern id="hatch" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(38)">
          <path d="M0 0v7" stroke={ink} strokeWidth="1" opacity=".5" />
        </pattern>
      </defs>
      <rect width="200" height="240" fill="url(#wash)" />
      <path d="M0 0h70C40 50 30 130 44 240H0Z" fill="url(#hatch)" opacity=".5" />
      <path d="M200 40c-26 40-34 120-26 200h26Z" fill="url(#hatch)" opacity=".28" />

      <g className="bust" stroke={ink} strokeWidth="2.2" strokeLinejoin="round" strokeLinecap="round">
        <path d="M22 240c2-38 22-58 58-68h40c36 10 56 30 58 68Z" fill={outfit.colour} />
        <path d="M22 240c2-38 22-58 58-68l6 2c-22 14-34 36-36 66Z" fill={ink} opacity=".32" stroke="none" />
        <g className="head" style={{ transform: `rotate(${e.tilt}deg)` }}>
          {back && <path d={back} fill={hair} />}
          <path d="M84 138v30c8 14 24 14 32 0v-30Z" fill={skin} />
          <path d="M84 146c10 12 24 14 32 6v12c-8 8-24 4-32-6Z" fill={ink} opacity=".38" stroke="none" />
          <path d="M65 96c-8-5-12 2-9 11 2 7 7 11 11 9ZM135 96c8-5 12 2 9 11-2 7-7 11-11 9Z" fill={skin} />
          <path d={face} fill={skin} />

          <g clipPath={`url(#${clip})`} stroke="none">
            {/* The lamp is up and to the right, so the left of the face falls into shadow. */}
            <path d="M50 30h34c-9 22-8 40-3 56 5 14-3 24 4 40 4 12 9 22 15 40H50Z" fill={ink} opacity=".27" />
            <path d="M50 30h20c-6 30-4 66 6 96 3 14 8 26 14 40H50Z" fill="url(#hatch)" opacity=".55" />
            <path d="M118 62c10 6 15 18 14 34-5-14-9-24-14-34ZM112 104c8 0 14 3 17 8-6 4-13 3-17-8Z" fill="#fff3d6" opacity=".3" />
            <path d="M74 88c6-6 16-6 22 0l-2 9H76ZM104 88c6-6 16-6 22 0l-2 9h-18Z" fill={ink} opacity=".16" />
          </g>
          <path d={face} fill="none" />

          {look.facialHair === 'beard' && (
            <path d={`M64 108c4 8 8 12 14 14 6-3 12-4 22-3 10-1 16 0 22 3 6-2 10-6 14-14 2 ${26 + drop}-12 ${54 + drop}-36 ${54 + drop}s-38-${28}-36-${54 + drop}Z`} fill={hair} />
          )}

          {([84, 116] as const).map((x, i) => {
            const side = i === 0 ? 1 : -1;
            return (
              <g key={x}>
                <g className="eye" style={{ transform: `scaleY(${e.open})`, transformOrigin: `${x}px 98px` }}>
                  <path d={`M${x - 9} 99c4-7 14-7 18 0-4 5-14 5-18 0Z`} fill="#efe4cb" strokeWidth="1.2" />
                  <g className="gaze" style={{ transform: `translate(${e.gaze[0]}px, ${e.gaze[1]}px)` }}>
                    <circle cx={x} cy="98.4" r="3.7" fill={ink} stroke="none" /><circle cx={x + 1.3} cy="97" r="1.1" fill="#f6ecd4" stroke="none" />
                  </g>
                  <path d={`M${x - 10} 99c4-8 16-8 20 0`} fill="none" strokeWidth="2.6" />
                </g>
                <path className="brow" fill="none" stroke={look.hairColour === 'white' || look.hairColour === 'grey' ? '#5e564b' : ink} strokeWidth="4"
                  d={`M${x - 11 * side} ${87 + e.outer}Q${x - 1 * side} ${82 + (e.inner + e.outer) / 2} ${x + 9 * side} ${87 + e.inner}`} />
              </g>
            );
          })}

          <path d="M99 100c-2 8-6 15-6 19 2 4 9 4 13 1" fill="none" strokeWidth="2" />
          <path d="M93 119c2 5 10 5 13 1l-4 5c-3 1-6 0-9-6Z" fill={ink} opacity=".3" stroke="none" />

          <g style={{ transform: `translateY(${drop}px)` }}>
            {look.facialHair === 'beard' && <path d="M84 134c8-7 24-7 32 0-2 9-30 9-32 0Z" fill={skin} strokeWidth="1.2" />}
            <path d={e.mouth} fill="none" strokeWidth="2.8" />
            {e.open2 && <path d={e.open2} fill="none" strokeWidth="1.5" />}
            {mood === 'composed' && <path d="M95 141c3 1 7 1 10 0" fill="none" strokeWidth="1.3" opacity=".6" />}
            {look.facialHair === 'moustache' && <path d="M80 133c3-9 14-10 20-5 6-5 17-4 20 5-7-2-14-2-20-1-6-1-13-1-20 1Z" fill={hair} strokeWidth="1.4" />}
          </g>

          {look.lined && <path d="M80 70c12-4 28-4 40 0M84 63c10-3 22-3 32 0M73 107c4 3 9 4 14 3M127 107c-4 3-9 4-14 3M82 122c-3 5-4 9-4 14M118 122c3 5 4 9 4 14" fill="none" strokeWidth="1.1" opacity=".55" />}
          {(mood === 'shaken' || mood === 'exposed') && (
            <path className="sweat" d="M130 72c4 6 5 9 2 11s-6-2-2-11Z" fill="#dfe6df" strokeWidth="1.2" />
          )}
          {front && <path d={front} fill={hair} />}
          <path d="M112 44c10 3 17 10 20 20M104 42c8 1 14 5 19 10" fill="none" stroke="#fff3d6" strokeWidth="1.6" opacity=".28" />
          {look.glasses && (
            <g fill="#fff6dd" fillOpacity=".12" strokeWidth="2.4">
              <circle cx="84" cy="99" r="13.5" /><circle cx="116" cy="99" r="13.5" />
              <path d="M97 97c2-2 4-2 6 0M70.500 96l-7-3M129.500 96l7-3" fill="none" /><path d="M110 91l-3 7M78 91l-3 7" stroke="#fff6dd" strokeWidth="1.6" opacity=".7" />
            </g>
          )}
        </g>
        {outfit.front && <path d={outfit.front} fill={outfit.frontColour} />}
        {look.outfit === 'suitAndTie' && <path d="M95 178h10l3 8-3 54H95l-3-54Z" fill="#6e2a20" />}
        <path d={outfit.lines} fill="none" strokeWidth="1.8" />
      </g>
    </svg>
  );
}
