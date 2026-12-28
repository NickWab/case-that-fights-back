import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ApiError, newId, send, streamTurn, type TurnBody } from './api';
import { play } from './audio/engine';
import type { ActionResult, Accusation, View } from './types';

export interface LiveReply { turn: TurnBody; text: string; error?: string }

interface Game {
  view: View;
  /** Replies being spoken right now, by suspect. They carry on if you leave the room. */
  live: Record<string, LiveReply>;
  /** Evidence just found and waiting to be shown coming out of its envelope. */
  finds: string[];
  dismissFind: () => void;
  notice: string | undefined;
  say: (message: string | undefined) => void;
  search: (spotId: string) => Promise<ActionResult | undefined>;
  /** A hint, for a few points. */
  nudge: () => Promise<string | undefined>;
  inspect: (evidenceId: string, detail: number) => Promise<void>;
  speak: (suspectId: string, body: Omit<TurnBody, 'id'>) => void;
  retryReply: (suspectId: string) => void;
  accuse: (accusation: Accusation) => Promise<boolean>;
}

const Context = createContext<Game | null>(null);
export const useGame = () => useContext(Context)!;

const unsentKey = (gameId: string) => `unsent:${gameId}`;

/** A question typed but not yet acknowledged survives a closed browser. */
const unsent = {
  read(gameId: string): Record<string, TurnBody> {
    try { return JSON.parse(localStorage.getItem(unsentKey(gameId)) ?? '{}'); } catch { return {}; }
  },
  write(gameId: string, suspectId: string, turn: TurnBody | undefined) {
    const all = this.read(gameId);
    if (turn) all[suspectId] = turn; else delete all[suspectId];
    try { localStorage.setItem(unsentKey(gameId), JSON.stringify(all)); } catch { /* Private browsing. */ }
  },
};

export function GameProvider({ id, onMissing, children }: { id: string; onMissing: () => void; children: ReactNode }) {
  const [view, setView] = useState<View>();
  const [live, setLive] = useState<Record<string, LiveReply>>({});
  const [finds, setFinds] = useState<string[]>([]);
  const [notice, say] = useState<string>();
  const speaking = useRef(new Set<string>());

  const accept = useCallback((next: View) => setView((now) => (now && now.version > next.version ? now : next)), []);
  const found = useCallback((ids: string[]) => {
    if (ids.length) setFinds((now) => [...now, ...ids.filter((x) => !now.includes(x))]);
  }, []);
  const fail = useCallback((error: unknown) => say(error instanceof ApiError ? error.message : 'Something went wrong. Try again.'), []);

  const run = useCallback(async (suspectId: string, turn: TurnBody) => {
    if (speaking.current.has(suspectId)) return;
    speaking.current.add(suspectId);
    setLive((now) => ({ ...now, [suspectId]: { turn, text: '' } }));
    let foundIds: string[] = [];
    let reacted = false;
    try {
      await streamTurn(id, suspectId, turn, (next) => {
        unsent.write(id, suspectId, undefined);
        const mine = next.suspects.find((s) => s.id === suspectId)?.turns.find((t) => t.id === turn.id);
        foundIds = mine?.found ?? [];
        if (mine?.moved && !reacted) { reacted = true; play(mine.moved === 'truth' ? 'strike' : 'crack'); }
        accept(next);
      }, (text) => setLive((now) => ({ ...now, [suspectId]: { turn, text } })));
      setLive(({ [suspectId]: _, ...rest }) => rest);
      found(foundIds);
    } catch (error) {
      if (reacted || unsent.read(id)[suspectId] === undefined) {
        // The question is on record. Only the answer is missing.
        setLive((now) => ({ ...now, [suspectId]: { turn, text: '', error: error instanceof ApiError ? error.message : 'They fell silent.' } }));
      } else {
        unsent.write(id, suspectId, undefined);
        setLive(({ [suspectId]: _, ...rest }) => rest);
        fail(error);
      }
    } finally {
      speaking.current.delete(suspectId);
    }
  }, [id, accept, fail, found]);

  useEffect(() => {
    let gone = false;
    send<View>('GET', `/cases/${id}`).then((loaded) => {
      if (gone) return;
      accept(loaded);
      if (loaded.closed) return;
      // Pick up anything left hanging: questions never sent, and replies never heard.
      const waiting = unsent.read(id);
      for (const suspect of loaded.suspects) {
        const open = suspect.turns.find((t) => t.reply === undefined);
        const turn = open
          ? { id: open.id, kind: open.kind, text: open.text, evidenceId: open.evidenceId, claimId: open.claimId }
          : waiting[suspect.id];
        if (turn) void run(suspect.id, turn);
      }
    }).catch(() => { if (!gone) onMissing(); });
    return () => { gone = true; };
    // Runs once per case. `run` and `accept` do not change for a given ID.
  }, [id]);

  const game = useMemo<Game | null>(() => view ? {
    view, live, finds, notice, say,
    dismissFind: () => setFinds((now) => now.slice(1)),
    async search(spotId) {
      try {
        const { result, view: next } = await send<{ result: ActionResult; view: View }>('POST', `/cases/${id}/search`, { actionId: newId(), spotId });
        accept(next);
        found(result.found);
        // The find dialog makes its own sound.
        if (result.openedRooms.length) {
          play('unlock');
          say(`${next.rooms.filter((r) => result.openedRooms.includes(r.id)).map((r) => r.name).join(' and ')}: unlocked.`);
        }
        return result;
      } catch (error) { fail(error); return undefined; }
    },
    async nudge() {
      try {
        const { result, view: next } = await send<{ result: ActionResult; view: View }>('POST', `/cases/${id}/nudge`, { actionId: newId() });
        accept(next);
        return result.text;
      } catch (error) { fail(error); return undefined; }
    },
    async inspect(evidenceId, detail) {
      try {
        const { result, view: next } = await send<{ result: ActionResult; view: View }>('POST', `/cases/${id}/inspect`, { actionId: newId(), evidenceId, detail });
        accept(next);
        found(result.found);
      } catch (error) { fail(error); }
    },
    speak(suspectId, body) {
      const turn = { id: newId(), ...body };
      unsent.write(id, suspectId, turn);
      void run(suspectId, turn);
    },
    retryReply(suspectId) {
      const waiting = live[suspectId];
      if (waiting) void run(suspectId, waiting.turn);
    },
    async accuse(accusation) {
      try { accept(await send<View>('POST', `/cases/${id}/accusation`, accusation)); return true; }
      catch (error) { fail(error); return false; }
    },
  } : null, [view, live, finds, notice, id, accept, fail, found, run]);

  if (!game) return <p className="loading" role="status">Fetching the file…</p>;
  return <Context value={game}>{children}</Context>;
}
