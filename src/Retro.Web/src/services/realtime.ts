import * as signalR from '@microsoft/signalr';
import { apiBase } from './api';

export const realtimeEvents = [
  'ParticipantJoined',
  'ParticipantLeft',
  'ColumnCreated',
  'ColumnUpdated',
  'ColumnDeleted',
  'ColumnsReordered',
  'FeedbackCreated',
  'FeedbackUpdated',
  'FeedbackDeleted',
  'FeedbackGroupCreated',
  'FeedbackGroupUpdated',
  'FeedbackGroupDeleted',
  'FeedbackMoved',
  'ReactionAdded',
  'ReactionRemoved',
  'VoteAdded',
  'VoteRemoved',
  'ActionItemCreated',
  'ActionItemUpdated',
  'ActionItemDeleted',
  'RetrospectiveStatusChanged',
  'ReviewStateChanged',
  'IceBreakerStateChanged',
] as const;

export interface RetroRealtimeHandlers {
  onEvent: (event: string, payload: any) => void;
  onReconnected: () => void;
  onStatus?: (status: 'connected' | 'reconnecting' | 'disconnected') => void;
}

export async function connectRetroRealtime(
  retrospectiveId: string,
  token: string,
  handlers: RetroRealtimeHandlers,
): Promise<signalR.HubConnection> {
  const connection = new signalR.HubConnectionBuilder()
    .withUrl(`${apiBase()}/hubs/retrospectives`, { accessTokenFactory: () => token })
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .configureLogging(signalR.LogLevel.Warning)
    .build();

  for (const eventName of realtimeEvents) {
    connection.on(eventName, (payload: any) => handlers.onEvent(eventName, payload));
  }

  connection.onreconnecting(() => handlers.onStatus?.('reconnecting'));
  connection.onreconnected(async () => {
    try {
      await connection.invoke('JoinRetrospective', retrospectiveId);
    } catch {
      // The reload below will surface auth problems.
    }
    handlers.onReconnected();
  });
  connection.onclose(() => handlers.onStatus?.('disconnected'));

  await connection.start();
  await connection.invoke('JoinRetrospective', retrospectiveId);
  handlers.onStatus?.('connected');
  return connection;
}
