import { useEffect, useLayoutEffect, useRef, useState, type FormEvent } from 'react';
import { EvidenceArt } from '../art/EvidenceArt';
import { Portrait } from '../art/Portrait';
import { play } from '../audio/engine';
import { follow, useSpeaking } from '../audio/voice';
import { useGame } from '../game';
import { Icon } from '../parts/Icon';
import { Listen } from '../parts/Listen';
import { Sheet } from '../parts/Sheet';
import { link } from '../route';
import type { Crack, Suspect, Turn } from '../types';

const maxLength = 500;
const stageStamp = { held: '', denial: 'Denies it', partialAdmission: 'Gives ground', truth: 'Lie exposed' } as const;

export function Interrogation({ suspect }: { suspect: Suspect }) {
  const { view, live, speak, retryReply } = useGame();
  const [drawer, setDrawer] = useState(false);
  const [notes, setNotes] = useState(false);
  const record = useRef<HTMLDivElement>(null);
  const reply = live[suspect.id];
  const busy = reply !== undefined && !reply.error;
  const surname = suspect.name.split(' ').at(-1)!;

  // A question shows at once, even before the server has it.
  const turns: Turn[] = reply && !suspect.turns.some((t) => t.id === reply.turn.id)
    ? [...suspect.turns, { ...reply.turn, found: [] }] : suspect.turns;
  const last = turns.at(-1);

  // Follow the conversation, unless the player has scrolled up to reread.
  const following = useRef(true);
  const lastTop = useRef(0);
  useLayoutEffect(() => {
    const box = record.current;
    if (box && following.current) box.scrollTop = box.scrollHeight;
  }, [turns.length, reply?.text, reply?.error, suspect.cracks]);
  useEffect(() => {
    const box = record.current!;
    const keep = new ResizeObserver(() => { if (following.current) box.scrollTop = box.scrollHeight; });
    keep.observe(box);
    return () => keep.disconnect();
  }, []);

  const act = (body: Parameters<typeof speak>[1]) => { following.current = true; speak(suspect.id, body); };
  const pressable = suspect.cracks.filter((c) => c.canPress);
  // React to a lie breaking now, not to one that broke before the player walked in.
  const [lastOnEntry] = useState(last?.id);
  const struck = last?.id !== lastOnEntry ? last?.moved : undefined;

  // Only what is said from now on is spoken. Earlier answers have a button.
  const [heardOnEntry] = useState(last?.reply === undefined ? undefined : last.id);
  const words = last?.reply ?? (reply?.error ? undefined : reply?.text);
  useEffect(() => { if (last && last.id !== heardOnEntry && words) follow(`turn:${last.id}`, suspect.id, words, last.reply !== undefined); }, [last?.id, words, last?.reply]);
  const talking = useSpeaking()?.startsWith('turn:') ?? false;

  return (
    <div className="room">
      <section className={`sitter${struck ? ` is-struck` : ''}${talking ? ' is-talking' : ''}`} aria-label={suspect.name}>
        <div className="sitter-photo" key={struck ? last!.id : 'still'}><Portrait look={suspect.look} mood={suspect.mood} name={suspect.name} thinking={busy && !reply.text} /></div>
        <div className="sitter-card">
          <a className="sitter-back" href={link('case', view.id, 'suspects')} data-sound="door" aria-label="All suspects"><Icon name="back" /></a>
          <h1>{suspect.name}</h1>
          <p>{suspect.occupation}</p>
          <button className="button button-small" data-sound="folder" onClick={() => setNotes(true)}>Statement</button>
        </div>
      </section>

      <section className="record" aria-label="Interview record">
        <div className="record-scroll" ref={record} tabIndex={0}
          onScroll={(e) => { const b = e.currentTarget;
            // Only moving upwards counts as leaving. The box shrinking under an opening keyboard does not.
            if (b.scrollHeight - b.scrollTop - b.clientHeight < 60) following.current = true;
            else if (b.scrollTop < lastTop.current - 2) following.current = false;
            lastTop.current = b.scrollTop;
          }}>
          <p className="record-opening"><b>Statement of {suspect.name} <Listen small id={`turn:statement-${suspect.id}`} who={suspect.id} text={suspect.statement} label="Hear the statement" /></b>{suspect.statement}</p>
          {turns.map((turn) => {
            const speaking = reply?.turn.id === turn.id ? reply : undefined;
            const text = turn.reply ?? speaking?.text;
            return (
              <div className="exchange" key={turn.id}>
                <Question turn={turn} />
                <div className="answer">
                  <b>{surname} {turn.reply && <Listen small id={`turn:${turn.id}`} who={suspect.id} text={turn.reply} label="Hear this answer" />}</b>
                  {speaking?.error
                    ? <p className="failed">{speaking.error} <button className="button button-small" onClick={() => retryReply(suspect.id)}>Try again</button></p>
                    : text ? <p>{text}{speaking && <i className="nib" />}</p>
                    : <p className="pondering">considers the question<i>.</i><i>.</i><i>.</i></p>}
                </div>
                {turn.reply && turn.moved && turn.moved !== 'held' && <span className={`stamp stamp-red${struck && turn === last ? ' is-new' : ''}`}>{stageStamp[turn.moved]}</span>}
              </div>
            );
          })}
          <div className="sr" aria-live="polite">{!busy && last?.reply ? `${surname}: ${last.reply}` : ''}</div>
        </div>

        {view.closed ? <p className="closed-note">The case is closed. This is the record as it stood.</p> : (
          <div className="asking">
            {pressable.map((c) => (
              <button key={c.claimId} className="press" data-sound="press" disabled={busy} onClick={() => act({ kind: 'press', claimId: c.claimId })}>
                <strong>Press the point</strong><span>“{c.claim}”</span>
              </button>
            ))}
            <Composer key={suspect.id} draftKey={`draft:${view.id}:${suspect.id}`} busy={busy} blocked={reply?.error !== undefined}
              onAsk={(text) => act({ kind: 'ask', text })} onPresent={() => setDrawer(true)} />
          </div>
        )}
      </section>

      {!view.closed && <Beside suspect={suspect} busy={busy || reply?.error !== undefined} onPresent={(evidenceId) => act({ kind: 'present', evidenceId })} />}

      {drawer && (
        <Sheet title="Present evidence" onClose={() => setDrawer(false)}>
          <ul className="tray">
            {view.evidence.map((item) => (
              <li key={item.id}>
                <button data-sound="place" disabled={busy} onClick={() => { setDrawer(false); act({ kind: 'present', evidenceId: item.id }); }}>
                  <EvidenceArt kind={item.kind} /><strong>{item.name}</strong>
                  {suspect.turns.some((t) => t.evidenceId === item.id) && <span>Already shown</span>}
                </button>
              </li>
            ))}
          </ul>
        </Sheet>
      )}
      {notes && (
        <Sheet title={suspect.name} onClose={() => setNotes(false)}>
          <p>{suspect.publicFacts}</p>
          <h3>Statement on file</h3>
          <p className="statement">“{suspect.statement}”</p>
          {suspect.cracks.length > 0 && <><h3>Where the story breaks</h3><ul className="cracks">{suspect.cracks.map((c) => <CrackNote key={c.claimId} crack={c} />)}</ul></>}
        </Sheet>
      )}
    </div>
  );
}

/** On a wide desk the evidence lies next to the interview. Hidden on smaller screens, which use the drawer. */
function Beside({ suspect, busy, onPresent }: { suspect: Suspect; busy: boolean; onPresent: (evidenceId: string) => void }) {
  const { view } = useGame();
  const [openId, setOpenId] = useState<string>();
  return (
    <section className="beside" aria-label="Evidence">
      <h2>Evidence</h2>
      <ul>
        {view.evidence.map((item) => {
          const open = item.id === openId;
          return (
            <li key={item.id} className={open ? 'is-open' : ''}>
              <button className="beside-item" data-sound="page" aria-expanded={open} onClick={() => setOpenId(open ? undefined : item.id)}><EvidenceArt kind={item.kind} /><strong>{item.name}</strong></button>
              {open && (
                <div className="beside-open">
                  <p>{item.description}</p>
                  {item.details.map((d) => d.text !== undefined && <p key={d.label}><b>{d.label}:</b> {d.text}</p>)}
                  <button className="button button-ink" data-sound="place" disabled={busy} onClick={() => onPresent(item.id)}>{suspect.turns.some((t) => t.evidenceId === item.id) ? 'Present it again' : 'Present it'}</button>
                </div>
              )}
            </li>
          );
        })}
      </ul>
    </section>
  );
}

function CrackNote({ crack }: { crack: Crack }) {
  return (
    <li>
      <p className={crack.stage === 'truth' ? 'struck-out' : ''}>{crack.claim}</p>
      <p><b>{stageStamp[crack.stage]}.</b> {crack.note}</p>
      {crack.needsMoreProof && <p className="hint">Something is still being held back. More proof might shift it.</p>}
    </li>
  );
}

function Question({ turn }: { turn: Turn }) {
  const { view } = useGame();
  const item = view.evidence.find((e) => e.id === turn.evidenceId);
  if (turn.kind === 'present') return <div className="question shown">{item && <EvidenceArt kind={item.kind} />}<p>You put down the {item?.name.toLowerCase() ?? 'evidence'}.</p></div>;
  if (turn.kind === 'press') return <div className="question shown"><p>You press the point.</p></div>;
  return <div className="question"><b>You</b><p>{turn.text}</p></div>;
}

function Composer({ draftKey, busy, blocked, onAsk, onPresent }:
  { draftKey: string; busy: boolean; blocked: boolean; onAsk: (text: string) => void; onPresent: () => void }) {
  const [text, setText] = useState(() => { try { return localStorage.getItem(draftKey) ?? ''; } catch { return ''; } });
  const field = useRef<HTMLTextAreaElement>(null);
  const ready = text.trim().length > 0 && !busy && !blocked;

  useLayoutEffect(() => {
    const box = field.current!;
    box.style.height = 'auto';
    box.style.height = `${Math.min(box.scrollHeight + 2, 120)}px`;
    try { if (text) localStorage.setItem(draftKey, text); else localStorage.removeItem(draftKey); } catch { /* Private browsing. */ }
  }, [text, draftKey]);

  function submit(e?: FormEvent) {
    e?.preventDefault();
    if (!ready) return;
    play('type');
    onAsk(text.trim());
    setText('');
  }

  return (
    <form className="composer" onSubmit={submit}>
      <button type="button" className="button composer-present" data-sound="drawer" disabled={busy || blocked} onClick={onPresent}><Icon name="evidence" /><span>Present evidence</span></button>
      <div className="composer-line">
        <textarea ref={field} rows={1} value={text} maxLength={maxLength} enterKeyHint="send" aria-label="Your question" placeholder="Ask a question"
          onChange={(e) => setText(e.target.value)}
          onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) { e.preventDefault(); submit(); } }} />
        <button className="button button-main" data-sound="none" disabled={!ready}>Ask</button>
      </div>
    </form>
  );
}
