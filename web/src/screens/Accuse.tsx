import { useEffect, useRef, useState } from 'react';
import { send } from '../api';
import { EvidenceArt } from '../art/EvidenceArt';
import { Portrait } from '../art/Portrait';
import { play } from '../audio/engine';
import { useGame } from '../game';
import type { Choices, Option } from '../types';

const holdMs = 1300;

export function Accuse() {
  const { view, accuse } = useGame();
  const [choices, setChoices] = useState<Choices>();
  const [suspectId, setSuspect] = useState('');
  const [motiveId, setMotive] = useState('');
  const [methodId, setMethod] = useState('');
  const [evidenceIds, setEvidence] = useState<string[]>([]);
  useEffect(() => { send<Choices>('GET', `/cases/${view.id}/accusation`).then(setChoices).catch(() => undefined); }, [view.id]);

  if (!choices) return <p className="loading" role="status">Drawing up the charge sheet…</p>;
  const missing = [!suspectId && 'a suspect', !motiveId && 'a motive', !methodId && 'a method', !evidenceIds.length && 'some evidence'].filter(Boolean);
  const accused = view.suspects.find((s) => s.id === suspectId);

  return (
    <form className="paper accuse" onSubmit={(e) => e.preventDefault()}>
      <h1>Charge sheet</h1>
      <p>You get one accusation. After this the case is closed.</p>

      <fieldset><legend>Who killed {view.victim.name}?</legend>
        <div className="pick-faces">{view.suspects.map((s) => (
          <label key={s.id} className="pick"><input data-sound="choose" type="radio" name="suspect" checked={suspectId === s.id} onChange={() => setSuspect(s.id)} /><Portrait look={s.look} mood={s.mood} name="" /><span>{s.name}</span></label>
        ))}</div>
      </fieldset>
      <Radios legend="Why?" name="motive" options={choices.motives} value={motiveId} onChange={setMotive} />
      <Radios legend="With what?" name="method" options={choices.methods} value={methodId} onChange={setMethod} />
      <fieldset><legend>What proves it? <small>Up to {choices.maxEvidence}</small></legend>
        <div className="pick-evidence">{view.evidence.map((item) => {
          const chosen = evidenceIds.includes(item.id);
          return (
            <label key={item.id} className="pick"><input data-sound="choose" type="checkbox" checked={chosen} disabled={!chosen && evidenceIds.length >= choices.maxEvidence}
              onChange={() => setEvidence(chosen ? evidenceIds.filter((x) => x !== item.id) : [...evidenceIds, item.id])} /><EvidenceArt kind={item.kind} /><span>{item.name}</span></label>
          );
        })}</div>
      </fieldset>

      <p className="accuse-missing" role="status">{missing.length ? `Still to choose: ${missing.join(', ')}.` : `You are about to accuse ${accused!.name}.`}</p>
      <HoldButton disabled={missing.length > 0} onDone={() => accuse({ suspectId, motiveId, methodId, evidenceIds })} />
    </form>
  );
}

function Radios({ legend, name, options, value, onChange }: { legend: string; name: string; options: Option[]; value: string; onChange: (id: string) => void }) {
  return (
    <fieldset><legend>{legend}</legend>
      {options.map((o) => <label key={o.id} className="pick-line"><input data-sound="choose" type="radio" name={name} checked={value === o.id} onChange={() => onChange(o.id)} /><span>{o.text}</span></label>)}
    </fieldset>
  );
}

/** Held down on purpose, so nobody closes a case with a stray tap. Works with a finger, mouse or keyboard. */
function HoldButton({ disabled, onDone }: { disabled: boolean; onDone: () => Promise<boolean> }) {
  const [holding, setHolding] = useState(false);
  const [sent, setSent] = useState(false);
  const timer = useRef(0);
  const stop = () => { clearTimeout(timer.current); setHolding(false); };
  const start = () => {
    if (disabled || sent || holding) return;
    setHolding(true);
    play('heartbeat');
    timer.current = window.setTimeout(async () => { setHolding(false); setSent(true); play('stamp'); if (!(await onDone())) setSent(false); }, holdMs);
  };
  useEffect(() => () => clearTimeout(timer.current), []);
  return (
    <button type="button" data-sound="none" className={`hold${holding ? ' is-holding' : ''}`} disabled={disabled || sent}
      onPointerDown={start} onPointerUp={stop} onPointerLeave={stop} onPointerCancel={stop} onContextMenu={(e) => e.preventDefault()}
      onKeyDown={(e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); if (!e.repeat) start(); } }} onKeyUp={stop} onBlur={stop}>
      <span>{sent ? 'Making the charge…' : holding ? 'Keep holding…' : 'Hold to accuse'}</span>
    </button>
  );
}
