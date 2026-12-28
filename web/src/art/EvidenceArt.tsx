import type { ReactNode } from 'react';
import type { Kind } from '../types';

const ink = '#241c14';
const paper = '#efe3c6';
const brass = '#b98a3c';
const writing = (x: number, y: number, widths: number[], gap = 9) =>
  widths.map((w, i) => `M${x} ${y + i * gap}q${w / 6} -3 ${w / 3} 0t${w / 3} 0t${w / 3} 0`).join('');

/** Where to look closer on each drawing, as positions on its 240 by 180 canvas. */
export const spots: Record<Kind, [number, number][]> = {
  watch: [[120, 88], [152, 122], [98, 62]],
  key: [[84, 78], [172, 104], [128, 92]],
  photoPlate: [[74, 52], [168, 136], [120, 92]],
  receipt: [[104, 66], [150, 134], [120, 100]],
  starPlate: [[150, 70], [82, 142], [70, 60]],
  burnedPage: [[106, 66], [158, 132], [80, 104]],
  prints: [[70, 128], [178, 124], [120, 80]],
  weight: [[84, 116], [178, 70], [122, 46]],
  scoreSheet: [[108, 54], [136, 112], [84, 140]],
  letter: [[112, 84], [152, 134], [80, 50]],
};

const drawings: Record<Kind, ReactNode> = {
  watch: (
    <>
      <path d="M94 34l6-34h40l6 34ZM94 142l6 38h40l6-38Z" fill="#5b3a25" /><path d="M104 10h32M104 20h32M104 160h32M104 170h32" strokeDasharray="4 4" strokeWidth="1.4" />
      <circle cx="120" cy="88" r="58" fill={brass} /><circle cx="120" cy="88" r="49" fill={paper} /><rect x="178" y="82" width="10" height="12" rx="2" fill={brass} />
      <path d="M120 44v8M120 124v8M76 88h8M156 88h8M142 50l-4 7M98 50l4 7M142 126l-4-7M98 126l4-7M82 66l7 4M158 66l-7 4M82 110l7-4M158 110l-7-4" strokeWidth="2.4" />
      <path d="M120 88L92 74M120 88l-36 22" strokeWidth="4" /><circle cx="120" cy="88" r="4" fill={ink} />
      <path d="M152 122l-20-24-8-34 12-20M132 98l28-10M132 98l-14 32 4 10M124 64l-28-18" stroke="#fffaf0" strokeWidth="2.4" fill="none" /><path d="M152 122l-20-24-8-34 12-20M132 98l28-10M132 98l-14 32" strokeWidth=".9" fill="none" />
    </>
  ),
  key: (
    <>
      <path d="M60 78c-26-34-14-62 22-54 30 8 24 34 2 40" fill="none" stroke="#8a8272" strokeWidth="3" />
      <g transform="rotate(14 120 90)">
        <circle cx="78" cy="90" r="24" fill="#8f8a80" /><circle cx="78" cy="90" r="12" fill="#cdbb92" />
        <path d="M102 84h92v12h-8v18h-12v-12h-6v12h-12V96h-54Z" fill="#8f8a80" /><path d="M106 88h84" stroke="#d8d2c4" strokeWidth="2" />
      </g>
    </>
  ),
  photoPlate: (
    <>
      <g transform="rotate(-5 120 90)"><rect x="42" y="26" width="120" height="126" fill="#cdb27c" /><path d={writing(54, 44, [84, 60], 11)} fill="none" strokeWidth="1.8" /></g>
      <g transform="rotate(6 140 100)">
        <rect x="88" y="42" width="112" height="112" fill="#1c2629" /><rect x="94" y="48" width="100" height="100" fill="#2b3a3d" strokeWidth="1" />
        <g fill="#efe3c6" stroke="none"><circle cx="112" cy="70" r="2" /><circle cx="176" cy="62" r="1.6" /><circle cx="168" cy="96" r="2.2" /><circle cx="108" cy="116" r="1.5" /><circle cx="128" cy="134" r="2" /><circle cx="184" cy="128" r="1.4" /><circle cx="136" cy="92" r="4.2" /><path d="M138 90l34 22-32-14Z" opacity=".6" /></g>
        <circle cx="140" cy="94" r="15" fill="none" stroke="#d2553f" strokeWidth="2" /><path d="M100 54l24 0-30 44Z" fill="#fff" opacity=".1" stroke="none" />
      </g>
    </>
  ),
  receipt: (
    <g transform="rotate(-4 120 90)">
      <path d="M70 12l8 5 9-5 8 5 9-5 8 5 9-5 8 5 9-5 8 5 9-5 8 5 9-5v154l-9 6-8-6-9 6-8-6-9 6-8-6-9 6-8-6-9 6-8-6-9 6-8-6Z" fill={paper} />
      <g fill="none" strokeWidth="2.2"><circle cx="106" cy="36" r="5" /><circle cx="122" cy="36" r="5" /><circle cx="114" cy="46" r="5" /></g>
      <path d={writing(82, 66, [70, 54, 66], 13)} fill="none" strokeWidth="1.8" /><path d="M82 108h74M82 113h74" strokeWidth="1.4" /><path d={writing(120, 132, [36], 9)} fill="none" strokeWidth="2.6" />
      <path d="M72 60l84 30-60 20 58 40" fill="none" stroke="#8f7c55" strokeWidth="1.5" opacity=".8" />
    </g>
  ),
  starPlate: (
    <g transform="rotate(3 120 90)">
      <rect x="40" y="16" width="160" height="148" fill="#161f22" /><rect x="48" y="24" width="144" height="110" fill="#22302f" strokeWidth="1" />
      <g stroke="#efe3c6" fill="none" strokeWidth="2.6"><path d="M66 50q12 4 26 2M98 84q12 4 26 2M142 56q12 4 26 2M74 112q12 4 26 2M150 104q12 4 26 2M126 118q12 4 26 2M108 38q12 4 26 2" opacity=".75" /></g>
      <g fill="#fffbe9" stroke="none"><circle cx="66" cy="50" r="3" /><circle cx="98" cy="84" r="3.600" /><circle cx="142" cy="56" r="3" /><circle cx="74" cy="112" r="2.6" /><circle cx="150" cy="104" r="3.200" /><circle cx="126" cy="118" r="2.6" /><circle cx="108" cy="38" r="2.4" /></g>
      <rect x="48" y="138" width="74" height="20" fill={paper} strokeWidth="1" /><path d={writing(54, 149, [58])} fill="none" strokeWidth="1.6" />
    </g>
  ),
  burnedPage: (
    <>
      <ellipse cx="120" cy="156" rx="98" ry="16" fill="#3a332b" stroke="none" opacity=".55" />
      <path d="M58 22l104 8 6 30-8 10 12 16-14 14 6 18-22 12-12 20-18-8-14 12-20-14-18 6 4-34-10-14 8-20-10-18Z" fill="#2c2119" />
      <path d="M62 26l94 8 4 26-10 10 10 16-14 12 4 14-20 12-12 16-14-8-14 8-18-12-12 2 4-28-8-14 6-18Z" fill="#7a4d25" strokeWidth="1" /><path d="M66 30l84 7 2 22-10 10 8 14-14 12 2 12-20 10-10 12-12-6-12 4-14-10 2-24-8-14 6-20Z" fill="#e6d3a6" strokeWidth="1" />
      <path d={writing(76, 50, [64, 56, 60, 40], 14)} fill="none" strokeWidth="1.8" />
      <g fill="#2c2119" stroke="none"><circle cx="160" cy="140" r="6" /><circle cx="176" cy="150" r="4" /><circle cx="146" cy="152" r="4" /><path d="M62 150l12-8 6 10Z" /></g>
    </>
  ),
  prints: (
    <>
      <path d="M8 22q112 16 224 0" fill="none" stroke="#8a8272" strokeWidth="3" />
      {[30, 98, 166].map((x, i) => (
        <g key={x} transform={`rotate(${[-3, 1, 4][i]} ${x + 24} 30)`}>
          <rect x={x} y="30" width="50" height="116" fill="#d8dcd0" /><path d={`M${x + 8} 66a17 17 0 0 1 34 0ZM${x + 8} 72h34M${x + 25} 44v40M${x + 10} 96h30M${x + 10} 104h22`} fill="none" stroke="#2f4a55" strokeWidth="1.8" />
          <path d={writing(x + 8, 132, [28])} fill="none" strokeWidth="1.8" /><rect x={x + 19} y="18" width="10" height="20" rx="2" fill="#b98f5a" />
        </g>
      ))}
    </>
  ),
  weight: (
    <>
      <path d="M150 20h64v96h-64z" fill="#6a4c30" /><path d="M160 40h44v58h-44z" fill="none" stroke="#d9c79f" strokeWidth="2.4" strokeDasharray="5 4" /><circle cx="182" cy="32" r="3" fill={ink} />
      <ellipse cx="96" cy="140" rx="62" ry="14" fill={ink} opacity=".35" stroke="none" />
      <path d="M40 74v48c0 12 112 12 112 0V74Z" fill={brass} /><path d="M40 74v48c0 6 16 9 30 9V80Z" fill={ink} opacity=".3" stroke="none" /><ellipse cx="96" cy="74" rx="56" ry="15" fill="#d6a954" />
      <path d="M80 72V44c0-6 32-6 32 0v28c0 6-32 6-32 0Z" fill={brass} /><ellipse cx="96" cy="44" rx="16" ry="5" fill="#d6a954" /><path d="M112 50c14-4 16 6 26 0" fill="none" stroke="#f6efdf" strokeWidth="2.4" /><path d="M140 86v32" stroke="#f1d592" strokeWidth="3" />
    </>
  ),
  scoreSheet: (
    <g transform="rotate(3 120 90)">
      <rect x="62" y="10" width="116" height="158" fill={paper} /><path d="M62 38h116M120 38v130" strokeWidth="1.600" /><path d={writing(72, 28, [94])} fill="none" strokeWidth="1.8" />
      <path d={writing(72, 56, [34, 30, 36, 28, 34, 30, 32, 28], 14)} fill="none" strokeWidth="1.600" /><path d={writing(130, 56, [30, 36, 28, 34, 28, 36, 30, 34], 14)} fill="none" stroke="#5a3a78" strokeWidth="1.600" />
      <g transform="rotate(38 190 140)"><rect x="150" y="132" width="78" height="9" fill="#c98f2e" /><path d="M150 132l-14 4.500 14 4.500Z" fill={paper} /></g>
    </g>
  ),
  letter: (
    <>
      <g transform="rotate(-7 120 90)"><path d="M34 62h150v96H34Z" fill="#cdb27c" /><path d="M34 62l75 52 75-52" fill="none" /></g>
      <g transform="rotate(4 130 80)"><rect x="70" y="12" width="122" height="140" fill={paper} /><path d="M70 60h122M70 106h122" stroke="#a7946a" strokeWidth="1.2" /><path d={writing(82, 34, [50, 96, 90, 96, 84, 92, 60], 14)} fill="none" strokeWidth="1.8" /><path d="M134 140c10-14 14 6 22-6s10 4 18-2" fill="none" strokeWidth="2.4" /></g>
    </>
  ),
};

export function EvidenceArt({ kind, className = '' }: { kind: Kind; className?: string }) {
  return (
    <svg className={`evidence-art ${className}`} viewBox="0 0 240 180" aria-hidden="true">
      <g stroke={ink} strokeWidth="2.2" strokeLinejoin="round" strokeLinecap="round">{drawings[kind]}</g>
    </svg>
  );
}
