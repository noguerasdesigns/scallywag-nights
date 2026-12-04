// Scallywag Nights Launcher UI.
type Progress = { phase: string; version?: string; doneBytes: number; totalBytes: number; bytesPerSecond: number; etaSeconds: number | null; file?: string; message?: string };
type Check = { action: "install" | "update" | "play"; installed: string | null; latest: { version: string; title?: string; notes?: string; totalSize: number; fullDownloadSize: number; publishedAt: string } };
type State = {
  signedIn: boolean; playtester: { displayName: string; email: string; status: string } | null; platform: "mac" | "windows"; launcherVersion: string; site: string;
  settings: { installDir: string; autoUpdate: boolean; telemetry: boolean | null; closeOnPlay: boolean; graphics: { mode: string; width: number; height: number; quality: string; monitor: number } };
  backend?: "github" | "site";
  installed: string | null; previous: string | null; freeSpace: number; busy: string | null; gameRunning: boolean; lastCheck: Check | null; keysConfigured: boolean;
};
type Result<T> = { ok: true; value: T } | { ok: false; error: string; status?: number };
declare const sn: Record<string, (...a: any[]) => Promise<Result<any>>> & {
  onProgress(fn: (p: Progress) => void): void; onState(fn: (s: State) => void): void; onCheck(fn: (c: Check) => void): void; onLauncherUpdate(fn: (p: { version: string }) => void): void;
};

const $ = <T extends HTMLElement = HTMLElement>(sel: string) => document.querySelector(sel) as T;
const fmtSize = (b: number) => (b >= 1e9 ? `${(b / 1e9).toFixed(2)} GB` : b >= 1e6 ? `${(b / 1e6).toFixed(1)} MB` : `${Math.max(1, Math.round(b / 1e3))} KB`);
const fmtEta = (s: number | null) => (s === null || !isFinite(s) ? "" : s < 60 ? `${Math.ceil(s)} s left` : s < 3600 ? `${Math.ceil(s / 60)} min left` : `${(s / 3600).toFixed(1)} h left`);
const fmtDate = (iso: string) => new Date(iso).toLocaleDateString(undefined, { month: "long", day: "numeric", year: "numeric" });
const esc = (s: string) => s.replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]!));

let state: State | null = null;
let progress: Progress | null = null;
let paused = false;

if (navigator.userAgent.includes("Windows")) document.body.classList.add("win");

// ------------------------------------------------------------------ tabs
document.querySelectorAll<HTMLButtonElement>("#tabs button").forEach(b => b.addEventListener("click", () => {
  document.querySelectorAll("#tabs button").forEach(x => x.classList.toggle("on", x === b));
  document.querySelectorAll<HTMLElement>(".view").forEach(v => v.classList.toggle("on", v.dataset.view === b.dataset.tab));
}));

// ------------------------------------------------------------------ gallery
const SHOTS: [string, string][] = [
  ["towers", "The Scallywag Twin Towers"], ["vip-office", "The VIP office, floor 50 skybridge"], ["tattoo-co", "Scallywag Tattoo Co."],
  ["vip-bar", "The private bar"], ["brickell", "Brickell at night"], ["skyline", "New Miami"],
];
$("#gallery").innerHTML = SHOTS.map(([f, c]) => `<figure data-src="assets/shots/${f}.jpg"><img src="assets/shots/${f}.jpg" alt="${c}" loading="lazy"><figcaption>${c}</figcaption></figure>`).join("");
$("#gallery").addEventListener("click", e => {
  const fig = (e.target as HTMLElement).closest("figure"); if (!fig) return;
  ($("#lightbox img") as HTMLImageElement).src = fig.dataset.src!; $("#lightbox").hidden = false;
});
$("#lightbox").addEventListener("click", () => ($("#lightbox").hidden = true));

// ------------------------------------------------------------------ rendering
function render() {
  if (!state) return;
  $("#login").hidden = state.signedIn;
  const gh = state.backend === "github";
  $("#gh-login").hidden = !gh; $("#login-form").hidden = gh; $("#telemetry-row").hidden = gh;
  $("#consent").hidden = gh || !(state.signedIn && state.settings.telemetry === null);
  $("#account").innerHTML = state.signedIn && state.playtester
    ? `<span>Signed in as <b>${esc(state.playtester.displayName)}</b></span><div class="avatar">${esc(state.playtester.displayName.slice(0, 1).toUpperCase())}</div>` : "";

  const c = state.lastCheck;
  $("#versions").innerHTML = `
    <div><span>Installed</span><b>${state.installed ?? "Not installed"}</b></div>
    <div><span>Latest</span><b>${c?.latest?.version ?? "…"}</b></div>
    ${c?.latest ? `<div><span>Game size</span><b>${fmtSize(c.latest.totalSize)}</b></div>` : ""}`;

  // settings
  $("#install-dir").textContent = state.settings.installDir;
  const need = c?.latest ? c.latest.totalSize * (state.installed ? 1 : 1) : 0;
  $("#space").textContent = `${fmtSize(state.freeSpace)} free on this disk${need ? `. The game needs ${fmtSize(need)}, plus room for one update while it installs.` : "."}`;
  ($("#auto-update") as HTMLInputElement).checked = state.settings.autoUpdate;
  ($("#close-on-play") as HTMLInputElement).checked = state.settings.closeOnPlay;
  ($("#telemetry") as HTMLInputElement).checked = state.settings.telemetry === true;
  const g = state.settings.graphics;
  ($("#g-mode") as HTMLSelectElement).value = g.mode;
  ($("#g-res") as HTMLSelectElement).value = `${g.width}x${g.height}`;
  ($("#g-quality") as HTMLSelectElement).value = g.quality;
  ($("#g-monitor") as HTMLSelectElement).value = String(g.monitor);
  ($("#btn-rollback") as HTMLButtonElement).disabled = !state.previous || Boolean(state.busy) || state.gameRunning;
  ($("#btn-rollback") as HTMLButtonElement).textContent = state.previous ? `Go back to version ${state.previous}` : "Go back to the previous version";
  ($("#btn-verify") as HTMLButtonElement).disabled = !state.installed || Boolean(state.busy) || state.gameRunning;
  ($("#btn-uninstall") as HTMLButtonElement).disabled = !state.installed || Boolean(state.busy) || state.gameRunning;
  ($("#btn-dir") as HTMLButtonElement).disabled = Boolean(state.busy) || state.gameRunning;
  $("#about").innerHTML = `Launcher ${state.launcherVersion} for ${state.platform === "mac" ? "macOS" : "Windows"}. Updates come from ${esc(state.site.replace("https://", ""))}.${state.keysConfigured ? "" : "<br><b>Development build: no release key embedded.</b>"}`;

  renderBar();
}

function renderBar() {
  if (!state) return;
  const main = $("#btn-main") as HTMLButtonElement, pause = $("#btn-pause") as HTMLButtonElement;
  const bar = $("#progress"), fill = $("#progress-fill");
  const c = state.lastCheck; const p = progress;
  const working = state.busy === "install" && p && !["done", "error", "paused"].includes(p.phase);
  main.classList.remove("pulse"); pause.hidden = true; bar.classList.remove("indeterminate");
  let title = "", detail = "", speed = "", eta = "", pct = 0;

  if (!state.signedIn) { title = "Sign in to play"; main.textContent = "Sign in"; main.disabled = true; }
  else if (state.gameRunning) { title = "Playing"; detail = `Scallywag Nights ${state.installed ?? ""}`; main.textContent = "Running"; main.disabled = true; pct = 100; }
  else if (working && p) {
    const verb: Record<string, string> = { checking: "Checking for updates", planning: "Preparing", downloading: state.installed ? "Updating" : "Installing", assembling: "Installing files", verifying: "Verifying", finalizing: "Finishing up", repairing: "Repairing" };
    title = verb[p.phase] ?? "Working";
    detail = p.phase === "downloading" ? `${fmtSize(p.doneBytes)} of ${fmtSize(p.totalBytes)}` : p.file ? p.file.split("/").pop()! : p.version ? `version ${p.version}` : "";
    pct = p.totalBytes ? (100 * p.doneBytes) / p.totalBytes : 0;
    if (!p.totalBytes) bar.classList.add("indeterminate");
    if (p.phase === "downloading") { speed = p.bytesPerSecond ? `${fmtSize(p.bytesPerSecond)}/s` : ""; eta = fmtEta(p.etaSeconds); }
    main.textContent = `${Math.floor(pct)}%`; main.disabled = true;
    pause.hidden = p.phase !== "downloading"; pause.textContent = "Pause";
  } else if (state.busy === "verify" || state.busy === "repair" || state.busy === "move" || state.busy === "uninstall") {
    title = { verify: "Verifying game files", repair: "Repairing", move: "Moving the game", uninstall: "Uninstalling" }[state.busy]!;
    if (p && p.totalBytes) pct = (100 * p.doneBytes) / p.totalBytes; else bar.classList.add("indeterminate");
    detail = p?.file?.split("/").pop() ?? ""; main.textContent = "Please wait"; main.disabled = true;
  } else if (paused && c && c.action !== "play") {
    title = "Paused"; detail = "Downloaded parts are kept. Resume any time."; main.textContent = "Resume"; main.disabled = false; pct = p && p.totalBytes ? (100 * p.doneBytes) / p.totalBytes : 0;
  } else if (!c) {
    title = p?.phase === "error" ? "Can't check for updates" : "Checking…"; detail = p?.phase === "error" ? p.message ?? "" : "";
    main.textContent = state.installed ? "Play" : "Install"; main.disabled = !state.installed;
  } else if (c.action === "install") {
    title = "Ready to install"; detail = `Version ${c.latest.version}, ${fmtSize(c.latest.fullDownloadSize)} download, ${fmtSize(c.latest.totalSize)} on disk`;
    main.textContent = "Install"; main.disabled = false; main.classList.add("pulse");
  } else if (c.action === "update") {
    title = "Update available"; detail = `${c.installed} to ${c.latest.version}${c.latest.title ? `: ${c.latest.title}` : ""}. Only the changed files are downloaded.`;
    main.textContent = "Update"; main.disabled = false; main.classList.add("pulse");
  } else {
    title = "Ready to play"; detail = `Scallywag Nights ${c.installed}${c.latest.title ? `: ${c.latest.title}` : ""}`; pct = 100;
    main.textContent = "Play"; main.disabled = false; main.classList.add("pulse");
  }
  if (p?.phase === "error" && !working && state.signedIn && c) { title = "Something went wrong"; detail = p.message ?? ""; }

  $("#status-title").textContent = title; $("#status-detail").textContent = detail;
  $("#speed").textContent = speed; $("#eta").textContent = eta; fill.style.width = `${Math.min(100, pct)}%`;
}

// ------------------------------------------------------------------ actions
$("#btn-main").addEventListener("click", async () => {
  if (!state?.lastCheck && !state?.installed) return;
  const c = state!.lastCheck;
  if (!c || c.action === "play") { const r = await sn.play(); if (!r.ok) toast(r.error); return; }
  paused = false; progress = { phase: "planning", doneBytes: 0, totalBytes: 0, bytesPerSecond: 0, etaSeconds: null };
  state!.busy = "install"; renderBar();
  await sn.install();
});
$("#btn-pause").addEventListener("click", async () => { paused = true; await sn.pause(); });
$("#btn-check").addEventListener("click", async () => { const r = await sn.check(); if (r.ok && r.value) toast(r.value.action === "play" ? "You have the latest version." : `Version ${r.value.latest.version} is available.`); loadNews(); });

$("#login-form").addEventListener("submit", async e => {
  e.preventDefault(); const f = new FormData(e.target as HTMLFormElement);
  const btn = $("#login-btn") as HTMLButtonElement; btn.disabled = true; btn.textContent = "Signing in…"; $("#login-error").textContent = "";
  const r = await sn.login(String(f.get("email")), String(f.get("password")), f.get("remember") === "on");
  btn.disabled = false; btn.textContent = "Sign in";
  if (!r.ok) { $("#login-error").textContent = r.error; return; }
  state = r.value; render(); loadNews();
});
$("#gh-btn").addEventListener("click", async () => {
  $("#gh-error").textContent = ""; ($("#gh-btn") as HTMLButtonElement).disabled = true;
  const r = await sn.githubLogin();
  ($("#gh-btn") as HTMLButtonElement).disabled = false;
  if (!r.ok) { $("#gh-error").textContent = r.error; return; }
  $("#gh-code").textContent = r.value.userCode; $("#gh-code-box").hidden = false; $("#gh-btn").hidden = true;
});
$("#gh-reopen").addEventListener("click", async () => {
  const r = await (sn as any).githubOpen();
  $("#gh-error").textContent = r.ok ? "" : r.error;
  if (r.ok) toast("Code copied. Paste it on the GitHub page.");
});
(sn as any).onGithubLoginError((m: string) => { $("#gh-error").textContent = m; $("#gh-code-box").hidden = true; $("#gh-btn").hidden = false; });
$("#link-join").addEventListener("click", e => { e.preventDefault(); void sn.openSite("/scallywag-nights#access"); });
$("#consent-yes").addEventListener("click", async () => { await saveSetting({ telemetry: true }); });
$("#consent-no").addEventListener("click", async () => { await saveSetting({ telemetry: false }); });

async function saveSetting(patch: Record<string, unknown>) {
  const r = await sn.settings(patch); if (r.ok && state) { state.settings = r.value; render(); }
}
$("#auto-update").addEventListener("change", e => saveSetting({ autoUpdate: (e.target as HTMLInputElement).checked }));
$("#close-on-play").addEventListener("change", e => saveSetting({ closeOnPlay: (e.target as HTMLInputElement).checked }));
$("#telemetry").addEventListener("change", e => saveSetting({ telemetry: (e.target as HTMLInputElement).checked }));
$("#g-mode").addEventListener("change", e => saveSetting({ graphics: { mode: (e.target as HTMLSelectElement).value } }));
$("#g-res").addEventListener("change", e => { const [w, h] = (e.target as HTMLSelectElement).value.split("x").map(Number); saveSetting({ graphics: { width: w, height: h } }); });
$("#g-quality").addEventListener("change", e => saveSetting({ graphics: { quality: (e.target as HTMLSelectElement).value } }));
$("#g-monitor").addEventListener("change", e => saveSetting({ graphics: { monitor: Number((e.target as HTMLSelectElement).value) } }));

$("#btn-dir").addEventListener("click", async () => { const r = await sn.chooseDir(); if (!r.ok) toast(r.error); });
$("#btn-verify").addEventListener("click", async () => {
  $("#maint-msg").textContent = "Checking every file…";
  const r = await sn.verify(); if (!r.ok) { $("#maint-msg").textContent = r.error; return; }
  if (!r.value.bad.length) { $("#maint-msg").textContent = `All ${r.value.checked} files are intact.`; return; }
  $("#maint-msg").textContent = `${r.value.bad.length} damaged or missing file(s). Repairing…`;
  const rep = await sn.repair();
  $("#maint-msg").textContent = rep.ok ? `Repaired ${rep.value.repaired.length} file(s). Only those were downloaded again.` : rep.error;
});
$("#btn-rollback").addEventListener("click", async () => {
  if (!confirm(`Switch back to version ${state?.previous}? Automatic updates are turned off so it stays on that version until you update.`)) return;
  const r = await sn.rollbackLocal(); $("#maint-msg").textContent = r.ok ? `Now on version ${r.value}.` : r.error; void sn.check();
});
$("#btn-uninstall").addEventListener("click", async () => { const r = await sn.uninstall(); if (r.ok && r.value) $("#maint-msg").textContent = "Uninstalled. Your saves are still on this computer."; void sn.check(); });
$("#btn-folder").addEventListener("click", () => sn.showFolder());
$("#btn-signout").addEventListener("click", async () => { const r = await sn.logout(); if (r.ok) { state = r.value; render(); } });

$("#feedback").addEventListener("submit", async e => {
  e.preventDefault(); const form = e.target as HTMLFormElement; const f = new FormData(form);
  $("#fb-msg").textContent = "Sending…";
  const r = await sn.feedback({ kind: f.get("kind"), title: f.get("title"), body: f.get("body"), includeSystem: f.get("system") === "on" });
  if (r.ok) { form.reset(); $("#fb-msg").textContent = "Thanks. It's on Bob's list."; } else $("#fb-msg").textContent = r.error;
});

function toast(html: string, button?: { label: string; onClick: () => void }) {
  const t = $("#toast"); t.innerHTML = esc(html); t.hidden = false;
  if (button) { const b = document.createElement("button"); b.className = "btn gold small"; b.textContent = button.label; b.onclick = button.onClick; t.appendChild(b); }
  else setTimeout(() => (t.hidden = true), 4500);
}

// ------------------------------------------------------------------ news and notes
async function loadNews() {
  const r = await sn.news();
  if (!r.ok) { $("#news").innerHTML = `<p class="muted">${esc(r.error)}</p>`; return; }
  const d = r.value as { announcements: { title: string; body: string; created_at: string }[]; notes: { platform: string; version: string; title: string | null; notes: string | null; publishedAt: string }[] };
  $("#news").innerHTML = d.announcements.length
    ? d.announcements.map(a => `<article class="card"><time>${fmtDate(a.created_at)}</time><h3>${esc(a.title)}</h3><p>${esc(a.body)}</p></article>`).join("")
    : `<p class="muted">No announcements yet.</p>`;
  const mine = d.notes.filter(n => n.platform === state?.platform);
  $("#notes").innerHTML = mine.length
    ? mine.map(n => `<article class="card"><span class="meta">${fmtDate(n.publishedAt)}</span><h3>${esc(n.version)}${n.title ? `: ${esc(n.title)}` : ""}</h3><p>${esc(n.notes ?? "No notes for this build.")}</p></article>`).join("")
    : `<p class="muted">No releases published yet.</p>`;
}

// ------------------------------------------------------------------ events from the main process
sn.onProgress(p => {
  progress = p;
  if (p.phase === "paused") paused = true;
  if (p.phase === "done") { paused = false; if (state) state.busy = null; }
  renderBar();
});
sn.onState(s => { if (s.signedIn) { $("#gh-code-box").hidden = true; $("#gh-btn").hidden = false; } state = s; if (s.lastCheck?.action === "play") paused = false; render(); });
sn.onCheck(c => { if (state) { state.lastCheck = c; render(); } });
sn.onLauncherUpdate(u => toast(`Launcher ${u.version} is ready.`, { label: "Restart", onClick: () => sn.restartToUpdate() }));

(async () => {
  const r = await sn.state(); if (r.ok) { state = r.value; render(); }
  void loadNews();
})();
