import { useEffect, useRef, useState } from 'react';
import { ApiError, newId, send } from '../api';
import { play } from '../audio/engine';
import { go } from '../route';
import type { Making, SceneryKind } from '../types';
import { Sheet } from './Sheet';

const steps: { id: NonNullable<Making['step']>; label: string }[] = [
  { id: 'truth', label: 'Deciding what really happened' },
  { id: 'knowledge', label: 'Working out who saw what' },
  { id: 'lies', label: 'Teaching the suspects to lie' },
  { id: 'evidence', label: 'Hiding the evidence' },
  { id: 'review', label: 'Checking that it is fair' },
];
const places: { id: SceneryKind | undefined; label: string }[] = [
  { id: undefined, label: 'Surprise me' }, { id: 'manor', label: 'Country house' }, { id: 'hotel', label: 'Mountain hotel' }, { id: 'theatre', label: 'Theatre' },
  { id: 'ship', label: 'Ship' }, { id: 'island', label: 'Lighthouse' }, { id: 'abbey', label: 'Abbey' }, { id: 'observatory', label: 'Observatory' },
];
const dollars = (n: number) => `$${n.toFixed(2)}`;

/** The folder where new cases come from. The work goes on at home, whether or not the phone stays. */
export function NewCase({ onFresh }: { onFresh: (caseId: string | undefined) => void }) {
  const [making, setMaking] = useState<Making>();
  const [asking, setAsking] = useState(false);
  const [stopping, setStopping] = useState(false);
  const [place, setPlace] = useState<SceneryKind>();
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState<string>();
  const [now, setNow] = useState(Date.now());
  const action = useRef(newId());
  const working = making?.state === 'working';

  useEffect(() => { send<Making>('GET', '/making').then(setMaking).catch(() => {}); }, []);
  useEffect(() => {
    if (!working) return;
    let gone = false;
    const clock = setInterval(() => setNow(Date.now()), 1000);
    const poll = setInterval(() => {
      if (document.hidden) return;
      send<Making>('GET', '/making').then((next) => {
        if (gone) return;
        setMaking(next);
        if (next.state === 'ready') { play('envelope'); }
      }).catch(() => {});
    }, 3000);
    return () => { gone = true; clearInterval(clock); clearInterval(poll); };
  }, [working]);

  // The case is shown here until it is opened, and not in the cabinet as well.
  const fresh = making?.state === 'ready' ? making.caseId : undefined;
  useEffect(() => onFresh(fresh), [fresh]);

  /** Sends one change, and shows whatever the server says came of it. */
  async function change(method: 'POST' | 'DELETE', body?: unknown) {
    setBusy(true);
    setProblem(undefined);
    try {
      const next = await send<Making>(method, '/making', body);
      setMaking(next);
      return next;
    } catch (error) {
      setProblem(error instanceof ApiError ? error.message : 'That did not work.');
      return undefined;
    } finally {
      setBusy(false);
    }
  }

  async function begin() {
    if (!await change('POST', { actionId: action.current, scenery: place })) return;
    action.current = newId();
    setNow(Date.now());
    setAsking(false);
  }

  async function open(id: string) {
    await change('DELETE');
    go('case', id, 'briefing');
  }

  if (!making) return null;

  if (making.state === 'working') {
    const at = steps.findIndex((s) => s.id === making.step);
    const seconds = Math.max(0, Math.round((now - Date.parse(making.startedAt!)) / 1000));
    return (
      <section className="folder folder-making" aria-label="A new case is being written">
        <span className="folder-tab">Being written</span>
        <strong>A case nobody has read</strong>
        <ol className="making-steps">
          {steps.map((s, i) => <li key={s.id} className={i < at ? 'is-done' : i === at ? 'is-now' : ''} aria-current={i === at ? 'step' : undefined}>{s.label}{i < at && <span className="sr"> (done)</span>}</li>)}
        </ol>
        <span>{Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, '0')} so far · {dollars(making.spent)}</span>
        <span>It takes several minutes. You can close this page or play another case meanwhile. If something doesn't add up, it goes back a step.</span>
        {stopping
          ? <span className="making-stop"><button className="button button-ink" disabled={busy} onClick={() => { setStopping(false); void change('DELETE'); }}>Throw it away</button><button className="button" onClick={() => setStopping(false)}>Keep writing</button></span>
          : <button className="button button-small" onClick={() => setStopping(true)}>Stop</button>}
      </section>
    );
  }

  if (making.state === 'ready' && making.caseId) {
    const id = making.caseId;
    return (
      <button className="folder folder-main folder-new" data-sound="folder" disabled={busy} onClick={() => open(id)}>
        <span className="folder-tab">Just in</span>
        <strong>Your new case is ready</strong>
        <span>Nobody has read it yet. Writing it cost {dollars(making.spent)}.</span>
        <span className="folder-action">Open the case</span>
      </button>
    );
  }

  return (
    <>
      <section className="folder">
        <span className="folder-tab">New case</span>
        <strong>A case nobody has read</strong>
        {making.state === 'failed' && <span className="making-problem" role="alert">{making.problem}{making.spent > 0 && ` It cost ${dollars(making.spent)}.`}</span>}
        <span>{making.available ? 'A new victim, a new place and four new liars, written by AI and checked for fairness.' : 'New cases are written by AI. To turn that on, start the game with an API key. The README shows how.'}</span>
        {making.available && <button className="button button-ink" data-sound="page" onClick={() => setAsking(true)}>Write a new case</button>}
      </section>
      {asking && (
        <Sheet title="A new case" onClose={() => setAsking(false)}>
          <fieldset className="places">
            <legend>Where does it happen?</legend>
            {places.map((p) => (
              <label key={p.label}><input type="radio" name="place" checked={place === p.id} onChange={() => setPlace(p.id)} /><span>{p.label}</span></label>
            ))}
          </fieldset>
          <p>This will cost about <strong>{dollars(making.low)} to {dollars(making.high)}</strong> on your API key. It stops by itself at {dollars(making.limit)}.</p>
          {problem && <p className="problem" role="alert">{problem}</p>}
          <button className="button button-ink" disabled={busy} onClick={begin}>{busy ? 'Starting…' : 'Write it'}</button>
        </Sheet>
      )}
    </>
  );
}
