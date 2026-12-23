import { describe, expect, it } from "vitest";
import { validateUploadFile } from "../lib/fileValidation";
import { protectedMediaPath, safeExternalUrl } from "../lib/safeUrl";

describe("frontend security boundaries", () => {
  it("only exposes HTTPS profile websites as external links", () => {
    expect(safeExternalUrl("https://example.test/about")).toBe("https://example.test/about");
    expect(safeExternalUrl("javascript:alert(1)")).toBeNull();
    expect(safeExternalUrl("https://user:secret@example.test")).toBeNull();
  });

  it("only converts same-origin protected media paths for API requests", () => {
    expect(protectedMediaPath("/api/media/abc?download=1")).toBe("/media/abc?download=1");
    expect(protectedMediaPath("https://attacker.test/api/media/abc")).toBeNull();
    expect(protectedMediaPath("/api/users/abc")).toBeNull();
  });

  it("rejects oversized and unsupported upload files before the API handoff", () => {
    const options = { maxBytes: 10, allowedTypes: ["image/jpeg", "image/png"] as const, label: "Image" };
    expect(validateUploadFile(new File(["12345678901"], "large.jpg", { type: "image/jpeg" }), options)).toMatch(/10 bytes/);
    expect(validateUploadFile(new File(["svg"], "vector.svg", { type: "image/svg+xml" }), options)).toMatch(/unsupported/);
    expect(validateUploadFile(new File(["png"], "small.png", { type: "image/png" }), options)).toBeNull();
  });
});
