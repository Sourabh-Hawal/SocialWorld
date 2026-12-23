import { HubConnectionBuilder, HubConnectionState, type HubConnection } from "@microsoft/signalr";
import { getAccessToken } from "../auth/memory";
import type { Message } from "./api";

export type MessagingConnectionState = "disabled" | "connecting" | "connected" | "reconnecting" | "disconnected";

function hubUrl() {
  const configured = import.meta.env.VITE_API_BASE_URL ?? "/api";
  const base = configured.replace(/\/api\/?$/u, "").replace(/\/$/u, "");
  return `${base}/hubs/messages`;
}

export function createMessagingConnection(onMessage: (message: Message) => void, onState: (state: MessagingConnectionState) => void) {
  const token = getAccessToken();
  if (!token || typeof window === "undefined") return null;
  const connection = new HubConnectionBuilder()
    .withUrl(hubUrl(), { accessTokenFactory: () => getAccessToken() ?? "" })
    .withAutomaticReconnect([0, 2_000, 5_000, 15_000])
    .build();
  // The hub currently emits `message`; retain the PascalCase alias for compatible
  // deployments that use the earlier event name during a rolling upgrade.
  connection.on("message", onMessage);
  connection.on("MessageReceived", onMessage);
  connection.onreconnecting(() => onState("reconnecting"));
  connection.onreconnected(() => onState("connected"));
  connection.onclose(() => onState("disconnected"));
  void connection.start()
    .then(() => onState(connection.state === HubConnectionState.Connected ? "connected" : "disconnected"))
    .catch(() => onState("disconnected"));
  onState("connecting");
  return connection;
}

export async function stopMessagingConnection(connection: HubConnection | null) {
  if (!connection) return;
  try {
    await connection.stop();
  } catch {
    // Closing a reconnecting connection is best effort; persisted HTTP remains authoritative.
  }
}

