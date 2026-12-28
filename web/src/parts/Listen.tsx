import { useAudioSettings } from '../audio/settings';
import { hush, say, useSpeaking } from '../audio/voice';
import { Icon } from './Icon';

/** Reads something out, or stops reading it. Only there when voices are on. */
export function Listen({ id, text, who, label = 'Read aloud', small = false }: { id: string; text: string; who?: string; label?: string; small?: boolean }) {
  const { voices } = useAudioSettings();
  const speaking = useSpeaking() === id;
  if (!voices) return null;
  const act = () => (speaking ? hush() : say(id, text, who));
  return small
    ? <button type="button" className="icon-button listen" data-sound="none" onClick={act} aria-label={speaking ? 'Stop' : label}><Icon name={speaking ? 'pause' : 'sound'} /></button>
    : <button type="button" className="button button-small listen" data-sound="none" onClick={act}><Icon name={speaking ? 'pause' : 'sound'} /> {speaking ? 'Stop' : label}</button>;
}
