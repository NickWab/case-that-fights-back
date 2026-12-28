import { useState } from 'react';
import { useGame } from '../game';

const names = { claimed: 'Claimed', proven: 'Proven', disproven: 'Disproven' } as const;

export function Timeline() {
  const { view } = useGame();
  const [person, setPerson] = useState('');
  const [provenOnly, setProvenOnly] = useState(false);
  const entries = view.timeline.filter((e) => (!person || !e.suspectId || e.suspectId === person) && (!provenOnly || e.standing === 'proven'));

  return (
    <div className="timeline">
      <h1>The evening</h1>
      <p className="lead">Statements are only claims. Evidence and broken lies prove what happened.</p>
      <div className="filters">
        <label>Whose evening <select value={person} onChange={(e) => setPerson(e.target.value)}><option value="">Everyone</option>{view.suspects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
        <label className="check"><input type="checkbox" checked={provenOnly} onChange={(e) => setProvenOnly(e.target.checked)} /> Proven only</label>
      </div>
      <ol>
        {entries.map((e, i) => (
          <li key={i} className={`entry is-${e.standing}`}>
            <time>{e.from}{e.to !== e.from && <span>to {e.to}</span>}</time>
            <div><p>{e.text}</p><p className="entry-source"><b>{names[e.standing]}</b> {e.source}</p></div>
          </li>
        ))}
      </ol>
    </div>
  );
}
