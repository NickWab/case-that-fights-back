import { play } from '../audio/engine';
import { changeAudio, useAudioSettings } from '../audio/settings';
import { hush, say, voicesExist } from '../audio/voice';

/** Three switches: sounds, music and voices. */
export function SoundSettings() {
  const { effects, music, voices, musicVolume } = useAudioSettings();
  return (
    <div className="sound-settings">
      <Switch label="Sounds" hint="Paper, doors, typewriter" on={effects} onChange={(on) => { changeAudio({ effects: on }); if (on) play('folder'); }} />
      <Switch label="Music" hint="Slow and quiet, in the background" on={music} onChange={(on) => changeAudio({ music: on })} />
      {music && (
        <label className="volume">Music volume
          <input type="range" min={0.1} max={1} step={0.05} value={musicVolume} onChange={(e) => changeAudio({ musicVolume: Number(e.target.value) })} />
        </label>
      )}
      <Switch label="Voices" hint="Suspects speak, and files are read to you" on={voices}
        onChange={(on) => { changeAudio({ voices: on }); if (on) say('sample', 'Good evening, Inspector. The file is ready for you.'); else hush(); }} />
      {voices && !voicesExist() && <p className="hint" role="status">This browser has no voices installed, so nothing can be read out. Try Safari on an iPhone, or Chrome on Android.</p>}
    </div>
  );
}

function Switch({ label, hint, on, onChange }: { label: string; hint: string; on: boolean; onChange: (on: boolean) => void }) {
  return (
    <button type="button" className="switch" role="switch" aria-checked={on} data-sound={label === 'Sounds' ? 'none' : 'tap'} onClick={() => onChange(!on)}>
      <span><strong>{label}</strong><small>{hint}</small></span><i aria-hidden="true" />
    </button>
  );
}
