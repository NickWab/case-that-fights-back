import { useEffect, useRef } from 'react';
import { EvidenceArt } from '../art/EvidenceArt';
import { play } from '../audio/engine';
import { hushOnly, sayOnce } from '../audio/voice';
import { useGame } from '../game';
import { go } from '../route';

/** New evidence slides out of its envelope. */
export function FindDialog() {
  const { view, finds, dismissFind } = useGame();
  const dialog = useRef<HTMLDialogElement>(null);
  const item = view.evidence.find((e) => e.id === finds[0]);
  useEffect(() => {
    const element = dialog.current;
    if (item && element && !element.open) { element.showModal(); play('envelope'); sayOnce(`evidence:${item.id}`, `${item.name}. ${item.description}`); }
  }, [item]);
  if (!item) return null;

  const close = () => { hushOnly(`evidence:${item.id}`); dialog.current?.close(); dismissFind(); };
  return (
    <dialog ref={dialog} key={item.id} className="find" aria-labelledby="find-name" onCancel={(e) => { e.preventDefault(); close(); }}>
      <div className="envelope" aria-hidden="true">
        <div className="envelope-back" />
        <div className="envelope-item"><EvidenceArt kind={item.kind} /></div>
        <svg className="envelope-front" viewBox="0 0 280 170"><path d="M0 0l140 92L280 0v170H0Z" fill="#c3a96f" stroke="#241c14" strokeWidth="2" /><path d="M0 170l108-98M280 170l-108-98" stroke="#241c14" strokeWidth="1.500" opacity=".45" fill="none" /></svg>
        <span className="envelope-stamp">Evidence</span>
      </div>
      <div className="find-text">
        <h2 id="find-name">{item.name}</h2>
        <p>{item.description}</p>
        <button className="button button-main" data-sound="page" onClick={() => { close(); go('case', view.id, 'evidence', item.id); }}>Look closer</button>
        <button className="button button-quiet" data-sound="shut" onClick={close}>Keep going</button>
      </div>
    </dialog>
  );
}
