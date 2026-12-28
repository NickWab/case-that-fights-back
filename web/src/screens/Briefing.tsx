import { useEffect, useState } from 'react';
import { Scenery } from '../art/Scenery';
import { useGame } from '../game';
import { sayOnce } from '../audio/voice';
import { FloorMap } from '../parts/FloorMap';
import { Icon } from '../parts/Icon';
import { Listen } from '../parts/Listen';
import { Sheet } from '../parts/Sheet';
import { link } from '../route';

export function Briefing() {
  const { view, search } = useGame();
  const [roomId, setRoomId] = useState<string>();
  const [searching, setSearching] = useState<string>();
  const room = view.rooms.find((r) => r.id === roomId);

  const report = `${view.title}. ${view.placeDescription} The victim. ${view.victim.name}, ${view.victim.age}. ${view.victim.occupation}. ${view.victim.description} What we know. ${view.openingFacts.join(' ')}`;
  // Read out on the first visit only. A returning detective knows the file.
  useEffect(() => { if (!view.closed && view.questions === 0) sayOnce(`report:${view.id}`, report); }, []);

  async function look(spotId: string) {
    setSearching(spotId);
    const result = await search(spotId);
    setSearching(undefined);
    if (result?.found.length) setRoomId(undefined);
  }

  return (
    <div className="briefing">
      <article className="paper report">
        <figure className="clipped"><Scenery kind={view.scenery} /><figcaption>{view.place}</figcaption></figure>
        <h1>{view.title}</h1>
        <Listen id={`report:${view.id}`} text={report} label="Read the file aloud" />
        <p>{view.placeDescription}</p>
        <h2>The victim</h2>
        <p><strong>{view.victim.name}</strong>, {view.victim.age}. {view.victim.occupation}. {view.victim.description}</p>
        <h2>What we know</h2>
        <ol className="facts">{view.openingFacts.map((fact) => <li key={fact}>{fact}</li>)}</ol>
      </article>

      <section className="paper scene" aria-labelledby="scene">
        <h2 id="scene">Search the scene</h2>
        <p>{view.closed ? 'The case is closed.' : 'Tap a room to look around it.'}</p>
        <FloorMap rooms={view.rooms} passages={view.passages} onOpen={(r) => setRoomId(r.id)} />
        {!view.closed && <a className="button button-ink" data-sound="page" href={link('case', view.id, 'suspects')}>Question the suspects</a>}
      </section>

      {room && (
        <Sheet title={room.name} onClose={() => setRoomId(undefined)}>
          <p>{room.description}</p>
          {room.locked && <p className="locked"><Icon name="lock" /> {room.locked}</p>}
          <ul className="spots">
            {room.spots.map((spot) => (
              <li key={spot.id}>
                {spot.searched
                  ? <div className="spot-done"><strong>{spot.name}</strong><p>{spot.result}</p></div>
                  : <button className="button button-ink" disabled={view.closed || searching !== undefined} data-sound="search" onClick={() => look(spot.id)}><Icon name="search" /> {searching === spot.id ? 'Searching…' : `Search the ${spot.name.toLowerCase()}`}</button>}
              </li>
            ))}
          </ul>
        </Sheet>
      )}
    </div>
  );
}
