import { useCallback, useState } from 'react';
import { ApiError, send } from './api';
import type { Board } from './types';

// The board is edited here and saved behind the scenes. The newest copy also stays in the browser, so an edit
// made just before the page closes is still there, and still gets saved, next time.
const copies = new Map<string, Board>();
const saving = new Set<string>();
const storageKey = (gameId: string) => `board:${gameId}`;

function readLocal(gameId: string): Board | undefined {
  const held = copies.get(gameId);
  if (held) return held;
  try { return JSON.parse(localStorage.getItem(storageKey(gameId)) ?? 'null') ?? undefined; } catch { return undefined; }
}

async function save(gameId: string, onProblem: (message: string) => void) {
  if (saving.has(gameId)) return;
  saving.add(gameId);
  try {
    // One save at a time. Edits made meanwhile are picked up by the next turn of the loop.
    for (let sent = -1; ;) {
      const board = readLocal(gameId);
      if (!board || board.revision === sent) break;
      await send('PUT', `/cases/${gameId}/board`, board);
      sent = board.revision;
    }
  } catch (error) {
    onProblem(error instanceof ApiError ? error.message : 'The board could not be saved.');
  } finally {
    saving.delete(gameId);
  }
}

export function useBoard(gameId: string, saved: Board, onProblem: (message: string) => void) {
  const [board, setBoard] = useState<Board>(() => {
    const local = readLocal(gameId);
    if (local && local.revision > saved.revision) {
      copies.set(gameId, local);
      void save(gameId, onProblem);
      return local;
    }
    return saved;
  });

  const change = useCallback((edit: (board: Board) => Pick<Board, 'cards' | 'strings'>) => setBoard((now) => {
    const next = { ...edit(now), revision: Math.max(now.revision + 1, Date.now()) };
    copies.set(gameId, next);
    try { localStorage.setItem(storageKey(gameId), JSON.stringify(next)); } catch { /* Private browsing. */ }
    setTimeout(() => void save(gameId, onProblem), 400);
    return next;
  }), [gameId, onProblem]);

  return [board, change] as const;
}
