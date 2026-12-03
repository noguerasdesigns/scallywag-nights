// The launcher's connection to nd-builds.com: sign-in, session refresh, signed game-file URLs, news, feedback and
// (opt-in) install reports. The refresh token is kept encrypted with the OS keychain (Electron safeStorage) only when
// the player ticks "Remember me".
import { app, safeStorage } from "electron";
import * as fs from "fs";
import * as path from "path";

export const SITE = (process.env.SN_SITE || "https://nd-builds.com").replace(/\/$/, "");

export type Playtester = { displayName: string; email: string; status: string };
type Session = { accessToken: string; refreshToken: string; expiresAt: number };

export class SiteError extends Error { constructor(message: string, readonly status: number) { super(message); } }

export class SiteClient {
  private session: Session | null = null;
  playtester: Playtester | null = null;
  private remember = false;
  private readonly file = path.join(app.getPath("userData"), "session.bin");

  get signedIn() { return Boolean(this.session); }

  private async call(pathname: string, init: RequestInit & { auth?: boolean } = {}): Promise<any> {
    const doFetch = async () => {
      const headers: Record<string, string> = { "content-type": "application/json", "user-agent": `ScallywagNightsLauncher/${app.getVersion()}` };
      if (init.auth) {
        await this.ensureFresh();
        if (!this.session) throw new SiteError("Please sign in.", 401);
        headers.authorization = `Bearer ${this.session.accessToken}`;
      }
      return fetch(SITE + pathname, { ...init, headers: { ...headers, ...(init.headers as Record<string, string> | undefined) }, signal: AbortSignal.timeout(30_000) });
    };
    let res: Response;
    try { res = await doFetch(); } catch (e: any) { if (e instanceof SiteError) throw e; throw new SiteError("Can't reach nd-builds.com. Check your internet connection.", 0); }
    if (res.status === 401 && init.auth && this.session) {
      await this.refresh().catch(() => undefined);
      if (this.session) res = await doFetch();
    }
    const json = await res.json().catch(() => ({}));
    if (!res.ok) throw new SiteError(json.error ?? `Server error (${res.status})`, res.status);
    return json;
  }

  async login(email: string, password: string, remember: boolean) {
    const r = await this.call("/api/scallywag/auth/login", { method: "POST", body: JSON.stringify({ email, password, client: "launcher" }) });
    this.session = r.session; this.playtester = r.playtester; this.remember = remember;
    this.persist();
    return this.playtester;
  }

  logout() {
    this.session = null; this.playtester = null; this.remember = false;
    try { fs.rmSync(this.file, { force: true }); } catch { }
  }

  /** Restores a remembered session at start-up. */
  async restore(): Promise<boolean> {
    try {
      if (!fs.existsSync(this.file) || !safeStorage.isEncryptionAvailable()) return false;
      const refreshToken = safeStorage.decryptString(fs.readFileSync(this.file));
      this.session = { accessToken: "", refreshToken, expiresAt: 0 }; this.remember = true;
      await this.refresh();
      return true;
    } catch (e) {
      if (e instanceof SiteError && e.status === 0) return Boolean(this.session);   // offline: keep the token, try again later
      this.logout(); return false;
    }
  }

  private async refresh() {
    if (!this.session) return;
    const res = await fetch(SITE + "/api/scallywag/auth/refresh", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ refreshToken: this.session.refreshToken }), signal: AbortSignal.timeout(20_000) })
      .catch(() => { throw new SiteError("Can't reach nd-builds.com.", 0); });
    const json = await res.json().catch(() => ({}));
    if (!res.ok) { this.logout(); throw new SiteError(json.error ?? "Please sign in again.", res.status); }
    this.session = json.session; this.playtester = json.playtester; this.persist();
  }

  private async ensureFresh() {
    if (this.session && this.session.expiresAt - 90 < Date.now() / 1000) await this.refresh();
  }

  private persist() {
    if (!this.remember || !this.session || !safeStorage.isEncryptionAvailable()) return;
    fs.mkdirSync(path.dirname(this.file), { recursive: true });
    fs.writeFileSync(this.file, safeStorage.encryptString(this.session.refreshToken), { mode: 0o600 });
  }

  // ---------------------------------------------------------------- API
  files(platform: string, keys: string[]): Promise<{ urls: Record<string, string> }> {
    return this.call("/api/scallywag/files", { method: "POST", auth: true, body: JSON.stringify({ platform, keys }) });
  }
  releases() { return this.call("/api/scallywag/releases"); }
  feedback(body: unknown) { return this.call("/api/scallywag/feedback", { method: "POST", auth: true, body: JSON.stringify(body) }); }
  telemetry(body: unknown) { return this.call("/api/scallywag/telemetry", { method: "POST", auth: true, body: JSON.stringify({ consent: true, ...(body as object) }) }).catch(() => undefined); }
}
