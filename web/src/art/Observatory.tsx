/** The observatory on its ridge, for the briefing. */
export function Observatory() {
  return (
    <svg className="observatory" viewBox="0 0 320 200" role="img" aria-label="Photograph: an observatory dome on a snowbound ridge at night">
      <rect width="320" height="200" fill="#4b4234" />
      <circle cx="248" cy="46" r="17" fill="#d8c9a4" /><circle cx="240" cy="42" r="15" fill="#4b4234" />
      <g fill="#d8c9a4">{[[30, 30], [66, 54], [104, 22], [150, 40], [196, 20], [286, 80], [18, 82], [212, 74], [300, 24], [132, 66]].map(([x, y], i) => <circle key={i} cx={x} cy={y} r={i % 3 ? 1.1 : 1.8} />)}</g>
      <path d="M0 146l54-34 40 18 46-26 58 20 50-22 72 40v58H0Z" fill="#2f281f" /><path d="M54 112l40 18-22 4-10-8-20 6ZM140 104l58 20-24 2-20-10-20 4ZM248 102l72 40-34-8-22-14-22 2Z" fill="#b9aa86" />
      <g stroke="#1b1611" strokeWidth="2.2" strokeLinejoin="round">
        <path d="M150 96a34 34 0 0 1 68 0Z" fill="#8d7d5c" /><path d="M184 62a34 34 0 0 1 14 3l-6 31h-16Z" fill="#1b1611" /><path d="M150 96h68v44h-68Z" fill="#76684b" /><path d="M96 112h54v34H96ZM218 112h40v34h-40Z" fill="#5f5340" /><path d="M90 112l30-14 30 14ZM214 112l22-12 26 12Z" fill="#c6b790" />
      </g>
      <g fill="#f0c765"><rect x="106" y="122" width="9" height="12" /><rect x="128" y="122" width="9" height="12" opacity=".35" /><rect x="232" y="122" width="9" height="12" /><rect x="178" y="116" width="10" height="24" fill="#1b1611" /></g>
      <path d="M0 150c60-14 110 0 170-6s110-8 150 4v52H0Z" fill="#cdbf9b" /><path d="M0 170c70-16 120 2 190-6 50-6 90-2 130 4M40 184c50-8 90 0 140-4" fill="none" stroke="#8d7d5c" strokeWidth="2" />
      <path d="M160 200c4-22 20-36 24-58" fill="none" stroke="#a69670" strokeWidth="7" opacity=".6" />
    </svg>
  );
}
