type Listener = (path: string) => void;

const listeners = new Set<Listener>();

export function currentPath(): string {
  return window.location.pathname;
}

export function onRouteChange(listener: Listener): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

export function navigate(path: string, replace = false): void {
  if (window.location.pathname === path) {
    return;
  }

  if (replace) {
    window.history.replaceState(window.history.state ?? {}, '', path);
  } else {
    window.history.pushState({ from: window.location.pathname }, '', path);
  }

  notify();
}

export function navigateBack(fallback = '/'): void {
  const state = window.history.state as { from?: unknown } | null;
  if (state && typeof state.from === 'string' && state.from.startsWith('/')) {
    window.history.back();
    return;
  }

  navigate(fallback, true);
}

export function sanitizeReturnTo(value: string | null | undefined, fallback = '/'): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/signin')) {
    return fallback;
  }

  return value;
}

export function getReturnTo(fallback = '/'): string {
  const params = new URLSearchParams(window.location.search);
  return sanitizeReturnTo(params.get('returnTo'), fallback);
}

function notify(): void {
  const path = currentPath();
  for (const listener of listeners) {
    listener(path);
  }
}

window.addEventListener('popstate', notify);
