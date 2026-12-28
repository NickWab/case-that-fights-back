import { useEffect, useRef, useState, useSyncExternalStore, type ReactNode } from 'react';
import { connection } from './api';
import { setScene } from './audio/engine';
import { castVoices, hush } from './audio/voice';
import { GameProvider, useGame } from './game';
import { FindDialog } from './parts/FindDialog';
import { Icon, type IconName } from './parts/Icon';
import { Sheet } from './parts/Sheet';
import { SoundSettings } from './parts/SoundSettings';
import { go, link, useRoute } from './route';
import { Accuse } from './screens/Accuse';
import { BoardScreen } from './screens/BoardScreen';
import { Briefing } from './screens/Briefing';
import { Cases } from './screens/Cases';
import { EvidenceScreen } from './screens/EvidenceScreen';
import { Interrogation } from './screens/Interrogation';
import { RevealScreen } from './screens/RevealScreen';
import { Suspects } from './screens/Suspects';
import { Timeline } from './screens/Timeline';

const tabs: { id: string; label: string; icon: IconName }[] = [
  { id: 'suspects', label: 'Suspects', icon: 'suspects' },
  { id: 'evidence', label: 'Evidence', icon: 'evidence' },
  { id: 'board', label: 'Board', icon: 'board' },
  { id: 'timeline', label: 'Timeline', icon: 'timeline' },
  { id: 'accuse', label: 'Accuse', icon: 'accuse' },
];

export function App() {
  const [area, id, screen, item] = useRoute();
  return (
    <>
      {area === 'case' && id
        ? <GameProvider key={id} id={id} onMissing={() => go()}><Shell screen={screen ?? 'briefing'} item={item} /></GameProvider>
        : <Cases />}
      <ConnectionBar />
    </>
  );
}

function Shell({ screen, item }: { screen: string; item: string | undefined }) {
  const { view, live, notice, say } = useGame();
  const main = useRef<HTMLElement>(null);
  const suspect = view.suspects.find((s) => s.id === item);
  const [settings, setSettings] = useState(false);
  const inRoom = screen === 'suspects' && suspect !== undefined;

  castVoices(view.suspects);
  useEffect(() => { setScene(inRoom ? 'room' : 'desk'); return () => setScene('desk'); }, [inRoom]);
  // Nobody keeps talking after the player has walked away.
  useEffect(() => hush, [screen, item]);

  // Announce the new screen and start it from the top.
  useEffect(() => { main.current?.scrollTo(0, 0); main.current?.focus({ preventScroll: true }); }, [screen, item]);
  useEffect(() => {
    if (!notice) return;
    const timer = setTimeout(() => say(undefined), 6000);
    return () => clearTimeout(timer);
  }, [notice, say]);

  let content: ReactNode;
  if (screen === 'suspects') content = suspect ? <Interrogation key={suspect.id} suspect={suspect} /> : <Suspects />;
  else if (screen === 'evidence') content = <EvidenceScreen openId={item} />;
  else if (screen === 'board') content = <BoardScreen />;
  else if (screen === 'timeline') content = <Timeline />;
  else if (screen === 'accuse') content = view.closed ? <RevealScreen /> : <Accuse />;
  else content = <Briefing />;

  const full = (screen === 'suspects' && suspect) || screen === 'board';
  return (
    <div className="shell">
      <header className="topbar">
        <a className="topbar-back" href="#/" data-sound="shut"><Icon name="back" /><span>Cases</span></a>
        <p className="topbar-title">{view.title}</p>
        <a className="topbar-file" href={link('case', view.id, 'briefing')} data-sound="folder" aria-current={screen === 'briefing' ? 'page' : undefined}><Icon name="map" /><span>Scene</span></a>
        <button className="icon-button" onClick={() => setSettings(true)} aria-label="Sound and voices"><Icon name="sound" /></button>
      </header>
      <main ref={main} tabIndex={-1} className={full ? 'main main-full' : 'main'}>{content}</main>
      <nav className="tabs" aria-label="Case file">
        {tabs.map((tab) => (
          <a key={tab.id} href={link('case', view.id, tab.id)} data-sound="page" aria-current={screen === tab.id ? 'page' : undefined}>
            <Icon name={tab.icon} />
            <span>{tab.id === 'accuse' && view.closed ? 'Verdict' : tab.label}</span>
            {tab.id === 'suspects' && Object.keys(live).length > 0 && !suspect && <i className="dot"><span className="sr">Someone is answering</span></i>}
          </a>
        ))}
      </nav>
      <div className="notice" role="status">{notice && <p>{notice}</p>}</div>
      <FindDialog />
      {settings && <Sheet title="Sound" onClose={() => setSettings(false)}><SoundSettings /></Sheet>}
    </div>
  );
}

function ConnectionBar() {
  const lost = useSyncExternalStore(connection.subscribe, connection.isLost);
  return (
    <div role="alert">
      {lost && (
        <div className="lost">
          <p><strong>Connection lost.</strong> Everything up to now is saved.</p>
          <button className="button" onClick={connection.retry}>Try again</button>
        </div>
      )}
    </div>
  );
}
