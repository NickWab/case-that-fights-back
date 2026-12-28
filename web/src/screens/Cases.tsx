import { useEffect, useRef, useState } from 'react';
import { ApiError, newId, send } from '../api';
import { play } from '../audio/engine';
import { NewCase } from '../parts/NewCase';
import { SoundSettings } from '../parts/SoundSettings';
import { go, link } from '../route';
import type { CaseSummary, Cover } from '../types';

const when = new Intl.DateTimeFormat(undefined, { weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });

export function Cases() {
  const [cases, setCases] = useState<CaseSummary[]>();
  const [covers, setCovers] = useState<Cover[]>([]);
  const [opening, setOpening] = useState<string>();
  const [problem, setProblem] = useState<string>();
  const [ai, setAi] = useState<boolean>();
  const [tidying, setTidying] = useState(false);
  const [removing, setRemoving] = useState<string>();
  const start = useRef(newId());

  useEffect(() => { send<{ suspects: 'ai' | 'script' }>('GET', '/about').then((about) => setAi(about.suspects === 'ai')).catch(() => {}); }, []);
  const [fresh, setFresh] = useState<string>();
  useEffect(() => { send<CaseSummary[]>('GET', '/cases').then(setCases).catch(() => setProblem('The case list would not open.')); }, []);
  useEffect(() => { send<Cover[]>('GET', '/library').then(setCovers).catch(() => {}); }, []);

  async function open(caseId: string) {
    setOpening(caseId);
    try {
      const made = await send<CaseSummary>('POST', '/cases', { actionId: start.current, caseId });
      go('case', made.id, 'briefing');
    } catch (error) {
      setProblem(error instanceof ApiError ? error.message : 'That case would not open.');
      setOpening(undefined);
      start.current = newId();
    }
  }

  async function remove(id: string) {
    setRemoving(undefined);
    try {
      await send('DELETE', `/cases/${id}`);
      play('crumple');
      setCases((now) => now?.filter((c) => c.id !== id));
    } catch { setProblem('That case would not go.'); }
  }

  const [latest, ...others] = (cases ?? []).filter((c) => c.id !== fresh);
  const progress = (c: CaseSummary) => c.closed ? 'Closed' : `${c.evidenceFound} of ${c.evidenceTotal} pieces of evidence · ${c.questions} ${c.questions === 1 ? 'question' : 'questions'} asked`;

  return (
    <main className="cases">
      <header className="cases-head">
        <h1>The Case That Fights Back</h1>
        <p>Four suspects. One of them did it. All of them have something to hide.</p>
      </header>

      {!cases && !problem && <p className="loading" role="status">Unlocking the cabinet…</p>}
      {problem && <p className="problem" role="alert">{problem}</p>}

      {latest && (
        <a className="folder folder-main" data-sound="folder" href={link('case', latest.id, latest.closed ? 'accuse' : 'suspects')}>
          <span className="folder-tab">{latest.closed ? 'Closed' : 'Open case'}</span>
          <strong>{latest.title}</strong>
          <span>{progress(latest)}</span>
          <span className="folder-action">{latest.closed ? 'Read the verdict' : 'Continue'}</span>
        </a>
      )}

      {cases && <NewCase onFresh={setFresh} />}

      {(others.length > 0 || tidying) && latest && (
        <section className="cabinet">
          <h2>In the cabinet</h2>
          <ul>
            {(tidying ? [latest, ...others] : others).map((c) => (
              <li key={c.id}>
                <a data-sound="folder" href={link('case', c.id, c.closed ? 'accuse' : 'suspects')}><strong>{c.title}</strong><span>{progress(c)}</span><span>Last opened {when.format(new Date(c.updatedAt))}</span></a>
                {tidying && (removing === c.id
                  ? <p className="cabinet-remove">Throw this case away for good? <button className="button button-small button-main" onClick={() => remove(c.id)}>Throw it away</button> <button className="button button-small" onClick={() => setRemoving(undefined)}>Keep it</button></p>
                  : <p className="cabinet-remove"><button className="button button-small" onClick={() => setRemoving(c.id)} aria-label={`Remove ${c.title}`}>Remove</button></p>)}
              </li>
            ))}
          </ul>
        </section>
      )}
      {latest && <button className="button button-quiet tidy" onClick={() => { setTidying(!tidying); setRemoving(undefined); }}>{tidying ? 'Done' : 'Remove old cases'}</button>}

      {cases && covers.length > 0 && (
        <section className="cabinet">
          <h2>Hand-written cases</h2>
          <ul>
            {covers.map((c) => (
              <li key={c.id}>
                <button className="cover" data-sound="folder" disabled={opening !== undefined} onClick={() => open(c.id)}>
                  <strong>{c.title}</strong><span>{c.note}</span>
                  <span className="cabinet-action">{opening === c.id ? 'Opening…' : cases.some((x) => x.title === c.title) ? 'Start it afresh' : 'Open the case'}</span>
                </button>
              </li>
            ))}
          </ul>
        </section>
      )}

      {ai !== undefined && <p className="cases-note">{ai ? 'The suspects are played by AI. Ask them anything.' : 'The suspects follow a script, so they only know certain topics.'}</p>}

      <section className="cabinet"><h2>Sound</h2><SoundSettings /></section>
    </main>
  );
}
