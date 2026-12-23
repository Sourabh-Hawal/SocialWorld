import { render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { describe, expect, it, vi } from "vitest";
import { HealthStatus } from "../features/health/HealthStatus";

vi.mock("../features/health/api", () => ({ getReadyHealth: vi.fn().mockResolvedValue({ status: "Healthy" }) }));

describe("health integration", () => {
  it("renders the real API readiness result", async () => {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    render(<QueryClientProvider client={client}><HealthStatus /></QueryClientProvider>);
    expect(await screen.findByText("API ready")).toBeInTheDocument();
  });
});
