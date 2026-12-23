import { useEffect, useMemo, useRef, useState } from "react";
import { useInfiniteQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useParams, useSearchParams } from "react-router-dom";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import {
  conversationId,
  createConversation,
  getConversations,
  getMessages,
  markMessageRead,
  otherParticipant,
  sendMessage,
  type Conversation,
  type Message,
} from "../features/messaging/api";
import { createMessagingConnection, stopMessagingConnection, type MessagingConnectionState } from "../features/messaging/realtime";
import styles from "../features/messaging/Messaging.module.css";

function stableId() {
  if (typeof crypto !== "undefined" && typeof crypto.randomUUID === "function") return crypto.randomUUID();
  return `${Date.now()}-${Math.random().toString(36).slice(2)}`;
}

function displayName(conversation: Conversation, viewerId: string) {
  const participant = otherParticipant(conversation, viewerId);
  return participant?.displayName ?? participant?.username ?? "Conversation";
}

function username(conversation: Conversation, viewerId: string) {
  const participant = otherParticipant(conversation, viewerId);
  return participant?.username ? `@${participant.username}` : "Direct conversation";
}

function messageTime(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.valueOf()) ? "" : date.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
}

function conversationTime(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.valueOf()) ? "" : date.toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

export function MessagesPage() {
  const { session } = useAuth();
  const viewerId = session?.account.id ?? "";
  const { conversationId: pathConversationId } = useParams();
  const [params, setParams] = useSearchParams();
  const requestedConversation = params.get("conversation") ?? pathConversationId;
  const requestedRecipient = params.get("user");
  const [recipient, setRecipient] = useState("");
  const [newConversationError, setNewConversationError] = useState<string | null>(null);
  const [draft, setDraft] = useState("");
  const [connectionState, setConnectionState] = useState<MessagingConnectionState>("disabled");
  const markedRead = useRef(new Set<string>());
  const sendAttempt = useRef<{ body: string; clientMessageId: string } | null>(null);
  const queryClient = useQueryClient();
  const conversationsKey = useMemo(() => ["conversations", viewerId] as const, [viewerId]);
  const conversations = useInfiniteQuery({
    queryKey: conversationsKey,
    initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => getConversations(pageParam, signal),
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    enabled: Boolean(viewerId),
    retry: false,
    staleTime: 15_000,
    maxPages: 10,
  });
  const conversationItems = useMemo(() => {
    const byId = new Map<string, Conversation>();
    conversations.data?.pages.flatMap((page) => page.items).forEach((item) => byId.set(conversationId(item), item));
    return [...byId.values()];
  }, [conversations.data]);
  const selected = conversationItems.find((item) => conversationId(item) === requestedConversation) ?? conversationItems[0] ?? null;
  const selectedId = selected ? conversationId(selected) : "";

  useEffect(() => {
    if (!requestedConversation && selectedId) setParams({ conversation: selectedId }, { replace: true });
  }, [requestedConversation, selectedId, setParams]);

  const messagesKey = useMemo(() => ["messages", viewerId, selectedId] as const, [selectedId, viewerId]);
  const messages = useInfiniteQuery({
    queryKey: messagesKey,
    initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => getMessages(selectedId, pageParam, signal),
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    enabled: Boolean(viewerId && selectedId),
    retry: false,
    staleTime: 4_000,
    maxPages: 10,
    refetchInterval: connectionState === "connected" ? false : 15_000,
  });
  const messageItems = useMemo(() => {
    const byId = new Map<string, Message>();
    messages.data?.pages.flatMap((page) => page.items).forEach((item) => byId.set(item.id, item));
    return [...byId.values()].sort((a, b) => new Date(a.createdAtUtc).valueOf() - new Date(b.createdAtUtc).valueOf());
  }, [messages.data]);

  useEffect(() => {
    if (!selectedId) {
      setConnectionState("disabled");
      return undefined;
    }
    const connection = createMessagingConnection((message) => {
      if (message.conversationId !== selectedId) {
        void queryClient.invalidateQueries({ queryKey: conversationsKey });
        return;
      }
      void queryClient.invalidateQueries({ queryKey: messagesKey });
      void queryClient.invalidateQueries({ queryKey: conversationsKey });
    }, setConnectionState);
    return () => { void stopMessagingConnection(connection); };
  }, [conversationsKey, messagesKey, queryClient, selectedId]);

  const markRead = useMutation({
    mutationFn: markMessageRead,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: messagesKey });
      await queryClient.invalidateQueries({ queryKey: conversationsKey });
    },
  });
  useEffect(() => {
    const unread = messageItems.filter((message) => message.senderId !== viewerId && message.isRead === false);
    unread.forEach((message) => {
      if (markedRead.current.has(message.id)) return;
      markedRead.current.add(message.id);
      markRead.mutate(message.id);
    });
    // Marking is intentionally idempotent. The server remains the source of unread state.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [messageItems, viewerId]);

  const create = useMutation({
    mutationFn: createConversation,
    onSuccess: async (conversation) => {
      setRecipient("");
      setNewConversationError(null);
      await queryClient.invalidateQueries({ queryKey: conversationsKey });
      setParams({ conversation: conversationId(conversation) });
    },
    onError: (error) => setNewConversationError(getApiErrorMessage(error)),
  });
  const autoCreateRecipient = useRef<string | null>(null);
  useEffect(() => {
    if (!requestedRecipient || requestedConversation || autoCreateRecipient.current === requestedRecipient || create.isPending) return;
    autoCreateRecipient.current = requestedRecipient;
    create.mutate(requestedRecipient);
  }, [create, requestedConversation, requestedRecipient]);
  const send = useMutation({
    mutationFn: ({ body, clientMessageId }: { body: string; clientMessageId: string }) => sendMessage(selectedId, body, clientMessageId),
    onSuccess: async () => {
      setDraft("");
      sendAttempt.current = null;
      await queryClient.invalidateQueries({ queryKey: messagesKey });
      await queryClient.invalidateQueries({ queryKey: conversationsKey });
    },
  });

  function submitNewConversation(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = recipient.trim();
    if (!value || create.isPending) return;
    create.mutate(value);
  }

  function submitMessage(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const body = draft.trim();
    if (!body || !selectedId || send.isPending) return;
    if (!sendAttempt.current || sendAttempt.current.body !== body) {
      sendAttempt.current = { body, clientMessageId: stableId() };
    }
    send.mutate(sendAttempt.current);
  }

  return <section className={styles.page}>
    <div className={styles.intro}>
      <p className={styles.eyebrow}>Messages</p>
      <h1>Make room for a real conversation.</h1>
      <p>Private one-to-one conversations stay between active members. Messages are delivered live when available and remain safely persisted in the conversation history.</p>
    </div>
    <div className={styles.workspace}>
      <aside className={styles.sidebar} aria-label="Conversations">
        <div className={styles.sidebarHeading}><h2>Conversations</h2><button className={styles.button} type="button" onClick={() => void conversations.refetch()} disabled={conversations.isFetching}>Refresh</button></div>
        <form className={styles.newConversation} onSubmit={submitNewConversation}>
          <label htmlFor="message-recipient">Start a conversation</label>
          <div className={styles.newRow}><input className={styles.input} id="message-recipient" value={recipient} onChange={(event) => setRecipient(event.target.value)} placeholder="Recipient user ID" autoComplete="off" /><button className={styles.button} type="submit" disabled={create.isPending || !recipient.trim()}>Start</button></div>
          {newConversationError && <p className={`${styles.status} ${styles.stateError}`} role="alert">{newConversationError}</p>}
        </form>
        {conversations.isPending && <p className={styles.state} role="status">Loading conversations.</p>}
        {conversations.isError && <div className={styles.state}><p className={styles.stateError} role="alert">{getApiErrorMessage(conversations.error)}</p><button className={`${styles.button} ${styles.retry}`} type="button" onClick={() => void conversations.refetch()}>Retry</button></div>}
        {!conversations.isPending && !conversations.isError && conversationItems.length === 0 && <p className={styles.state}>No conversations yet. Start one with an active member.</p>}
        <ul className={styles.list}>
          {conversationItems.map((conversation) => {
            const id = conversationId(conversation);
            return <li key={id}><button className={`${styles.conversation} ${id === selectedId ? styles.conversationSelected : ""}`} type="button" aria-pressed={id === selectedId} onClick={() => setParams({ conversation: id })}>
              <span className={styles.conversationTop}><strong>{displayName(conversation, viewerId)}</strong><time dateTime={conversation.updatedAtUtc}>{conversationTime(conversation.updatedAtUtc)}</time></span>
              <span className={styles.preview}>{conversation.lastMessage?.body ?? username(conversation, viewerId)}</span>
              {conversation.unreadCount > 0 && <span className={styles.unread} aria-label={`${conversation.unreadCount} unread`}>{conversation.unreadCount}</span>}
            </button></li>;
          })}
        </ul>
        {conversations.hasNextPage && <button className={styles.button} type="button" onClick={() => void conversations.fetchNextPage()} disabled={conversations.isFetchingNextPage}>Load more</button>}
      </aside>
      <section className={styles.chat} aria-label="Message conversation">
        {!selected && <div className={styles.emptyChat}><h2>Choose a conversation</h2><p>Select a conversation or start a new one to send a private message.</p></div>}
        {selected && <>
          <header className={styles.chatHeader}><div><h2>{displayName(selected, viewerId)}</h2><p>{username(selected, viewerId)}</p></div><p role="status" aria-live="polite">{connectionState === "connected" ? "Live" : connectionState === "connecting" || connectionState === "reconnecting" ? "Reconnecting…" : "History sync"}</p></header>
          {messages.isPending && <p className={styles.state} role="status">Loading messages.</p>}
          {messages.isError && <div className={styles.state}><p className={styles.stateError} role="alert">{getApiErrorMessage(messages.error)}</p><button className={`${styles.button} ${styles.retry}`} type="button" onClick={() => void messages.refetch()}>Retry</button></div>}
          {!messages.isPending && !messages.isError && <>
            {messages.hasNextPage && <button className={`${styles.button} ${styles.loadOlder}`} type="button" onClick={() => void messages.fetchNextPage()} disabled={messages.isFetchingNextPage}>{messages.isFetchingNextPage ? "Loading…" : "Load older messages"}</button>}
            {messageItems.length === 0 ? <div className={styles.emptyChat}><h2>No messages yet</h2><p>Say hello when you are ready.</p></div> : <div className={styles.messages} aria-live="polite">{messageItems.map((message) => {
              const mine = message.senderId === viewerId;
              const sender = mine ? "You" : message.senderDisplayName ?? message.senderUsername ?? "Member";
              return <div className={`${styles.bubbleRow} ${mine ? styles.bubbleRowMine : ""}`} key={message.id}><article className={`${styles.bubble} ${mine ? styles.bubbleMine : ""}`}><span className={styles.bubbleSender}>{sender}</span><p className={styles.bubbleBody}>{message.deletedAtUtc ? "Message unavailable" : message.body}</p><time dateTime={message.createdAtUtc}>{messageTime(message.createdAtUtc)}</time></article></div>;
            })}</div>}
          </>}
          <form className={styles.composer} onSubmit={submitMessage}><div className={styles.composerRow}><textarea className={styles.input} aria-label="Message" value={draft} onChange={(event) => setDraft(event.target.value)} maxLength={4000} placeholder="Write a message…" rows={2} /><button className={`${styles.button} ${styles.buttonPrimary}`} type="submit" disabled={send.isPending || !draft.trim()}>{send.isPending ? "Sending…" : "Send"}</button></div><p className={styles.status} role={send.isError ? "alert" : "status"}>{send.isError ? getApiErrorMessage(send.error) : send.isSuccess ? "Message sent." : `${draft.length}/4000`}</p></form>
        </>}
      </section>
    </div>
  </section>;
}

