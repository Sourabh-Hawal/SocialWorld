import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ReportDialog } from "../features/moderation/ReportDialog";

vi.mock("../features/moderation/api", () => ({ createReport: vi.fn() }));
import { createReport } from "../features/moderation/api";

describe("report dialog", () => {
  beforeEach(() => { vi.resetAllMocks(); vi.mocked(createReport).mockResolvedValue({ id: "report-1", status: 0 }); });

  it("submits a private target report with bounded details", async () => {
    const user = userEvent.setup();
    render(<ReportDialog targetType={2} targetId="post-1" label="post" onClose={vi.fn()} />);
    await user.type(screen.getByLabelText("Reason"), "Spam");
    await user.type(screen.getByLabelText(/Details/), "Repeated unwanted links");
    await user.click(screen.getByRole("button", { name: "Submit report" }));
    await waitFor(() => expect(vi.mocked(createReport)).toHaveBeenCalledWith(2, "post-1", "Spam", "Repeated unwanted links"));
    expect(await screen.findByRole("status")).toHaveTextContent(/submitted privately/i);
  });
});
