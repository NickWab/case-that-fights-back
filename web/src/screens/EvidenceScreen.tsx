import { useEffect, useState } from 'react';
import { EvidenceArt, spots } from '../art/EvidenceArt';
import { say, sayOnce } from '../audio/voice';
import { useGame } from '../game';
import { Icon } from '../parts/Icon';
import { Listen } from '../parts/Listen';
import { go, link } from '../route';
import type { Evidence } from '../types';

export function EvidenceScreen({ openId }: { openId: string | undefined }) {
  const { view } = useGame();
  const open = view.evidence.find((e) => e.id === openId);
  return (
    <div className={`evidence${open ? ' has-open' : ''}`}>
      <section className="exhibits">
        <h1>Evidence</h1>
        <p className="tally">{view.evidence.length} of {view.evidenceTotal} found{view.evidence.length < view.evidenceTotal && !view.closed && <>. <a href={link('case', view.id, 'briefing')}>Search the scene</a></>}</p>
        <ul>
          {view.evidence.map((item, i) => {
            const unread = item.details.filter((d) => d.text === undefined).length;
            return (
              <li key={item.id}>
                <a className="exhibit" data-sound="page" href={link('case', view.id, 'evidence', item.id)} aria-current={item === open ? 'true' : undefined}>
                  <EvidenceArt kind={item.kind} />
                  <span className="exhibit-tag"><small>Exhibit {i + 1}</small><strong>{item.name}</strong>{unread > 0 && !view.closed && <em>Look closer</em>}</span>
                </a>
              </li>
            );
          })}
        </ul>
      </section>
      {open && <Inspect key={open.id} item={open} number={view.evidence.indexOf(open) + 1} />}
    </div>
  );
}

function Inspect({ item, number }: { item: Evidence; number: number }) {
  const { view, inspect } = useGame();
  const [near, setNear] = useState<number>();
  const [turned, setTurned] = useState(false);
  const places = spots[item.kind];
  const place = near === undefined ? undefined : places[near];

  const describe = [`${item.name}. ${item.description}`, ...item.details.flatMap((d) => (d.text === undefined ? [] : [`${d.label}. ${d.text}`]))].join(' ');
  useEffect(() => { sayOnce(`evidence:${item.id}`, describe); }, []);

  // Something just noticed is read out as soon as the server has said what it is.
  const [looking, setLooking] = useState<number>();
  const noticed = looking === undefined ? undefined : item.details[looking]!.text;
  useEffect(() => { if (noticed) { say(`evidence:${item.id}`, noticed); setLooking(undefined); } }, [noticed]);

  async function look(index: number) {
    setTurned(false);
    setNear(near === index ? undefined : index);
    if (item.details[index]!.text === undefined && !view.closed) { setLooking(index); await inspect(item.id, index); }
  }

  return (
    <section className="inspect" aria-label={item.name}>
      <button className="button button-small inspect-back" data-sound="shut" onClick={() => go('case', view.id, 'evidence')}><Icon name="back" /> All evidence</button>
      <div className={`turner${turned ? ' is-turned' : ''}`}>
        <div className="turner-front" inert={turned}>
          <div className="lens" style={place && { transform: 'scale(2.1)', transformOrigin: `${(place[0] / 240) * 100}% ${(place[1] / 180) * 100}%` }}>
            <EvidenceArt kind={item.kind} />
            {item.details.map((detail, i) => {
              const [x, y] = places[i % places.length]!;
              return (
                <button key={detail.label} className={`mark${detail.text !== undefined ? ' is-read' : ''}`} style={{ left: `${(x / 240) * 100}%`, top: `${(y / 180) * 100}%` }}
                  data-sound="inspect" onClick={() => look(i)} aria-label={`Look at: ${detail.label}`} hidden={near !== undefined}><span>{i + 1}</span></button>
              );
            })}
          </div>
          {near !== undefined && <button className="button button-small lens-out" onClick={() => setNear(undefined)}>Step back</button>}
        </div>
        <div className="turner-back" inert={!turned}>
          <p className="form-title">Exhibit {number}</p>
          <dl><dt>Item</dt><dd>{item.name}</dd><dt>Found</dt><dd>{item.where}</dd></dl>
        </div>
      </div>
      <div className="paper inspect-text">
        <div className="inspect-head"><h2>{item.name}</h2><button className="icon-button" data-sound="page" onClick={() => { setNear(undefined); setTurned(!turned); }} aria-label={turned ? 'Turn to the front' : 'Turn over'}><Icon name="flip" /></button></div>
        <Listen id={`evidence:${item.id}`} text={describe} />
        <p>{item.description}</p>
        <ol className="details">
          {item.details.map((detail, i) => (
            <li key={detail.label} className={near === i ? 'is-near' : ''}>
              {detail.text === undefined
                ? <button className="button button-ink" data-sound="inspect" disabled={view.closed} onClick={() => look(i)}><Icon name="search" /> Look at the {detail.label.toLowerCase()}</button>
                : <button className="detail-read" data-sound="inspect" onClick={() => look(i)}><strong>{detail.label}</strong><span>{detail.text}</span></button>}
            </li>
          ))}
        </ol>
      </div>
    </section>
  );
}
