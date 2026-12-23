/* global console, process, URL */

import { createHash } from "node:crypto";
import { promises as fs } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const distRoot = path.join(projectRoot, "dist");
const manifestName = "release-manifest.sha256";
const preflightOnly = process.argv.includes("--preflight");

function fail(message) {
  console.error(`Release check failed: ${message}`);
  process.exitCode = 1;
}

function validateApiBase() {
  const configured = process.env.VITE_API_BASE_URL?.trim();
  if (!configured) return;

  // Same-origin paths are preferred. An absolute API base is allowed only
  // over HTTPS because VITE_* values are embedded in public browser code.
  if (configured.startsWith("/") && !configured.startsWith("//")) return;
  try {
    const url = new URL(configured);
    if (url.protocol !== "https:") {
      throw new Error("VITE_API_BASE_URL must use HTTPS for a release build");
    }
    if (url.username || url.password) {
      throw new Error("VITE_API_BASE_URL must not contain credentials");
    }
  } catch (error) {
    fail(error instanceof Error ? error.message : "VITE_API_BASE_URL is invalid");
  }
}

async function walk(directory) {
  const entries = await fs.readdir(directory, { withFileTypes: true });
  const files = [];
  for (const entry of entries) {
    const fullPath = path.join(directory, entry.name);
    if (entry.isDirectory()) {
      files.push(...(await walk(fullPath)));
    } else if (entry.isFile()) {
      files.push(fullPath);
    }
  }
  return files;
}

function relativeName(filePath) {
  return path.relative(distRoot, filePath).split(path.sep).join("/");
}

function isForbiddenReleasePath(name) {
  return (
    /(^|\/)(?:\.env(?:\.|$)|appsettings(?:\.|$)|node_modules(?:\/|$))/iu.test(name) ||
    /\.(?:map|pdb|pem|pfx|key|cs|csproj|ts|tsx|jsx)$/iu.test(name)
  );
}

async function writeManifest(files) {
  const lines = [];
  for (const filePath of files) {
    const relative = relativeName(filePath);
    if (relative === manifestName) continue;
    const digest = createHash("sha256").update(await fs.readFile(filePath)).digest("hex");
    lines.push(`${digest}  ${relative}`);
  }
  lines.sort((left, right) => left.localeCompare(right));
  await fs.writeFile(path.join(distRoot, manifestName), `${lines.join("\n")}\n`, "utf8");
}

validateApiBase();
if (process.exitCode || preflightOnly) {
  if (!process.exitCode && preflightOnly) console.log("Release preflight passed.");
  process.exit();
}

let stat;
try {
  stat = await fs.stat(distRoot);
} catch {
  fail("dist directory does not exist; run npm run build first");
}
if (process.exitCode || !stat.isDirectory()) process.exit();

const files = await walk(distRoot);
if (!files.some((filePath) => relativeName(filePath) === "index.html")) {
  fail("dist/index.html is missing");
}

for (const filePath of files) {
  const relative = relativeName(filePath);
  if (isForbiddenReleasePath(relative)) {
    fail(`forbidden source or secret artifact: ${relative}`);
  }
}

if (process.exitCode) process.exit();
await writeManifest(files);
console.log(`Release check passed: ${files.length - 1} files hashed in dist/${manifestName}.`);
