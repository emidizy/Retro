import type { UserProfile } from '../models/identity';
import type { RetroSession } from '../models/retrospectives';

const sessionKey = 'retro.session';
const expiredKey = 'retro.sessionExpired';
const participantPrefix = 'retro.participant.';

export interface StoredSession {
  token: string;
  user: UserProfile;
  expiresAt?: string;
}

type Listener = (session: StoredSession | null) => void;

const listeners = new Set<Listener>();
let current = restore();

function isExpired(session: StoredSession | null): boolean {
  if (!session?.expiresAt) {
    return false;
  }

  const expiry = Date.parse(session.expiresAt);
  return Number.isFinite(expiry) && expiry <= Date.now();
}

function restore(): StoredSession | null {
  try {
    const stored = sessionStorage.getItem(sessionKey);
    if (!stored) {
      return null;
    }

    const session = JSON.parse(stored) as StoredSession;
    if (isExpired(session)) {
      sessionStorage.removeItem(sessionKey);
      sessionStorage.setItem(expiredKey, 'true');
      return null;
    }

    return session;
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

export function getSessionExpiry(): number | null {
  if (!current?.expiresAt) {
    return null;
  }

  const expiry = Date.parse(current.expiresAt);
  return Number.isFinite(expiry) ? expiry : null;
}

export function isSessionExpired(): boolean {
  return current !== null && isExpired(current);
}

export function startSession(session: StoredSession): void {
  current = session;
  sessionStorage.removeItem(expiredKey);
  sessionStorage.setItem(sessionKey, JSON.stringify(session));
  notify();
}

export function expireSession(): void {
  if (current === null) {
    return;
  }

  sessionStorage.setItem(expiredKey, 'true');
  endSession();
}

export function consumeSessionExpired(): boolean {
  const expired = sessionStorage.getItem(expiredKey) === 'true';
  if (expired) {
    sessionStorage.removeItem(expiredKey);
  }

  return expired;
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

export function syncSession(): void {
  const restored = restore();
  const changed = (current?.token ?? null) !== (restored?.token ?? null);
  current = restored;
  if (changed) {
    notify();
  }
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
