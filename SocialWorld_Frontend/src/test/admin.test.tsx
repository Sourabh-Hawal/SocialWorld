import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { AdminDashboardPage } from "../pages/AdminDashboardPage";
import { getAdminStatistics, listAdminUsers, suspendAdminUser, type AdminUserPage } from "../features/admin/api";

vi.mock("../features/admin/api", () => ({ getAdminStatistics: vi.fn(), listAdminUsers: vi.fn(), suspendAdminUser: vi.fn(), reactivateAdminUser: vi.fn() }));
const auth = vi.hoisted(() => ({ role: "Admin" }));
vi.mock("../features/auth/useAuth", () => ({ useAuth: () => ({ session: { account: { id: "admin-1", role: auth.role } } }) }));

function page(): AdminUserPage {
  return { items: [{ id: "user-1", username: "maya", displayName: "Maya Chen", email: "maya@example.com", createdAtUtc: "2026-01-01T00:00:00Z", isSuspended: false, roles: ["User"] }], nextCursor: null, hasMore: false };
}

function mount() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}><MemoryRouter><AdminDashboardPage /></MemoryRouter></QueryClientProvider>);
}

describe("admin dashboard", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    auth.role = "Admin";
    vi.mocked(getAdminStatistics).mockResolvedValue({ totalUsers: 4, activeUsers: 3, suspendedUsers: 1, totalPosts: 8, totalReports: 2, pendingReports: 1 });
    vi.mocked(listAdminUsers).mockResolvedValue(page());
    vi.mocked(suspendAdminUser).mockResolvedValue(undefined);
  });

  it("loads account statistics and confirms a bounded suspension reason", async () => {
    const user = userEvent.setup();
    mount();
    expect(await screen.findByRole("heading", { name: /keep socialworld healthy/i })).toBeVisible();
    expect(await screen.findByText("Total accounts")).toBeVisible();
    expect(await screen.findByText("Maya Chen")).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Suspend account" }));
    await user.type(screen.getByLabelText("Suspension reason"), "Repeated abuse");
    await user.click(screen.getByRole("button", { name: "Confirm suspension" }));
    await waitFor(() => expect(vi.mocked(suspendAdminUser)).toHaveBeenCalledWith("user-1", "Repeated abuse"));
  });

  it("does not query or expose controls to non-admin accounts", async () => {
    auth.role = "User";
    mount();
    expect(await screen.findByRole("alert")).toHaveTextContent(/administrator access is required/i);
    expect(getAdminStatistics).not.toHaveBeenCalled();
    expect(listAdminUsers).not.toHaveBeenCalled();
  });
});
