import { useEffect, useMemo, useRef, useState, type PointerEvent } from 'react';
import { newId } from '../api';
import { EvidenceArt } from '../art/EvidenceArt';
import { Portrait } from '../art/Portrait';
import { play } from '../audio/engine';
import { useBoard } from '../board';
import { useGame } from '../game';
import { Icon } from '../parts/Icon';
import { Sheet } from '../parts/Sheet';
import type { BoardCard, Evidence, Suspect } from '../types';

const cardWidth = 116;
const minZoom = 0.35;
const maxZoom = 2;
interface Lens { x: number; y: number; zoom: number }
const clampZoom = (z: number) => Math.min(maxZoom, Math.max(minZoom, z));

export function BoardScreen() {
  const { view, say } = useGame();
  const [board, change] = useBoard(view.id, view.board, say);
  const [listed, setListed] = useState(false);
  const [adding, setAdding] = useState(false);
  const [selected, setSelected] = useState<string>();
  const [tying, setTying] = useState(false);
  const [editing, setEditing] = useState<string>();
  const [lens, setLens] = useState<Lens>({ x: 0, y: 0, zoom: 1 });
  const area = useRef<HTMLDivElement>(null);

  const things = useMemo(() => new Map<string, Suspect | Evidence>([...view.suspects, ...view.evidence].map((t) => [t.id, t])), [view]);
  const nameOf = (card: BoardCard) => things.get(card.id)?.name ?? (card.text || 'Empty note');
  const cardById = new Map(board.cards.map((c) => [c.id, c]));

  const fit = () => {
    const box = area.current?.getBoundingClientRect();
    if (!box) return;
    if (!board.cards.length) { setLens({ x: box.width / 2, y: 90, zoom: 1 }); return; }
    const xs = board.cards.map((c) => c.x);
    const ys = board.cards.map((c) => c.y);
    const [left, right, top, bottom] = [Math.min(...xs) - 74, Math.max(...xs) + 74, Math.min(...ys) - 24, Math.max(...ys) + 180];
    const zoom = clampZoom(Math.min(box.width / (right - left), (box.height - 70) / (bottom - top), 1.1));
    setLens({ zoom, x: box.width / 2 - ((left + right) / 2) * zoom, y: (box.height - 60) / 2 - ((top + bottom) / 2) * zoom });
  };
  useEffect(fit, [listed]);

  function add(id: string, text?: string) {
    play(text === undefined ? 'pin' : 'pen');
    const box = area.current?.getBoundingClientRect();
    const n = board.cards.length;
    const [x, y] = box
      ? [(box.width / 2 - lens.x) / lens.zoom + ((n % 3) - 1) * 40, (box.height / 3 - lens.y) / lens.zoom + (n % 4) * 26]
      : [(n % 4) * 140, Math.floor(n / 4) * 190];
    change((b) => ({ ...b, cards: [...b.cards, { id, x, y, ...(text === undefined ? {} : { text }) }] }));
  }
  const addNote = () => { const id = `note-${newId().slice(0, 12)}`; add(id, ''); setAdding(false); setEditing(id); };
  const pinSuspects = () => {
    play('pin');
    change((b) => ({ ...b, cards: [...b.cards, ...view.suspects.map((s, i) => ({ id: s.id, x: (i % 2) * 150 - 75, y: Math.floor(i / 2) * 200 }))] }));
    const box = area.current?.getBoundingClientRect();
    if (box) setLens({ x: box.width / 2, y: 40, zoom: 1 });
  };
  const remove = (id: string) => {
    play('crumple');
    change((b) => ({ cards: b.cards.filter((c) => c.id !== id), strings: b.strings.filter((s) => s.a !== id && s.b !== id) }));
    setSelected(undefined);
  };
  const tie = (a: string, b: string) => {
    play('string');
    change((now) => ({
      ...now, strings: a === b || now.strings.some((s) => (s.a === a && s.b === b) || (s.a === b && s.b === a)) ? now.strings : [...now.strings, { a, b }],
    }));
  };
  const cut = (a: string, b: string) => change((now) => ({ ...now, strings: now.strings.filter((s) => s.a !== a || s.b !== b) }));

  function tap(id: string | undefined) {
    if (view.closed) return;
    if (tying && selected && id && id !== selected) { tie(selected, id); setTying(false); setSelected(undefined); return; }
    setTying(false);
    setSelected(id === selected ? undefined : id);
  }

  // ---- Touch: one finger drags a card or the board, two fingers pinch ----------------------------
  const fingers = useRef(new Map<number, { x: number; y: number }>());
  const grip = useRef<{ card?: string; moved: boolean; startX: number; startY: number }>({ moved: false, startX: 0, startY: 0 });

  function down(e: PointerEvent<HTMLDivElement>) {
    if ((e.target as Element).closest('button, [data-string]')) return;
    e.currentTarget.setPointerCapture(e.pointerId);
    fingers.current.set(e.pointerId, { x: e.clientX, y: e.clientY });
    grip.current = fingers.current.size === 1
      ? { card: (e.target as Element).closest<HTMLElement>('[data-card]')?.dataset.card, moved: false, startX: e.clientX, startY: e.clientY }
      : { moved: true, startX: 0, startY: 0 };
  }
  function move(e: PointerEvent<HTMLDivElement>) {
    const before = fingers.current.get(e.pointerId);
    if (!before) return;
    const now = { x: e.clientX, y: e.clientY };
    const held = grip.current;

    if (fingers.current.size === 2) {
      const other = [...fingers.current].find(([id]) => id !== e.pointerId)![1];
      const box = area.current!.getBoundingClientRect();
      const ratio = Math.hypot(now.x - other.x, now.y - other.y) / Math.max(1, Math.hypot(before.x - other.x, before.y - other.y));
      const [oldX, oldY] = [(before.x + other.x) / 2 - box.left, (before.y + other.y) / 2 - box.top];
      const [midX, midY] = [(now.x + other.x) / 2 - box.left, (now.y + other.y) / 2 - box.top];
      setLens((l) => {
        const zoom = clampZoom(l.zoom * ratio);
        return { zoom, x: midX - ((oldX - l.x) / l.zoom) * zoom, y: midY - ((oldY - l.y) / l.zoom) * zoom };
      });
    } else {
      if (!held.moved && Math.hypot(now.x - held.startX, now.y - held.startY) < 7) return;
      // The first real movement also covers the few pixels it took to be sure.
      const from = held.moved ? before : { x: held.startX, y: held.startY };
      const [dx, dy] = [now.x - from.x, now.y - from.y];
      held.moved = true;
      if (held.card && !view.closed) {
        const zoom = lens.zoom;
        change((b) => ({ ...b, cards: b.cards.map((c) => (c.id === held.card ? { ...c, x: c.x + dx / zoom, y: c.y + dy / zoom } : c)) }));
      } else setLens((l) => ({ ...l, x: l.x + dx, y: l.y + dy }));
    }
    fingers.current.set(e.pointerId, now);
  }
  function up(e: PointerEvent<HTMLDivElement>) {
    if (!fingers.current.delete(e.pointerId)) return;
    if (e.type === 'pointerup' && !grip.current.moved) tap(grip.current.card);
    else if (e.type === 'pointerup' && grip.current.card) play('pin');
    grip.current = { moved: true, startX: 0, startY: 0 };
  }
  useEffect(() => {
    const box = area.current;
    if (!box) return;
    const wheel = (e: WheelEvent) => {
      e.preventDefault();
      const rect = box.getBoundingClientRect();
      const [px, py] = [e.clientX - rect.left, e.clientY - rect.top];
      setLens((l) => { const zoom = clampZoom(l.zoom * Math.exp(-e.deltaY * 0.0015)); return { zoom, x: px - ((px - l.x) / l.zoom) * zoom, y: py - ((py - l.y) / l.zoom) * zoom }; });
    };
    box.addEventListener('wheel', wheel, { passive: false });
    return () => box.removeEventListener('wheel', wheel);
  }, [listed]);

  const picked = selected ? cardById.get(selected) : undefined;
  const note = editing ? cardById.get(editing) : undefined;
  const unpinned = [...things.values()].filter((t) => !cardById.has(t.id));

  return (
    <div className="board">
      <div className="board-bar">
        <h1>Board</h1>
        <button className="button button-small" aria-pressed={listed} onClick={() => { setListed(!listed); setSelected(undefined); setTying(false); }}>{listed ? 'Show board' : 'Show list'}</button>
        {!listed && <button className="icon-button" onClick={fit} aria-label="Fit everything on screen"><Icon name="fit" /></button>}
        {!view.closed && <button className="button button-small button-main" data-sound="drawer" onClick={() => setAdding(true)}><Icon name="plus" /> Add</button>}
      </div>

      {listed ? (
        <div className="board-list">
          {board.cards.length === 0 && <p>Nothing is pinned yet.</p>}
          <ul>{board.cards.map((c) => (
            <li key={c.id}>
              <strong>{nameOf(c)}</strong>
              <ul>{board.strings.filter((s) => s.a === c.id || s.b === c.id).map((s) => {
                const other = cardById.get(s.a === c.id ? s.b : s.a)!;
                return <li key={s.a + s.b}><span>Tied to {nameOf(other)}</span>{!view.closed && <button className="button button-small" data-sound="snip" onClick={() => cut(s.a, s.b)}>Cut</button>}</li>;
              })}</ul>
              {!view.closed && (
                <div className="list-actions">
                  <label className="sr" htmlFor={`tie-${c.id}`}>Tie {nameOf(c)} to</label>
                  <select id={`tie-${c.id}`} value="" onChange={(e) => tie(c.id, e.target.value)}><option value="" disabled>Tie to…</option>{board.cards.filter((o) => o !== c).map((o) => <option key={o.id} value={o.id}>{nameOf(o)}</option>)}</select>
                  {c.text !== undefined && <button className="button button-small" onClick={() => setEditing(c.id)}>Edit</button>}
                  <button className="button button-small" data-sound="none" onClick={() => remove(c.id)}>Take down</button>
                </div>
              )}
            </li>
          ))}</ul>
        </div>
      ) : (
        <div className="board-area" ref={area} onPointerDown={down} onPointerMove={move} onPointerUp={up} onPointerCancel={up}>
          <div className="board-world" style={{ transform: `translate(${lens.x}px, ${lens.y}px) scale(${lens.zoom})` }}>
            {board.cards.map((c, i) => {
              const thing = things.get(c.id);
              return (
                <div key={c.id} data-card={c.id} className={`pin-card${thing ? '' : ' pin-note'}${selected === c.id ? ' is-picked' : ''}`}
                  style={{ transform: `translate(${c.x - cardWidth / 2}px, ${c.y}px) rotate(${((i * 37) % 7) - 3}deg)` }}>
                  {thing && ('look' in thing ? <Portrait look={thing.look} mood={thing.mood} name={thing.name} /> : <EvidenceArt kind={thing.kind} />)}
                  <p>{thing ? thing.name : c.text || 'Empty note'}</p>
                </div>
              );
            })}
            <svg className="strings" aria-hidden="true">
              {board.strings.map(({ a, b }) => {
                const [p, q] = [cardById.get(a), cardById.get(b)];
                if (!p || !q) return null;
                const sag = 14 + Math.hypot(p.x - q.x, p.y - q.y) * 0.1;
                const d = `M${p.x} ${p.y + 4}Q${(p.x + q.x) / 2} ${(p.y + q.y) / 2 + 4 + sag * 2} ${q.x} ${q.y + 4}`;
                return <g key={a + b}><path className="string-shadow" d={d} /><path className="string" pathLength="1" d={d} /></g>;
              })}
              {board.cards.map((c) => <circle key={c.id} className="pin" cx={c.x} cy={c.y + 4} r="6" />)}
            </svg>
          </div>

          {board.cards.length === 0 && !view.closed && (
            <div className="board-empty"><p>An empty board. Pin people, evidence and notes, then tie them together.</p><button className="button button-main" data-sound="none" onClick={pinSuspects}>Pin the four suspects</button></div>
          )}
          {picked && !view.closed && (
            <div className="board-tools" role="toolbar" aria-label={nameOf(picked)}>
              {tying ? <><p>Now tap the other card.</p><button className="button button-small" onClick={() => setTying(false)}>Cancel</button></> : (
                <>
                  <button className="button button-small button-main" onClick={() => setTying(true)}><Icon name="string" /> Tie string</button>
                  {picked.text !== undefined && <button className="button button-small" onClick={() => setEditing(picked.id)}><Icon name="pen" /> Edit</button>}
                  {board.strings.some((s) => s.a === picked.id || s.b === picked.id) && <button className="button button-small" data-sound="snip" onClick={() => change((b) => ({ ...b, strings: b.strings.filter((s) => s.a !== picked.id && s.b !== picked.id) }))}>Cut strings</button>}
                  <button className="icon-button" data-sound="none" onClick={() => remove(picked.id)} aria-label="Take down"><Icon name="bin" /></button>
                </>
              )}
            </div>
          )}
        </div>
      )}

      {adding && (
        <Sheet title="Pin to the board" onClose={() => setAdding(false)}>
          <button className="button button-ink" data-sound="none" onClick={addNote}><Icon name="pen" /> Write a note</button>
          {unpinned.length === 0 && <p>Everything you have is already pinned.</p>}
          <ul className="tray">{unpinned.map((t) => (
            <li key={t.id}><button data-sound="none" onClick={() => { add(t.id); setAdding(false); }}>{'look' in t ? <Portrait look={t.look} mood={t.mood} name="" /> : <EvidenceArt kind={t.kind} />}<strong>{t.name}</strong></button></li>
          ))}</ul>
        </Sheet>
      )}
      {note && (
        <Sheet title="Note" onClose={() => setEditing(undefined)}>
          <textarea className="note-field" autoFocus rows={5} maxLength={300} value={note.text ?? ''} aria-label="Note"
            onChange={(e) => { const text = e.target.value; change((b) => ({ ...b, cards: b.cards.map((c) => (c.id === note.id ? { ...c, text } : c)) })); }} />
          <button className="button button-ink" data-sound="pin" onClick={() => setEditing(undefined)}>Pin it</button>
        </Sheet>
      )}
    </div>
  );
}
