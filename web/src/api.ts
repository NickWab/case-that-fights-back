import type { View } from './types';

/** The server understood and said no. The message is written for the player. */
export class ApiError extends Error {}

/** crypto.randomUUID is unavailable over plain HTTP on a home network, so IDs are made by hand. */
export function newId(): string {
  return Array.from(crypto.getRandomValues(new Uint8Array(16)), (b) => b.toString(16).padStart(2, '0')).join('');
}

// ---- Connection state -------------------------------------------------------------------------

let lost = false;
const listeners = new Set<() => void>();
let retryNow: (() => void) | undefined;

export const connection = {
  isLost: () => lost,
  subscribe(listener: () => void) {
    listeners.add(listener);
    return () => { listeners.delete(listener); };
  },
  retry: () => retryNow?.(),
};

function setLost(value: boolean) {
  if (lost === value) return;
  lost = value;
  listeners.forEach((l) => l());
}

const waiters = new Set<() => void>();
retryNow = () => { waiters.forEach((w) => w()); waiters.clear(); };
window.addEventListener('online', retryNow);
document.addEventListener('visibilitychange', () => { if (!document.hidden) retryNow?.(); });

const pause = (ms: number) => new Promise<void>((done) => setTimeout(done, ms));
const quickRetries = [400, 1200, 2500];

/** Waits a moment after the first few failures, then for the player to tap "Try again" or the signal to return. */
async function beforeRetry(attempt: number) {
  const delay = quickRetries[attempt];
  if (delay !== undefined) return pause(delay);
  setLost(true);
  await new Promise<void>((done) => waiters.add(done));
}

// ---- Requests ---------------------------------------------------------------------------------

async function attempt(method: string, path: string, body: unknown, signal: AbortSignal): Promise<Response> {
  const response = await fetch(`/api${path}`, {
    method, signal,
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  if (response.status >= 500) throw new TypeError('The server stumbled.');
  setLost(false);
  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as { error?: string } | null;
    throw new ApiError(problem?.error ?? 'That did not work.');
  }
  return response;
}

/**
 * Keeps trying until the server answers. The body is identical every time, including its action ID,
 * so the server can tell a retry from a new action.
 */
export async function send<T>(method: string, path: string, body?: unknown): Promise<T> {
  for (let tries = 0; ; tries++) {
    try {
      const response = await attempt(method, path, body, AbortSignal.timeout(15000));
      return (response.status === 204 ? undefined : await response.json()) as T;
    } catch (error) {
      if (error instanceof ApiError) throw error;
      await beforeRetry(tries);
    }
  }
}

export interface TurnBody { id: string; kind: 'ask' | 'present' | 'press'; text?: string; evidenceId?: string; claimId?: string }

/** Streams a reply. If the connection drops, the same turn is asked for again and starts from its first word. */
export async function streamTurn(
  gameId: string, suspectId: string, body: TurnBody, onView: (view: View) => void, onText: (text: string) => void,
): Promise<void> {
  for (let tries = 0; ; tries++) {
    const abort = new AbortController();
    // A phone that slept can hold a dead connection open. Silence this long means it is gone.
    let silence = setTimeout(() => abort.abort(), 60000);
    try {
      const response = await attempt('POST', `/cases/${gameId}/suspects/${suspectId}/turns`, body, abort.signal);
      const reader = response.body!.pipeThrough(new TextDecoderStream()).getReader();
      let [buffer, text, finished] = ['', '', false];
      for (;;) {
        const { value, done } = await reader.read();
        if (done) break;
        clearTimeout(silence);
        silence = setTimeout(() => abort.abort(), 60000);
        buffer += value;
        const lines = buffer.split('\n');
        buffer = lines.pop()!;
        for (const line of lines) {
          const piece = JSON.parse(line) as { text?: string; view?: View; error?: string };
          if (piece.error) throw new ApiError(piece.error);
          if (piece.text !== undefined) onText((text += piece.text));
          if (piece.view) {
            onView(piece.view);
            finished = piece.view.suspects.find((s) => s.id === suspectId)?.turns.find((t) => t.id === body.id)?.reply !== undefined;
          }
        }
      }
      if (finished) return;
      throw new TypeError('The reply was cut off.');
    } catch (error) {
      if (error instanceof ApiError) throw error;
      await beforeRetry(tries);
    } finally {
      clearTimeout(silence);
    }
  }
}
