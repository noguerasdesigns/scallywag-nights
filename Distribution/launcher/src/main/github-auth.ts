// Playtester sign-in with GitHub (device flow of the "Scallywag Nights Launcher" GitHub App).
// The app's client ID is public; there is no client secret in the launcher. The user token it yields can do only what
// the app is allowed to (read release files, open issues) and only on repos the app is installed on, which is just
// the private distribution repo. The token is kept encrypted with the OS keychain (Electron safeStorage).
import { app, safeStorage } from "electron";
import * as fs from "fs";
import * as path from "path";

export type GitHubConfig = { clientId: string; owner: string; repo: string };
export type DeviceCode = { userCode: string; verificationUri: string; expiresIn: number };

export class GitHubAuth {
  token: string | null = null;
  user: { login: string; name: string | null } | null = null;
  private readonly file = path.join(app.getPath("userData"), "github-session.bin");
  private polling = false;
  constructor(readonly cfg: GitHubConfig) {}

  get signedIn() { return Boolean(this.token); }

  /** Starts sign-in: returns the code to show; `done` resolves when the player approved it on github.com. */
  async start(): Promise<{ code: DeviceCode; done: Promise<void> }> {
    const res = await fetch("https://github.com/login/device/code", { method: "POST", headers: { accept: "application/json", "content-type": "application/json" }, body: JSON.stringify({ client_id: this.cfg.clientId }) });
    const j = await res.json() as any;
    if (!res.ok || !j.device_code) throw new Error(j.error_description ?? "GitHub sign-in is not available right now.");
    const code: DeviceCode = { userCode: j.user_code, verificationUri: j.verification_uri, expiresIn: j.expires_in };
    // nothing is opened automatically: the player chooses "Copy code and open GitHub" (see openInBrowser)
    this.polling = true;
    const done = (async () => {
      let interval = (j.interval ?? 5) * 1000; const until = Date.now() + j.expires_in * 1000;
      while (this.polling && Date.now() < until) {
        await new Promise(r => setTimeout(r, interval));
        const t = await fetch("https://github.com/login/oauth/access_token", { method: "POST", headers: { accept: "application/json", "content-type": "application/json" },
          body: JSON.stringify({ client_id: this.cfg.clientId, device_code: j.device_code, grant_type: "urn:ietf:params:oauth:grant-type:device_code" }) }).then(r => r.json() as any).catch(() => ({ error: "network" }));
        if (t.access_token) { this.token = t.access_token; await this.verify(); this.persist(); return; }
        if (t.error === "slow_down") interval += 5000;
        else if (t.error === "access_denied") throw new Error("Sign-in was cancelled on GitHub.");
        else if (t.error === "expired_token") throw new Error("The code expired. Try again.");
      }
      throw new Error("Sign-in timed out. Try again.");
    })();
    return { code, done };
  }
  cancel() { this.polling = false; }

  /** Confirms who signed in and that they can see the playtest repo. */
  async verify() {
    if (!this.token) throw new Error("Not signed in");
    const h = { authorization: `Bearer ${this.token}`, accept: "application/vnd.github+json", "user-agent": "ScallywagNightsLauncher" };
    const me = await fetch("https://api.github.com/user", { headers: h });
    if (me.status === 401) { this.logout(); throw Object.assign(new Error("Your GitHub sign-in expired. Please sign in again."), { status: 401 }); }
    const u = await me.json() as any; this.user = { login: u.login, name: u.name ?? null };
    const repo = await fetch(`https://api.github.com/repos/${this.cfg.owner}/${this.cfg.repo}`, { headers: h });
    if (repo.status === 404 || repo.status === 403)
      throw Object.assign(new Error(`@${u.login} doesn't have playtest access yet. Ask Bob to add this GitHub account.`), { status: 403 });
  }

  async restore(): Promise<boolean> {
    try {
      if (!fs.existsSync(this.file) || !safeStorage.isEncryptionAvailable()) return false;
      this.token = safeStorage.decryptString(fs.readFileSync(this.file));
      await this.verify(); return true;
    } catch (e: any) {
      if (e?.status === 401) return false;
      return Boolean(this.token);   // offline or no access yet: keep the token
    }
  }
  private persist() {
    if (!this.token || !safeStorage.isEncryptionAvailable()) return;
    fs.mkdirSync(path.dirname(this.file), { recursive: true });
    fs.writeFileSync(this.file, safeStorage.encryptString(this.token), { mode: 0o600 });
  }
  logout() { this.token = null; this.user = null; try { fs.rmSync(this.file, { force: true }); } catch { } }

  /** Bug reports and suggestions become issues in the distribution repo. */
  async createIssue(title: string, body: string, labels: string[]) {
    const res = await fetch(`https://api.github.com/repos/${this.cfg.owner}/${this.cfg.repo}/issues`, {
      method: "POST", headers: { authorization: `Bearer ${this.token}`, accept: "application/vnd.github+json", "content-type": "application/json", "user-agent": "ScallywagNightsLauncher" },
      body: JSON.stringify({ title, body, labels }),
    });
    if (!res.ok) throw new Error(`Couldn't send the report (${res.status}).`);
    return (await res.json() as any).html_url as string;
  }
}
