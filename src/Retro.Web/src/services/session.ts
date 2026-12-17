import type { UserProfile } from '../models/identity';
import type { RetroSession } from '../models/retrospectives';

const sessionKey = 'retro.session';
const participantPrefix = 'retro.participant.';

export interface StoredSession {
  token: string;
  user: UserProfile;
}

type Listener = (session: StoredSession | null) => void;

const listeners = new Set<Listener>();
let current = restore();

function restore(): StoredSession | null {
  try {
    const stored = sessionStorage.getItem(sessionKey);
    return stored ? (JSON.parse(stored) as StoredSession) : null;
  } catch {
    return null;
  }
}

export function getSession(): StoredSession | null {
  return current;
}

export function getToken(): string | null {
  return current?.token ?? null;
}

export function startSession(session: StoredSession): void {
  current = session;
  sessionStorage.setItem(sessionKey, JSON.stringify(session));
  notify();
}

export function endSession(): void {
  if (current === null) {
    return;
  }

  current = null;
  sessionStorage.removeItem(sessionKey);
  notify();
}

export function onSessionChange(listener: Listener): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

export function getRetroSession(retrospectiveId: string): RetroSession | null {
  try {
    const stored = sessionStorage.getItem(participantPrefix + retrospectiveId);
    return stored ? (JSON.parse(stored) as RetroSession) : null;
  } catch {
    return null;
  }
}

export function setRetroSession(retrospectiveId: string, session: RetroSession): void {
  sessionStorage.setItem(participantPrefix + retrospectiveId, JSON.stringify(session));
}

function notify(): void {
  for (const listener of listeners) {
    listener(current);
  }
}
