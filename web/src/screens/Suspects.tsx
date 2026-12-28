import { Portrait } from '../art/Portrait';
import { useGame } from '../game';
import { link } from '../route';

export function Suspects() {
  const { view, live } = useGame();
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
    </div>
  );
}
