import { useSyncExternalStore } from 'react';

const parts = () => location.hash.replace(/^#\/?/, '').split('/').filter(Boolean);

export function useRoute(): string[] {
  const hash = useSyncExternalStore((changed) => {
    window.addEventListener('hashchange', changed);
    return () => window.removeEventListener('hashchange', changed);
  }, () => location.hash);
  void hash;
  return parts();
}

export const go = (...to: string[]) => { location.hash = `/${to.join('/')}`; };
export const link = (...to: string[]) => `#/${to.join('/')}`;
