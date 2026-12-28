import type { ReactNode } from 'react';
import type { SceneryKind } from '../types';
import { Observatory } from './Observatory';

const sky = '#4b4234';
const line = '#1b1611';
const pale = '#cdbf9b';
const lamp = '#f0c765';

const stars = [[30, 30], [66, 54], [104, 22], [150, 40], [196, 20], [286, 80], [18, 82], [300, 24]].map(([x, y], i) => <circle key={i} cx={x} cy={y} r={i % 3 ? 1.1 : 1.8} />);
const moon = (x: number, y: number) => <><circle cx={x} cy={y} r="17" fill="#d8c9a4" /><circle cx={x - 8} cy={y - 4} r="15" fill={sky} /></>;
/** Lit and unlit windows. The third value says how bright. */
const windows = (at: [number, number, number][], w = 8, h = 12) =>
  <g fill={lamp}>{at.map(([x, y, light], i) => <rect key={i} x={x} y={y} width={w} height={h} opacity={light} />)}</g>;

const scenes: Record<Exclude<SceneryKind, 'observatory'>, { label: string; art: ReactNode }> = {
  manor: {
    label: 'Photograph: a country house at the end of a long drive at night',
    art: (
      <>
        {moon(60, 44)}
        <path d="M0 136q80-26 160-14t160 6v72H0Z" fill="#2f281f" />
        <g stroke={line} strokeWidth="2.2" strokeLinejoin="round">
          <path d="M92 76h136v70H92Z" fill="#76684b" /><path d="M66 90h40v56H66ZM214 90h40v56h-40Z" fill="#8d7d5c" />
          <path d="M60 90l26-26 26 26ZM208 90l26-26 26 26Z" fill="#3d3427" /><path d="M106 76l12-20h84l12 20Z" fill="#3d3427" />
          <path d="M124 56V36h12v20M184 56V36h12v20" fill="#5f5340" /><path d="M150 146v-26a10 10 0 0 1 20 0v26Z" fill={line} /><path d="M140 146h40M136 151h48" />
        </g>
        {windows([[116, 86, 1], [136, 86, 0.3], [156, 86, 0.3], [176, 86, 0.3], [196, 86, 1], [116, 116, 0.3], [196, 116, 1], [80, 102, 0.3], [228, 102, 1], [80, 124, 1], [228, 124, 0.3]])}
        <path d="M150 151c-6 20-30 32-44 49h104c-12-20-34-30-40-49Z" fill={pale} /><path d="M0 162c40-8 70-4 104-2M216 160c40-6 70-2 104 2" stroke="#8d7d5c" strokeWidth="2" fill="none" />
        <g fill={line}><path d="M22 150c-16-40 4-84 10-94 8 16 24 58 8 94ZM284 152c-14-34 2-76 9-86 8 14 22 54 7 86Z" /></g>
      </>
    ),
  },
  island: {
    label: 'Photograph: a lighthouse on a rock with a rough sea around it',
    art: (
      <>
        <path d="M196 52L0 18v44ZM204 52L320 30v40Z" fill="#d8c9a4" opacity=".28" />
        <path d="M0 132h320v68H0Z" fill="#37362d" />
        <g stroke={line} strokeWidth="2.2" strokeLinejoin="round">
          <path d="M84 160c14-32 44-36 66-38 40-6 70 0 88 18l22 24Z" fill="#2f281f" />
          <path d="M184 124l5-62h22l5 62Z" fill={pale} /><path d="M187 88h26l1 14h-28ZM189 62h22" fill="#7d3a2b" /><path d="M186 62h28M190 62V46h20v16" fill={lamp} /><path d="M187 46l13-12 13 12Z" fill="#3d3427" />
          <path d="M124 128V106h44v22Z" fill="#8d7d5c" /><path d="M118 106l10-16h36l10 16Z" fill="#3d3427" />
        </g>
        {windows([[134, 112, 1], [152, 112, 0.35], [197, 108, 0.5]], 7, 9)}
        <g fill="none" stroke={pale} strokeWidth="2.4" strokeLinecap="round"><path d="M70 164c14-10 20 6 34-2s20 6 34-2 20 6 34-2 20 6 34-2 20 6 34-2 20 4 30 0" /><path d="M0 146q14-8 28 0t28 0M250 148q14-8 28 0t28 0M10 184q16-8 32 0t32 0 32 0M180 186q16-8 32 0t32 0 32 0" opacity=".55" /></g>
        <path d="M92 158l-6-14 10 6 2-14 8 16M250 158l10-12 0 12 12-8-6 12" fill="none" stroke={pale} strokeWidth="2" />
      </>
    ),
  },
  ship: {
    label: 'Photograph: a small steamer lying at anchor in the mist',
    art: (
      <>
        {moon(256, 42)}
        <path d="M0 140h320v60H0Z" fill="#37362d" />
        <g stroke={line} strokeWidth="2.2" strokeLinejoin="round">
          <path d="M34 118h246l-24 40H58Z" fill="#2f281f" /><path d="M37 124h240" stroke={pale} strokeWidth="2.4" /><path d="M78 96h152v22H78Z" fill={pale} /><path d="M98 76h96v20H98Z" fill="#a69670" />
          <path d="M136 76l3-36h22l3 36Z" fill="#7d3a2b" /><path d="M138 50h24" strokeWidth="6" /><path d="M66 118V48M246 118V56" /><path d="M66 50L136 44M164 44L246 58M66 50L36 118M246 58l32 60" strokeWidth="1" />
        </g>
        {windows([[88, 101, 1], [106, 101, 0.3], [124, 101, 1], [142, 101, 0.3], [160, 101, 0.3], [178, 101, 1], [196, 101, 0.3], [214, 101, 0.3], [108, 81, 1], [130, 81, 0.3], [168, 81, 0.3]], 9, 9)}
        <path d="M150 38c-12-14 8-18-6-30 20 4 34 2 60 6-18 4-30 14-54 24Z" fill="#d8c9a4" opacity=".35" />
        <g fill="none" stroke={pale} strokeLinecap="round" strokeWidth="2.4"><path d="M10 160q16-8 32 0t32 0 32 0 32 0 32 0 32 0 32 0 32 0 32 0" /><path d="M0 180q18-8 36 0t36 0 36 0M190 182q18-8 36 0t36 0 36 0" opacity=".5" /></g>
        <path d="M0 128h120M190 134h130M0 148h70" stroke="#d8c9a4" strokeWidth="6" opacity=".16" strokeLinecap="round" />
      </>
    ),
  },
  theatre: {
    label: 'Photograph: the front of a small theatre after the last performance',
    art: (
      <>
        <g fill="#d8c9a4">{stars}</g>
        <path d="M0 62h56v110H0ZM264 50h56v122h-56Z" fill="#2f281f" />
        <g stroke={line} strokeWidth="2.2" strokeLinejoin="round">
          <path d="M66 62h188v108H66Z" fill="#76684b" /><path d="M60 62L160 22l100 40Z" fill="#8d7d5c" /><path d="M56 62h208v9H56Z" fill={pale} />
          <path d="M82 71h12v58H82ZM114 71h12v58h-12ZM194 71h12v58h-12ZM226 71h12v58h-12Z" fill={pale} />
          <path d="M66 128h188l12 16H54Z" fill="#7d3a2b" /><path d="M132 78h56v44h-56Z" fill="#3d3427" /><path d="M138 170v-26h20v26ZM162 170v-26h20v26Z" fill={line} />
        </g>
        <path d="M146 48a14 14 0 0 1 28 0c0 10-28 10-28 0ZM154 46h.1M166 46h.1M154 51q6 5 12 0" fill={pale} stroke={line} strokeWidth="2" strokeLinecap="round" />
        <path d="M132 78q6 30 0 44M188 78q-6 30 0 44M146 84c-2 16-6 26-14 34M174 84c2 16 6 26 14 34" stroke="#a69670" strokeWidth="1.600" fill="none" />
        <g fill={lamp}>{Array.from({ length: 11 }, (_, i) => <circle key={i} cx={68 + i * 18.4} cy="138" r="2.4" opacity={i % 4 === 2 ? 0.3 : 1} />)}</g>
        {windows([[98, 82, 0.35], [210, 82, 1]], 10, 26)}
        <path d="M0 170h320v30H0Z" fill="#a69670" /><path d="M138 170l-20 30h84l-20-30Z" fill="#d8c9a4" opacity=".6" /><path d="M0 178h320" stroke="#76684b" strokeWidth="2" />
      </>
    ),
  },
  hotel: {
    label: 'Photograph: a mountain hotel with most of its windows dark',
    art: (
      <>
        {moon(272, 40)}
        <path d="M0 130L54 50l34 44 46-70 50 74 42-46 94 90v80H0Z" fill="#2f281f" /><path d="M54 50l16 22-10 6-8-10-14 6ZM134 24l22 32-14 4-10-12-16 4ZM226 52l22 22-16 0-8-8-12 0Z" fill="#b9aa86" />
        <g stroke={line} strokeWidth="2.2" strokeLinejoin="round">
          <path d="M70 92h180v70H70Z" fill="#8d7d5c" /><path d="M62 92l20-22h156l20 22Z" fill="#3d3427" /><path d="M134 92V62l26-20 26 20v30Z" fill="#76684b" /><path d="M126 66l34-28 34 28" fill="none" strokeWidth="4" />
          <path d="M70 116h180M70 139h180" stroke={pale} strokeWidth="2.4" /><path d="M146 162v-18h28v18Z" fill={line} />
        </g>
        <path d="M138 142h44" stroke={lamp} strokeWidth="3" />
        {windows([[80, 98, 0.25], [98, 98, 0.25], [116, 98, 1], [196, 98, 0.25], [214, 98, 0.25], [232, 98, 1], [80, 121, 0.25], [98, 121, 1], [116, 121, 0.25], [144, 121, 0.25], [168, 121, 1], [196, 121, 0.25], [214, 121, 0.25], [232, 121, 0.25], [80, 144, 1], [98, 144, 1], [214, 144, 0.25], [232, 144, 0.25], [150, 68, 0.25], [162, 68, 1]])}
        <path d="M0 160c60-8 260-8 320 0v40H0Z" fill={pale} /><path d="M148 162c0 18-20 26-30 38h60c-2-14-4-26-6-38Z" fill="#a69670" opacity=".6" />
        <path d="M30 172l12-44 12 44ZM282 174l12-50 12 50Z" fill={line} />
      </>
    ),
  },
  abbey: {
    label: 'Photograph: an old abbey with a square tower among bare trees',
    art: (
      <>
        {moon(62, 40)}
        <path d="M0 146q160-22 320 0v54H0Z" fill="#2f281f" />
        <g stroke={line} strokeWidth="2.2" strokeLinejoin="round">
          <path d="M116 96h136v56H116Z" fill="#76684b" /><path d="M108 96l18-28h118l18 28Z" fill="#3d3427" /><path d="M76 40h44v112H76Z" fill="#8d7d5c" /><path d="M74 40V28h9v7h8v-7h14v7h8v-7h9v12Z" fill={pale} />
          <path d="M90 74V60a8 8 0 0 1 16 0v14Z" fill={line} /><path d="M130 152v-40l8-8 8 8v40M168 152v-40l8-8 8 8v40M206 152v-40l8-8 8 8v40" fill="#8d7d5c" />
          <path d="M88 152v-20a10 10 0 0 1 20 0v20Z" fill={line} />
        </g>
        <g fill={lamp} stroke={line} strokeWidth="1.600"><path d="M150 140v-18l7-9 7 9v18Z" /><path d="M188 140v-18l7-9 7 9v18Z" opacity=".35" /><path d="M226 140v-18l7-9 7 9v18Z" /><path d="M157 113v27M233 113v27" /></g>
        <g fill="none" stroke={line} strokeLinecap="round" strokeWidth="3.600"><path d="M286 156c2-34-4-54 0-92M286 112l18-24M285 98l-18-22M286 80l12-16M276 87l-12 0M296 99l14 0" /><path d="M24 158c0-28 4-44 0-74M24 118l-14-18M25 106l16-18" strokeWidth="3" /></g>
        <path d="M0 162c60-12 260-12 320 0v38H0Z" fill="#a69670" /><path d="M98 152c4 20-10 30-18 48h44c-6-16-12-28-12-48Z" fill="#d8c9a4" opacity=".5" />
        <g fill="#5f5340" stroke={line} strokeWidth="1.6"><path d="M196 184v-16a7 7 0 0 1 14 0v16ZM236 190v-14a7 7 0 0 1 14 0v14ZM40 188v-14a7 7 0 0 1 14 0v14Z" /></g>
      </>
    ),
  },
};

/** The place, as a photograph clipped to the file. Older saves don't say what kind of place it is. */
export function Scenery({ kind }: { kind?: SceneryKind }) {
  if (!kind || kind === 'observatory') return <Observatory />;
  const { label, art } = scenes[kind];
  return (
    <svg className="observatory" viewBox="0 0 320 200" role="img" aria-label={label}>
      <rect width="320" height="200" fill={sky} />
      {art}
    </svg>
  );
}
