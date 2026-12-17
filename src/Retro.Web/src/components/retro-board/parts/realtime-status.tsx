import { h } from '@stencil/core';

export type RealtimeStatus = 'connecting' | 'connected' | 'reconnecting' | 'disconnected' | 'offline';

const labels: Record<RealtimeStatus, string> = {
  connecting: 'Connecting',
  connected: 'Live',
  reconnecting: 'Reconnecting',
  disconnected: 'Offline',
  offline: 'Read-only',
};

export function renderRealtimeStatus(status: RealtimeStatus) {
  return (
    <span class={`live-state live-state--${status}`}>
      <span class="live-state__dot" aria-hidden="true"></span>
      {labels[status]}
    </span>
  );
}
