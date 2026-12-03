// A stand-in for nd-builds.com's /api/scallywag/* endpoints, backed by a local bucket folder, for launcher tests.
const http = require("http"); const fs = require("fs"); const path = require("path");
module.exports = function mockSite(bucket, opts = {}) {
  const log = []; let revoked = false;
  const server = http.createServer(async (req, res) => {
    const url = new URL(req.url, "http://x"); let body = "";
    for await (const c of req) body += c;
    const json = (code, o) => { res.writeHead(code, { "content-type": "application/json" }); res.end(JSON.stringify(o)); };
    const authed = (req.headers.authorization || "") === "Bearer access-1";
    log.push(req.method + " " + url.pathname);
    if (url.pathname.startsWith("/bucket/")) {
      const p = path.join(bucket, decodeURIComponent(url.pathname.slice(8)));
      if (!fs.existsSync(p)) return json(404, {});
      const data = fs.readFileSync(p); const m = /bytes=(\d+)-/.exec(req.headers.range || ""); const start = m ? Number(m[1]) : 0;
      res.writeHead(m ? 206 : 200, { "content-length": data.length - start }); return res.end(data.subarray(start));
    }
    switch (url.pathname) {
      case "/api/scallywag/auth/login": { const b = JSON.parse(body); if (b.password !== "correct-horse") return json(401, { error: "Invalid login credentials." }); return json(200, { session: { accessToken: "access-1", refreshToken: "refresh-1", expiresAt: Date.now() / 1000 + 3600 }, playtester: { displayName: "Bob", email: b.email, status: "approved" } }); }
      case "/api/scallywag/auth/refresh": return json(200, { session: { accessToken: "access-1", refreshToken: "refresh-1", expiresAt: Date.now() / 1000 + 3600 }, playtester: { displayName: "Bob", email: "bob@example.com", status: "approved" } });
      case "/api/scallywag/files": {
        if (!authed) return json(401, { error: "Please sign in." }); if (revoked) return json(403, { error: "Your playtester access has been revoked." });
        const b = JSON.parse(body); const port = server.address().port;
        return json(200, { urls: Object.fromEntries(b.keys.map(k => [k, `http://127.0.0.1:${port}/bucket/${k}`])) });
      }
      case "/api/scallywag/releases": {
        const h = fs.existsSync(path.join(bucket, "releases/history.json")) ? JSON.parse(fs.readFileSync(path.join(bucket, "releases/history.json"), "utf8")).payload.releases : [];
        return json(200, { announcements: [{ title: "Christmas comes to the VIP office", body: "The tree goes up December 1. Look for the presents by the window.", created_at: new Date().toISOString() }, { title: "Playtest build is live", body: "Thanks for testing. Report anything weird from the Support tab.", created_at: new Date(Date.now() - 86400e3).toISOString() }], notes: h.filter(r => r.status !== "withdrawn").map(r => ({ platform: r.platform, version: r.version, title: r.title, notes: r.notes, publishedAt: r.publishedAt })) });
      }
      case "/api/scallywag/feedback": case "/api/scallywag/telemetry": log.push(body); return json(authed ? 200 : 401, { ok: authed });
    }
    json(404, { error: "not found" });
  });
  return new Promise(r => server.listen(opts.port || 0, "127.0.0.1", () => r({ url: `http://127.0.0.1:${server.address().port}`, log, close: () => server.close(), revoke: v => { revoked = v; } })));
};
