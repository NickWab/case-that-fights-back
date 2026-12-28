import { useSyncExternalStore } from 'react';

/** Everything is off until the player turns it on. */
export interface AudioSettings { effects: boolean; music: boolean; voices: boolean; musicVolume: number }

const key = 'audio';
const listeners = new Set<() => void>();

function read(): AudioSettings {
  const settings = { effects: false, music: false, voices: false, musicVolume: 0.6 };
  try {
    // An earlier version had a single switch.
    if (localStorage.getItem('sound') === 'on') settings.effects = true;
    return { ...settings, ...JSON.parse(localStorage.getItem(key) ?? '{}') };
  } catch { return settings; }
}

let current = read();
export const audioSettings = () => current;

export function changeAudio(change: Partial<AudioSettings>) {
  current = { ...current, ...change };
  try { localStorage.setItem(key, JSON.stringify(current)); } catch { /* Private browsing. */ }
  listeners.forEach((l) => l());
}

export function onAudioChange(listener: () => void) {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}

export const useAudioSettings = () => useSyncExternalStore(onAudioChange, audioSettings);
