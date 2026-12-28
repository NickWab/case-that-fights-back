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
  glass: [[118, 60], [70, 146], [176, 140]],
  button: [[112, 82], [176, 128], [70, 120]],
  glove: [[112, 116], [150, 52], [84, 70]],
  candle: [[118, 88], [120, 140], [120, 40]],
  ledger: [[82, 80], [160, 104], [158, 60]],
  ticket: [[100, 84], [172, 98], [70, 118]],
  photograph: [[112, 76], [150, 140], [176, 50]],
  bottle: [[116, 112], [118, 36], [176, 146]],
  handkerchief: [[96, 78], [152, 122], [164, 60]],
  boots: [[88, 140], [170, 146], [84, 60]],
  tool: [[120, 58], [158, 126], [70, 122]],
  jewel: [[120, 116], [74, 50], [168, 60]],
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
  glass: (
    <>
      <ellipse cx="118" cy="154" rx="86" ry="12" fill={ink} opacity=".3" stroke="none" />
      <path d="M84 20h68c4 40-6 62-26 68v52c0 6 24 6 24 14H86c0-8 24-8 24-14V88C90 82 80 60 84 20Z" fill="#cfdcd4" opacity=".85" /><path d="M86 48h64c-2 24-12 36-32 36S88 72 86 48Z" fill="#7d3a2b" opacity=".85" />
      <path d="M96 26c-2 20 0 34 8 46" stroke="#fffaf0" strokeWidth="3" fill="none" /><path d="M152 20l-12 14 8 10-14 12" fill="none" strokeWidth="1.6" />
      <path d="M52 146l20-10 4 14ZM166 138l22-4-6 16ZM188 154l12-4 2 8Z" fill="#cfdcd4" />
    </>
  ),
  button: (
    <>
      <path d="M150 88c30-8 50 20 40 44-6 14-30 10-34 24" fill="none" stroke="#8a8272" strokeWidth="3" /><path d="M168 108c10 4 16 10 26 8" fill="none" stroke="#8a8272" strokeWidth="2" />
      <circle cx="108" cy="90" r="58" fill="#8b5e2f" /><circle cx="108" cy="90" r="44" fill="#a87a40" /><circle cx="108" cy="90" r="50" fill="none" stroke="#d6a954" strokeWidth="1.600" strokeDasharray="3 7" />
      <g fill={ink}><circle cx="94" cy="76" r="7" /><circle cx="122" cy="76" r="7" /><circle cx="94" cy="104" r="7" /><circle cx="122" cy="104" r="7" /></g>
      <path d="M94 76l28 28 30-16M122 76l-28 28" stroke="#b9ad93" strokeWidth="4.500" fill="none" /><path d="M66 70c6-14 16-22 28-26" stroke="#e8c98f" strokeWidth="3" fill="none" />
    </>
  ),
  glove: (
    <g transform="rotate(8 120 90)">
      <path d="M84 168l-4-60c-20-14-34-30-40-44-2-10 10-14 16-6l24 24-6-54c0-12 16-12 18 0l8 42 0-52c0-12 18-12 18 0l2 52 10-46c4-10 18-8 16 4l-6 50 14-34c4-8 16-4 14 6l-20 66-4 52Z" fill="#5b3a25" />
      <path d="M82 142h64M83 152h62" stroke="#a57a4c" strokeWidth="1.8" strokeDasharray="4 4" fill="none" /><path d="M96 92l4 24M114 90v26M132 92l-4 24" stroke="#a57a4c" strokeWidth="1.8" fill="none" />
      <path d="M100 124c10-6 24-4 28 6-8 8-22 8-28-6Z" fill="#efe3c6" opacity=".55" stroke="none" />
    </g>
  ),
  candle: (
    <>
      <ellipse cx="120" cy="156" rx="78" ry="13" fill={brass} /><ellipse cx="120" cy="151" rx="60" ry="8" fill="#d6a954" /><path d="M192 150c24-6 24-30 4-28" fill="none" stroke={brass} strokeWidth="7" />
      <path d="M98 150V74c4-10 14-6 20-8s20-2 24 8v76Z" fill={paper} /><path d="M98 84c-4 14-10 20-6 34s8 6 8-4M142 82c2 20 8 24 4 40s-8 4-8-10" fill={paper} /><path d="M98 100h44M98 118h44M98 136h44" stroke="#8f7c55" strokeWidth="1.600" fill="none" />
      <path d="M120 68c-2-8 4-10 0-18" fill="none" strokeWidth="3" /><path d="M120 48c-10-10 12-14 2-26 22 8 2 18 12 26" fill="none" stroke="#8a8272" strokeWidth="2" />
    </>
  ),
  ledger: (
    <g transform="rotate(-3 120 90)">
      <path d="M22 34h196v122H22Z" fill="#5b2f25" /><path d="M30 28c30-8 66-6 90 6v114c-24-10-60-12-90-4ZM210 28c-30-8-66-6-90 6v114c24-10 60-12 90-4Z" fill={paper} /><path d="M120 34v114" />
      <path d="M92 36v106M182 34v104" stroke="#a5452f" strokeWidth="1.2" /><path d={writing(40, 54, [42, 36, 44, 38, 42, 34], 14)} fill="none" strokeWidth="1.8" /><path d={writing(130, 54, [42, 38, 44, 0, 0, 40], 14)} fill="none" strokeWidth="1.8" />
      <path d={writing(97, 54, [16, 14, 16, 14, 16, 14], 14)} fill="none" strokeWidth="1.8" /><path d={writing(187, 54, [15, 15, 14, 0, 0, 15], 14)} fill="none" strokeWidth="1.8" /><path d="M128 92c20-5 40-5 74-2" stroke="#a5452f" strokeWidth="2.600" fill="none" />
    </g>
  ),
  ticket: (
    <>
      <g transform="rotate(-9 120 90)" >
        <path d="M34 54h172v24a12 12 0 0 0 0 24v24H34v-24a12 12 0 0 0 0-24Z" fill="#d9b27c" /><path d="M44 63h152v54H44Z" fill="none" stroke="#7d3a2b" strokeWidth="1.8" /><path d="M150 54v72" strokeDasharray="4 5" strokeWidth="1.8" />
        <path d="M56 78h78M66 88h58" strokeWidth="4.500" stroke="#7d3a2b" /><path d={writing(58, 107, [72])} fill="none" strokeWidth="1.600" />
        <g transform="rotate(16 172 92)" stroke="#2f4a55" fill="none"><circle cx="172" cy="92" r="15" strokeWidth="2.2" /><path d="M162 88h20M164 96h16" strokeWidth="2.6" /></g>
      </g>
    </>
  ),
  photograph: (
    <g transform="rotate(5 120 90)">
      <rect x="44" y="16" width="152" height="144" fill={paper} /><rect x="56" y="28" width="128" height="98" fill="#7a6a4e" strokeWidth="1.4" /><path d="M56 104c30-14 90-14 128 0v22H56Z" fill="#54482f" stroke="none" />
      <g fill="#c9b78f" strokeWidth="1.4"><path d="M76 116c0-26 4-34 14-34s14 8 14 34ZM136 116c0-30 4-40 15-40s15 10 15 40Z" /><circle cx="90" cy="72" r="9" /><circle cx="151" cy="64" r="10" /></g><path d="M108 116c0-22 4-30 12-30s12 8 12 30Z" fill="#2c2119" /><circle cx="120" cy="76" r="9" fill="#c9b78f" />
      <path d={writing(76, 144, [88])} fill="none" strokeWidth="1.800" /><path d="M184 16l12 12h-12Z" fill="#cdb27c" />
    </g>
  ),
  bottle: (
    <>
      <ellipse cx="124" cy="158" rx="76" ry="10" fill={ink} opacity=".3" stroke="none" />
      <path d="M102 22h32v32c0 10 24 14 24 34v62c0 8-6 10-12 10H90c-6 0-12-2-12-10V88c0-20 24-24 24-34Z" fill="#3e5a4a" /><path d="M99 14h38v14H99Z" fill="#b98f5a" /><path d="M84 122h68v28c0 4-2 6-6 6H90c-4 0-6-2-6-6Z" fill="#22302f" stroke="none" opacity=".7" />
      <path d="M78 92h80v40H78Z" fill={paper} /><path d="M88 102h60" strokeWidth="4" stroke="#7d3a2b" /><path d={writing(90, 114, [54, 38], 10)} fill="none" strokeWidth="1.600" /><path d="M90 80c2-10 10-14 16-20" stroke="#d5e2d2" strokeWidth="3" fill="none" />
      <path d="M168 150c4-8 18-8 22 0s-22 10-22 0Z" fill="#22302f" />
    </>
  ),
  handkerchief: (
    <>
      <path d="M36 52l92-30 78 40-14 74-86 26-74-42Z" fill={paper} /><path d="M46 56l82-26 70 36-12 64-78 24-66-38Z" fill="none" strokeWidth="1.4" strokeDasharray="5 4" stroke="#8f7c55" />
      <path d="M128 22c-10 40 0 70-20 140M36 52c40 20 100 30 170 10M66 40c10 40 20 70 14 108" stroke="#b7a67f" strokeWidth="2" fill="none" /><path d="M150 128c8-10 14-2 20-10M154 136c8-8 14-2 18-8" stroke="#2f4a55" strokeWidth="2.400" fill="none" /><path d="M78 70c10 6 22 4 30-2M74 92c14 8 32 6 44 0" stroke="#b7a67f" strokeWidth="2" fill="none" />
    </>
  ),
  boots: (
    <>
      <ellipse cx="122" cy="158" rx="104" ry="11" fill={ink} opacity=".3" stroke="none" />
      {[0, 84].map((x) => (
        <g key={x} transform={`translate(${x} ${x ? 4 : 0})`}>
          <path d="M44 22h44v84c10 10 38 10 40 30v12H40c-2-40 6-90 4-126Z" fill={x ? '#4a3021' : '#5b3a25'} /><path d="M38 148h92v8H38Z" fill={ink} /><path d="M44 32h44" stroke="#a57a4c" strokeWidth="2" /><path d="M74 60h14M74 74h14M74 88h15M78 101l12-4" stroke="#d9c79f" strokeWidth="2.4" />
          <path d="M40 134c20-8 30 6 50-2s26 2 38 0v14H40Z" fill="#a69670" opacity=".75" stroke="none" />
        </g>
      ))}
    </>
  ),
  tool: (
    <>
      <path d="M22 30h196v124H22Z" fill="#6a4c30" /><path d="M32 40h176v104H32Z" fill="#4a3322" /><path d="M32 74h176M32 80h176" stroke="#a57a4c" strokeWidth="2" />
      <g transform="translate(58 0)"><path d="M-6 50h12v54H-6Z" fill="#b98f5a" /><path d="M-4 104h8l3 28H-7Z" fill="#8f8a80" /></g><g transform="translate(182 0)"><path d="M-6 48h12v44H-6Z" fill="#b98f5a" /><path d="M-3 92h6v42l-6-6Z" fill="#8f8a80" /></g>
      <path d="M106 46h28v84h-28Z" fill="none" stroke="#d9c79f" strokeWidth="2.4" strokeDasharray="5 4" /><path d="M100 70v14M140 70v14" stroke="#a57a4c" strokeWidth="4" /><path d="M92 136h56v12H92Z" fill={paper} strokeWidth="1.4" /><path d="M98 142h44" strokeWidth="2.4" />
    </>
  ),
  jewel: (
    <>
      <path d="M46 24c-10 60 34 82 74 82s84-22 74-82" fill="none" stroke={brass} strokeWidth="4" /><path d="M46 24c-10 60 34 82 74 82s84-22 74-82" fill="none" strokeWidth="1.2" strokeDasharray="2 7" />
      <circle cx="120" cy="106" r="7" fill={brass} /><path d="M120 112l30 14 6 22-36 24-36-24 6-22Z" fill={brass} /><path d="M120 120l22 10 4 14-26 18-26-18 4-14Z" fill="#7d2f3f" /><path d="M120 120v42M98 130l22 8 22-8M94 144l26-6 26 6" stroke="#e6b7b0" strokeWidth="1.4" fill="none" />
      <circle cx="74" cy="80" r="8" fill="#cfdcd4" /><circle cx="166" cy="80" r="8" fill="#cfdcd4" /><path d="M178 24l16 0M46 24l12 0" strokeWidth="5" />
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
