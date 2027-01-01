# SignalR frontend reference

The application uses one authenticated SignalR hub at `/api/v1/realtime/hub`. This document describes the events emitted by the current server and the methods a client can invoke. Names are case-sensitive in the examples; payload properties use camelCase. GUIDs and UTC timestamps are JSON strings.

## Connect

Install `@microsoft/signalr` and supply the current JWT. The API accepts the token through the normal bearer authentication mechanism; browser WebSocket and SSE connections can use the SignalR `access_token` query parameter for this hub.

```ts
import { HubConnectionBuilder } from "@microsoft/signalr";

const connection = new HubConnectionBuilder()
  .withUrl(`${apiBase}/api/v1/realtime/hub`, {
    accessTokenFactory: () => getAccessToken() ?? "",
  })
  .withAutomaticReconnect()
  .build();

connection.on("ChatMessageCreated", (message: ChatMessage) => {
  console.log(message.channelId, message.body);
});
await connection.start();
```

Replace `apiBase` and `getAccessToken` with your app's configuration and token store. Register handlers before `start()`. The dashboard and admin already have a shared `RealtimeProvider` and `useRealtimeEvent` in `src/realtime/realtime-context.tsx`; prefer those when working in either app. The provider only forwards the event names registered in its listener list, so add new server events there if the contract changes. The dashboard registers all events listed below; the admin currently registers only `NotificationCreated`. The `invoke` wrapper silently ignores calls while disconnected and catches invocation errors.

On connection the server joins the user's group, the tenant group when a tenant claim exists, and groups for channels the user already belongs to. Channel membership acquired after connecting requires `JoinChannel`. On reconnect, resync state through the REST API and rejoin any open channel: events missed while disconnected are not replayed. Server broadcasts can include the connection that performed the underlying operation; deduplicate updates by ID.

## Client to server

| Method | Arguments | Behavior |
| --- | --- | --- |
| `JoinChannel` | `channelId: string` (GUID) | Adds this connection to the channel group if the authenticated user is a member. Safe to call repeatedly, including after reconnect. A non-member is silently ignored. |
| `Typing` | `channelId: string` (GUID) | For a member, sends `ChatTypingStarted` to other connections in the channel group. Throttled per user and channel for three seconds. A non-member is silently ignored. |

```ts
await connection.invoke("JoinChannel", channelId);
await connection.invoke("Typing", channelId);
```

These methods do not send chat messages or persist typing state. Chat mutations use the REST API. There is no typing-stopped event; clear the indicator locally after a timeout.

## Server to client events

Each event has one object payload. `channel` means connections currently in that channel group; `user` means all connections in the targeted user's group. The channel group includes the sender when joined, except for `ChatTypingStarted`, which excludes the invoking connection.

| Event | Payload | Recipient and trigger |
| --- | --- | --- |
| `ChatMessageCreated` | `ChatMessage` | Channel; message created. |
| `ChatMessageEdited` | `ChatMessage` | Channel; message edited. |
| `ChatMessageDeleted` | `{ channelId: string; messageId: string }` | Channel; message deleted. |
| `ChatMessagePinned` | `ChatMessage` | Channel; message pinned. |
| `ChatMessageUnpinned` | `ChatMessage` | Channel; message unpinned. |
| `ChatReactionChanged` | `{ channelId: string; messageId: string; userId: string; emoji: string; kind: "added" \| "removed" }` | Channel; reaction added or removed. |
| `ChatChannelMemberAdded` | `{ channelId: string; userId: string }` | Channel; member added. |
| `ChatChannelMemberRemoved` | `{ channelId: string; userId: string }` | Channel; member removed. |
| `ChatChannelAdded` | `{ channelId: string }` | Added user's connections; membership added or a new direct message created. Fetch channel details and invoke `JoinChannel`. |
| `ChatChannelRemoved` | `{ channelId: string }` | Removed user's connections; membership removed. Remove the channel from the UI. |
| `ChatChannelRead` | `{ channelId: string; lastReadMessageId: string }` | Reading user's connections; their read marker changed. |
| `ChatChannelMemberRead` | `{ channelId: string; userId: string; lastReadMessageId: string }` | Channel; a member's read marker changed, including the reader's joined connections. |
| `ChatTypingStarted` | `{ channelId: string; userId: string }` | Other connections in the channel; a member invoked `Typing`. |
| `PresenceChanged` | `{ userId: string; online: boolean }` | Tenant group on first connect / last disconnect for a user; if no tenant claim is present, broadcast to all connections. |
| `NotificationCreated` | `NotificationCreated` | Target user's connections; an in-app notification is created by the chat mention or approval handlers. |

Group membership reflects the connection's joins; the removal handler sends `ChatChannelRemoved` but does not itself remove existing connections from the SignalR channel group. Do not treat receipt of an event as proof of current authorization; use the API for authoritative state.

## Payload types

```ts
export interface ChatMessage {
  id: string;
  channelId: string;
  authorUserId: string;
  body: string | null; // null for a deleted message
  parentMessageId: string | null;
  replyCount: number;
  editedAtUtc: string | null;
  deletedAtUtc: string | null;
  createdAtUtc: string;
  attachments: MessageAttachment[];
  reactions: MessageReaction[];
  isPinned: boolean;
  pinnedByUserId: string | null;
  pinnedAtUtc: string | null;
}

export interface MessageAttachment {
  id: string;
  fileAssetId: string | null;
  url: string;
  contentType: string;
  originalFileName: string;
  sizeBytes: number;
}

export interface MessageReaction {
  id: string;
  messageId: string;
  userId: string;
  emoji: string;
  createdAtUtc: string;
}

export interface NotificationCreated {
  id: string;
  type: string;
  title: string;
  body: string | null;
  link: string | null;
  source: string;
  createdAtUtc: string;
}
```

`NotificationCreated` is a push summary, not the complete REST notification DTO: it does not contain `metadataJson` or `readAtUtc`. Fetch the notification list when those fields are needed. Message DTO collections reflect what the emitting handler loaded; refetch when a complete authoritative view is required.

## Source of truth

- Hub, group joins and client methods: `src/BuildingBlocks/Web/Realtime/AppHub.cs`.
- Event producers: `src/Modules/Chat/Modules.Chat/Features/v1/` and `src/Modules/Notifications/Modules.Notifications/IntegrationEventHandlers/`.
- Message payload records: `src/Modules/Chat/Modules.Chat.Contracts/v1/DTOs/`.
- Existing client wiring: `clients/dashboard/src/realtime/realtime-context.tsx` and `clients/admin/src/realtime/realtime-context.tsx`.

