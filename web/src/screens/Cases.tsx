import { useEffect, useRef, useState } from 'react';
import { ApiError, newId, send } from '../api';
import { Icon } from '../parts/Icon';
import { go, link } from '../route';
import { setSound, soundOn } from '../sound';
import type { CaseSummary } from '../types';

const when = new Intl.DateTimeFormat(undefined, { weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });

export function Cases() {
  const [cases, setCases] = useState<CaseSummary[]>();
  const [opening, setOpening] = useState(false);
  const [problem, setProblem] = useState<string>();
  const [sound, setSoundState] = useState(soundOn);
  const [ai, setAi] = useState<boolean>();
  const start = useRef(newId());

  useEffect(() => { send<{ suspects: 'ai' | 'script' }>('GET', '/about').then((about) => setAi(about.suspects === 'ai')).catch(() => {}); }, []);
  useEffect(() => { send<CaseSummary[]>('GET', '/cases').then(setCases).catch(() => setProblem('The case list would not open.')); }, []);

  async function open() {
    setOpening(true);
    try {
      const made = await send<CaseSummary>('POST', '/cases', { actionId: start.current });
      go('case', made.id, 'briefing');
    } catch (error) {
      setProblem(error instanceof ApiError ? error.message : 'That case would not open.');
      setOpening(false);
    }
  }

  const [latest, ...others] = cases ?? [];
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
        <a className="folder folder-main" href={link('case', latest.id, latest.closed ? 'accuse' : 'suspects')}>
          <span className="folder-tab">{latest.closed ? 'Closed' : 'Open case'}</span>
          <strong>{latest.title}</strong>
          <span>{progress(latest)}</span>
          <span className="folder-action">{latest.closed ? 'Read the verdict' : 'Continue'}</span>
        </a>
      )}

      {cases && (
        <button className={latest ? 'folder folder-new' : 'folder folder-main folder-new'} onClick={open} disabled={opening}>
          <span className="folder-tab">New file</span>
          <strong>The Dark at Hollin Observatory</strong>
          <span>Snowed in on a ridge, winter 1954. A hand-written case.</span>
          <span className="folder-action">{opening ? 'Opening…' : latest ? 'Start it afresh' : 'Open the case'}</span>
        </button>
      )}

      {others.length > 0 && (
        <section className="cabinet">
          <h2>In the cabinet</h2>
          <ul>
            {others.map((c) => (
              <li key={c.id}><a href={link('case', c.id, c.closed ? 'accuse' : 'suspects')}><strong>{c.title}</strong><span>{progress(c)}</span><span>Last opened {when.format(new Date(c.updatedAt))}</span></a></li>
            ))}
          </ul>
        </section>
      )}

      {ai !== undefined && <p className="cases-note">{ai ? 'The suspects are played by AI. Ask them anything.' : 'The suspects follow a script, so they only know certain topics.'}</p>}

      <button className="button button-quiet sound" aria-pressed={sound} onClick={() => { setSound(!sound); setSoundState(!sound); }}>
        <Icon name={sound ? 'sound' : 'mute'} /> Sound {sound ? 'on' : 'off'}
      </button>
    </main>
  );
}
