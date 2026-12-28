const paths = {
  suspects: 'M8 11a3.500 3.500 0 1 0 0-7 3.500 3.500 0 0 0 0 7ZM2 20c0-4 2.500-6.500 6-6.500s6 2.500 6 6.500M16 11a3 3 0 1 0-1-5.800M16.500 13.600c3.200.2 5.500 2.600 5.500 6.400',
  evidence: 'M4 8l8-5 8 5v12H4ZM12 7.500v0M8 13h8M8 16.500h5',
  board: 'M3 4h7v6H3ZM14 13h7v7h-7ZM6.500 10c0 7 4 7 7.500 6.500M15 6h5',
  timeline: 'M6 3v18M6 6h4M6 12h4M6 18h4M13 6h8M13 12h5M13 18h7',
  accuse: 'M14 4l6 6M11 7l6 6M12.500 5.500l6 6M13 10l-9 9M3 21h9',
  map: 'M3 5h8v7H3ZM11 8h10v12H8v-8M14 20v-4',
  back: 'M14 5l-7 7 7 7',
  close: 'M5 5l14 14M19 5L5 19',
  search: 'M10.500 17a6.500 6.500 0 1 0 0-13 6.500 6.500 0 0 0 0 13ZM15.500 15.500L21 21',
  lock: 'M5 11h14v10H5ZM8 11V8a4 4 0 0 1 8 0v3M12 15v3',
  flip: 'M4 9a8 8 0 0 1 14-3l2 2M20 3v5h-5M20 15a8 8 0 0 1-14 3l-2-2M4 21v-5h5',
  play: 'M7 4l12 8-12 8Z',
  pause: 'M7 4v16M17 4v16',
  sound: 'M4 9v6h4l5 4V5L8 9ZM16.500 8.500a5 5 0 0 1 0 7M19 6a9 9 0 0 1 0 12',
  mute: 'M4 9v6h4l5 4V5L8 9ZM17 9.500l5 5M22 9.500l-5 5',
  plus: 'M12 5v14M5 12h14',
  string: 'M5 7a2 2 0 1 0 0-4 2 2 0 0 0 0 4ZM19 21a2 2 0 1 0 0-4 2 2 0 0 0 0 4ZM5 7c0 12 14 2 14 10',
  bin: 'M5 7h14M10 4h4M7 7l1 13h8l1-13',
  fit: 'M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5',
  pen: 'M4 20l1-5L16 4l4 4L9 19ZM14 6l4 4',
} as const;
export type IconName = keyof typeof paths;

export const Icon = ({ name }: { name: IconName }) => (
  <svg className="icon" viewBox="0 0 24 24" aria-hidden="true"><path d={paths[name]} /></svg>
);
