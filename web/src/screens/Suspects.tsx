import { useState } from 'react';
import { Portrait } from '../art/Portrait';
import { useGame } from '../game';
import { Listen } from '../parts/Listen';
import { Sheet } from '../parts/Sheet';
import { link } from '../route';

export function Suspects() {
  const { view, live, nudge } = useGame();
  const [stuck, setStuck] = useState(false);
  const [hint, setHint] = useState<string>();
  const [thinking, setThinking] = useState(false);

  async function think() {
    setThinking(true);
    setHint(await nudge());
    setThinking(false);
  }

  return (
    <div className="suspects">
      <h1>Suspects</h1>
      <ul>
        {view.suspects.map((s) => (
          <li key={s.id}>
            <a data-sound="door" className="photo" href={link('case', view.id, 'suspects', s.id)}>
              <Portrait look={s.look} mood={s.mood} name={s.name} />
              <span className="photo-caption">
                <strong>{s.name}, {s.age}</strong>
                <span>{s.occupation}</span>
              </span>
              <span className={`stamp${s.cracks.length ? ' stamp-red' : ''}`}>{live[s.id] ? 'Answering' : s.status}</span>
            </a>
          </li>
        ))}
      </ul>
      {!view.closed && <button className="button stuck" data-sound="page" onClick={() => { setHint(undefined); setStuck(true); }}>Stuck?</button>}
      {stuck && (
        <Sheet title="Think it over" onClose={() => setStuck(false)}>
          {hint
            ? <><p role="status">{hint}</p><Listen id={`hint:${hint}`} text={hint} label="Read the hint aloud" /></>
            : <p>You can look back over the case and see what you've missed. It never says who did it. Each hint costs 3 points.</p>}
          {!hint && <button className="button button-ink" disabled={thinking} onClick={think}>{thinking ? 'Thinking…' : 'Give me a hint'}</button>}
        </Sheet>
      )}
    </div>
  );
}
