import type { ReactNode } from 'react';
import type { Room, View } from '../types';

/** The floor plan, drawn on a 12 by 14 grid. Rooms are real buttons when `onOpen` is given. */
export function FloorMap({ rooms, passages, onOpen, marked, children }:
  { rooms: Room[]; passages: View['passages']; onOpen?: (room: Room) => void; marked?: string; children?: ReactNode }) {
  const wide = Math.max(...rooms.map((r) => r.plan.x + r.plan.width));
  const tall = Math.max(...rooms.map((r) => r.plan.y + r.plan.height));
  const byId = new Map(rooms.map((r) => [r.id, r.plan]));

  return (
    <div className="plan" style={{ aspectRatio: `${wide} / ${tall * 0.94}` }}>
      {rooms.map((room) => {
        const { x, y, width, height } = room.plan;
        const box = { left: `${(x / wide) * 100}%`, top: `${(y / tall) * 100}%`, width: `${(width / wide) * 100}%`, height: `${(height / tall) * 100}%` };
        const left = room.spots.filter((s) => !s.searched).length;
        const state = room.locked ? 'Locked' : left === 0 ? 'Searched' : `${left} to search`;
        const inside = <><strong>{room.name}</strong>{onOpen && <small>{state}</small>}</>;
        const className = `plan-room${room.locked ? ' is-locked' : ''}${onOpen && !room.locked && left === 0 ? ' is-done' : ''}${marked === room.id ? ' is-marked' : ''}`;
        return onOpen
          ? <button key={room.id} className={className} style={box} data-sound={room.locked ? 'locked' : 'door'} onClick={() => onOpen(room)}>{inside}</button>
          : <div key={room.id} className={className} style={box}>{inside}</div>;
      })}
      <svg className="plan-doors" viewBox={`0 0 ${wide} ${tall}`} preserveAspectRatio="none" aria-hidden="true">
        {passages.map(({ a, b }) => {
          const [p, q] = [byId.get(a)!, byId.get(b)!];
          const across = [Math.max(p.x, q.x), Math.min(p.x + p.width, q.x + q.width)] as const;
          const down = [Math.max(p.y, q.y), Math.min(p.y + p.height, q.y + q.height)] as const;
          // Rooms side by side share a vertical wall, and rooms above each other a horizontal one.
          const d = across[1] > across[0]
            ? `M${(across[0] + across[1]) / 2 - 0.55} ${down[0]}h1.1`
            : `M${across[0]} ${(down[0] + down[1]) / 2 - 0.5}v1`;
          return <path key={a + b} d={d} />;
        })}
      </svg>
      {children}
    </div>
  );
}
