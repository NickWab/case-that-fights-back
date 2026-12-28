import { useEffect, useMemo, useRef, useState } from 'react';
import { send } from '../api';
import { EvidenceArt } from '../art/EvidenceArt';
import { Portrait } from '../art/Portrait';
import { play } from '../audio/engine';
import { sayOnce } from '../audio/voice';
import { useGame } from '../game';
import { FloorMap } from '../parts/FloorMap';
import { Icon } from '../parts/Icon';
import { Listen } from '../parts/Listen';
import type { Explained, Reveal } from '../types';

const minutes = (clock: string) => { const [h, m] = clock.split(':').map(Number); return h! * 60 + m!; };
const clock = (m: number) => `${String(Math.floor(m / 60)).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`;
const initials = (name: string) => name.split(' ').filter((w) => !/^(Dr|Professor|Mr|Mrs|Miss)$/.test(w)).map((w) => w[0]).join('');

export function RevealScreen() {
  const { view } = useGame();
  const [reveal, setReveal] = useState<Reveal>();
  useEffect(() => { send<Reveal>('GET', `/cases/${view.id}/reveal`).then(setReveal).catch(() => undefined); }, [view.id]);
  const heading = reveal && `${reveal.solved ? 'Case solved.' : 'You had the wrong suspect.'} ${view.suspects.find((s) => s.id === reveal.killerId)!.name} did it. You scored ${reveal.score} out of 100. ${reveal.summary}`;
  useEffect(() => {
    if (!reveal) return;
    play(reveal.solved ? 'solved' : 'wrong');
    // Let the chord land before the narrator begins.
    const timer = setTimeout(() => sayOnce(`verdict:${view.id}`, heading!), 1800);
    return () => clearTimeout(timer);
  }, [reveal]);
  if (!reveal) return <p className="loading" role="status">Opening the sealed file…</p>;

  const killer = view.suspects.find((s) => s.id === reveal.killerId)!;
  const accused = view.suspects.find((s) => s.id === reveal.accusedId)!;
  const nameOf = (id: string) => view.suspects.find((s) => s.id === id)?.name ?? '';
  const missed = reveal.clues.filter((c) => !c.found).length;

  return (
    <div className="reveal">
      <section className="verdict">
        <Portrait look={killer.look} mood="exposed" name={killer.name} />
        <div>
          <p className={`verdict-stamp${reveal.solved ? '' : ' is-wrong'}`}>{reveal.solved ? 'Case solved' : 'Wrong suspect'}</p>
          <h1>{killer.name} did it.</h1>
          {!reveal.solved && <p>You accused {accused.name}, who is innocent.</p>}
          <p className="score"><strong>{reveal.score}</strong> out of 100</p>
        </div>
      </section>

      <section className="paper">
        <h2>What happened</h2>
        <Listen id={`verdict:${view.id}`} text={heading!} />
        <p>{reveal.summary}</p>
        <dl className="truths"><dt>Motive</dt><dd>{reveal.motive}</dd><dt>Method</dt><dd>{reveal.method}</dd></dl>
      </section>

      <Reconstruction reveal={reveal} />

      <section className="paper"><h2>Your score</h2>
        <ul className="lines">{reveal.lines.map((l) => <li key={l.label}><span>{l.label}</span><b>{l.points}{l.outOf > 0 && ` / ${l.outOf}`}</b></li>)}</ul>
      </section>

      <section className="paper"><h2>Who lied</h2>
        <ul className="liars">{reveal.lies.map((l, i) => (
          <li key={i}><p><b>{nameOf(l.suspectId)}</b> <span className={`mini-stamp${l.broken ? '' : ' is-missed'}`}>{l.broken ? 'You broke this' : 'Got away with it'}</span></p><p className="struck-out">{l.claim}</p><p>{l.truth}</p><p className="why">Why: {l.reason}</p></li>
        ))}</ul>
      </section>

      <section className="paper"><h2>The clues that mattered</h2>
        <p>{missed === 0 ? 'You found every one.' : `You missed ${missed}.`}</p><Items items={reveal.clues} />
        <h2>The false trails</h2><Items items={reveal.redHerrings} />
      </section>
      <a className="button button-main" href="#/">Back to the cases</a>
    </div>
  );
}

const Items = ({ items }: { items: Explained[] }) => (
  <ul className="explained">{items.map((c) => (
    <li key={c.name} className={c.found ? '' : 'is-missed'}><EvidenceArt kind={c.kind} /><div><p><b>{c.name}</b> {!c.found ? <span className="mini-stamp is-missed">Missed</span> : c.used && <span className="mini-stamp">You used this</span>}</p><p>{c.text}</p></div></li>
  ))}</ul>
);

/** The evening replayed on the floor plan. Plays by itself unless the player prefers less motion. */
function Reconstruction({ reveal }: { reveal: Reveal }) {
  const { view } = useGame();
  const [start, end] = [minutes(reveal.starts), minutes(reveal.ends)];
  const murder = minutes(reveal.murderAt);
  const first = Math.max(start, ...reveal.moments.slice(1, 2).map((m) => minutes(m.at) - 8));
  const calm = useMemo(() => matchMedia('(prefers-reduced-motion: reduce)').matches, []);
  const [now, setNow] = useState(first);
  const [playing, setPlaying] = useState(false);

  const moment = reveal.moments.filter((m) => minutes(m.at) <= now).at(-1);
  const next = reveal.moments.find((m) => minutes(m.at) > now);
  const seen = useRef(moment?.at);
  useEffect(() => { if (moment?.at !== seen.current) { seen.current = moment?.at; play(moment?.at === reveal.murderAt ? 'strike' : 'tick'); } }, [moment?.at]);
  useEffect(() => {
    if (!playing) return;
    if (now >= end) { setPlaying(false); return; }
    // Linger when something happens, and hurry through the quiet.
    const eventful = reveal.moments.some((m) => minutes(m.at) === now);
    const timer = setTimeout(() => setNow(now + 1), eventful ? 2600 : 260);
    return () => clearTimeout(timer);
  }, [playing, now, end, reveal.moments]);

  const rooms = new Map(view.rooms.map((r) => [r.id, r.plan]));
  const wide = Math.max(...view.rooms.map((r) => r.plan.x + r.plan.width));
  const tall = Math.max(...view.rooms.map((r) => r.plan.y + r.plan.height));

  const whereabouts = reveal.people.map((p) => reveal.movements.filter((m) => m.personId === p.id && minutes(m.from) <= now).at(-1)?.roomId ?? '');

  return (
    <section className="paper reconstruction">
      <h2>The evening, minute by minute</h2>
      <p className="now"><time>{clock(now)}</time><span aria-live="polite">{moment?.text}</span></p>
      <FloorMap rooms={view.rooms} passages={view.passages} marked={now >= murder ? reveal.murderRoomId : undefined}>
        {reveal.people.map((person, i) => {
          const plan = rooms.get(whereabouts[i]!);
          if (!plan) return null;
          // Stand people in rows along the bottom of the room, clear of its name.
          const slot = whereabouts.slice(0, i).filter((r) => r === whereabouts[i]).length;
          const perRow = Math.floor(plan.width / 1.3);
          const dead = i === 0 && now >= murder;
          const left = ((plan.x + 0.8 + (slot % perRow) * 1.25) / wide) * 100;
          const top = ((plan.y + plan.height - 0.8 - Math.floor(slot / perRow) * 1.25) / tall) * 100;
          return <span key={person.id} className={`token${person.id === reveal.killerId ? ' is-killer' : ''}${dead ? ' is-dead' : ''}`} style={{ left: `${left}%`, top: `${top}%` }} title={person.name}>{initials(person.name)}</span>;
        })}
      </FloorMap>
      <div className="player">
        {!calm && <button className="button button-ink" onClick={() => { if (now >= end) setNow(first); setPlaying(!playing); }}><Icon name={playing ? 'pause' : 'play'} /> {playing ? 'Pause' : now >= end ? 'Replay' : 'Play'}</button>}
        <button className="button" data-sound="none" disabled={!next} onClick={() => { setPlaying(false); setNow(minutes(next!.at)); }}>Next moment</button>
        <input type="range" min={start} max={end} value={now} aria-label="Time" aria-valuetext={clock(now)} onChange={(e) => { setPlaying(false); setNow(Number(e.target.value)); }} />
      </div>
      <ul className="key">{reveal.people.map((p) => <li key={p.id}><b>{initials(p.name)}</b> {p.name}</li>)}</ul>
    </section>
  );
}
