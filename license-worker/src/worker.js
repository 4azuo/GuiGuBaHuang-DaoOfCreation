// Cloudflare Worker: keys of a licensed mod (ModLib LicenseHelper) for its Ko-fi supporters.
//   POST /kofi   Ko-fi webhook: checks the verification token, signs a key for an eligible payment, keeps it (KV) for /claim,
//                tells the author (Discord webhook, optional)
//   GET  /claim  page where a supporter gets their key with the e-mail of their Ko-fi payment
//   POST /renew  check by the mod at each start: JSON {key (a key signed here), renew (default true)} -> {key, ips, warn,
//                blocked}: key = the newest key of the same e-mail when renew and it ends later (a newer payment came: the
//                membership is still paid), else null; ips = networks the key was used from (share detection)
//   POST /issue  key made by the author (gift, test): Authorization: Bearer <ADMIN_TOKEN>, JSON {name, email?, days?, tier?}
//   POST /revoke keys taken back by the author: Authorization: Bearer <ADMIN_TOKEN>, JSON {key? | email? | id?, undo?}: the
//                key (its payment, or every key of its e-mail when it has one), an e-mail, a payment id; /claim gives no
//                key of it any more, /renew answers {revoked: true} and the game removes the key (from the next start)
// Share detection: /claim and /renew count the networks (IP addresses, kept as an HMAC) of each supporter over SHARE_DAYS;
// above SHARE_WARN_IPS the mod and the claim page warn (a VPN or a mobile network counts several), above SHARE_BLOCK_IPS
// the key is not renewed any more; the author is told on Discord when a supporter goes above each.
// Tries per network: CLAIM_LIMITER, RENEW_LIMITER (rate limiting bindings of wrangler.toml).
// Secrets: LICENSE_PRIVATE_JWK, KOFI_VERIFICATION_TOKEN, ADMIN_TOKEN, DISCORD_WEBHOOK_URL (optional)
// Vars (wrangler.toml): MOD_ID, MOD_NAME, KOFI_URL, SUBSCRIPTION_DAYS, DONATION_DAYS, MIN_AMOUNT, TIERS, SHARE_DAYS,
//                       SHARE_WARN_IPS, SHARE_BLOCK_IPS
// KV binding: KEYS

import { importPrivateKey, importPublicKey, makeKey, verifyKey } from "./license.mjs";

const KEEP = 5; // keys kept per e-mail (latest first)

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    try {
      if (url.pathname === "/kofi" && request.method === "POST") return await kofi(request, env);
      if (url.pathname === "/claim" && request.method === "GET") return html(claimPage(env));
      if (url.pathname === "/claim" && request.method === "POST") {
        if (!(await allowed(env.CLAIM_LIMITER, request))) return html(claimPage(env, "Too many tries: wait a minute."), 429);
        return await claim(request, env);
      }
      if (url.pathname === "/renew" && request.method === "POST") {
        if (!(await allowed(env.RENEW_LIMITER, request))) return Response.json({ error: "too many requests" }, { status: 429 });
        return await renew(request, env);
      }
      if (url.pathname === "/issue" && request.method === "POST") return await issue(request, env);
      if (url.pathname === "/revoke" && request.method === "POST") return await revoke(request, env);
      if (url.pathname === "/") return Response.redirect(new URL("/claim", url).toString(), 302);
      return new Response("Not found", { status: 404 });
    } catch (e) {
      console.error(e);
      return new Response("Error", { status: 500 });
    }
  },
};

// ---------- Ko-fi ----------

async function kofi(request, env) {
  const form = await request.formData();
  const raw = form.get("data");
  if (!raw) return new Response("no data", { status: 400 });
  const d = JSON.parse(raw);
  if (!env.KOFI_VERIFICATION_TOKEN || d.verification_token !== env.KOFI_VERIFICATION_TOKEN)
    return new Response("bad token", { status: 401 });

  // Ko-fi sends a webhook again when it got no 200: one key per message
  const seen = `msg:${d.message_id}`;
  if (await env.KEYS.get(seen)) return new Response("ok (already done)");

  const days = keyDays(d, env);
  if (days === null) {
    await env.KEYS.put(seen, "skipped", { expirationTtl: 60 * 60 * 24 * 30 });
    await notify(env, `Ko-fi ${d.type} of ${d.from_name} (${d.amount} ${d.currency}${d.tier_name ? ", " + d.tier_name : ""}): no key (rules)`);
    return new Response("ok (no key)");
  }

  const k = await makeKey(await privateKey(env), {
    mod: env.MOD_ID,
    name: d.from_name,
    email: d.email,
    id: d.kofi_transaction_id || d.message_id,
    tier: d.tier_name || d.type,
    days,
  });
  if (d.email) await keepKey(env, d.email, k);
  await env.KEYS.put(seen, "done", { expirationTtl: 60 * 60 * 24 * 30 });
  await notify(env, `Ko-fi ${d.type} of ${d.from_name} (${d.amount} ${d.currency}${d.tier_name ? ", " + d.tier_name : ""}): key until ${until(k.payload)}` +
    (d.email ? " - kept for /claim" : " - NO e-mail: send the key yourself") + `\n\`\`\`${k.key}\`\`\``);
  return new Response("ok");
}

/** Days of the key of a payment (0 = never expires); null: no key. */
function keyDays(d, env) {
  const tiers = (env.TIERS || "").split(",").map((x) => x.trim().toLowerCase()).filter(Boolean);
  if (d.type === "Subscription") {
    if (tiers.length && !tiers.includes((d.tier_name || "").toLowerCase())) return null;
    return num(env.SUBSCRIPTION_DAYS, 35);
  }
  if (d.type === "Donation" || d.type === "Shop Order") {
    if (parseFloat(d.amount) < num(env.MIN_AMOUNT, 3)) return null;
    return num(env.DONATION_DAYS, 0);
  }
  return null;
}

// ---------- claim ----------

async function claim(request, env) {
  const form = await request.formData();
  const email = String(form.get("email") || "").trim();
  if (!email) return html(claimPage(env, "Enter your e-mail."));
  const id = await emailKey(email);
  const list = JSON.parse((await env.KEYS.get(id)) || "[]");
  const now = Math.floor(Date.now() / 1000);
  if (await env.KEYS.get(`revoked:${id.slice(5)}`)) return html(claimPage(env, "The keys of this e-mail were revoked: write to the author."));
  const valid = list.filter((x) => (!x.exp || x.exp > now) && !x.revoked);
  if (!valid.length) return html(claimPage(env, list.length ? "Your key has expired: support again to get a new one." : "No key for this e-mail (use the e-mail of your Ko-fi payment; a payment takes a minute to arrive)."));
  const share = await useFrom(env, request, id.slice(5), valid[0].name);
  return html(keyPage(env, valid[0], share));
}

async function keepKey(env, email, k) {
  const id = await emailKey(email);
  const list = JSON.parse((await env.KEYS.get(id)) || "[]");
  list.unshift({ key: k.key, exp: k.payload.exp, iat: k.payload.iat, name: k.payload.n, tier: k.payload.t });
  await env.KEYS.put(id, JSON.stringify(list.slice(0, KEEP)));
}

// e-mails are not kept: their SHA-256 is the KV key
async function emailKey(email) {
  const h = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(email.trim().toLowerCase()));
  return "mail:" + [...new Uint8Array(h)].map((b) => b.toString(16).padStart(2, "0")).join("");
}

// ---------- renew (mod) ----------

async function renew(request, env) {
  let body;
  try {
    body = await request.json();
  } catch {
    return Response.json({ error: "bad request" }, { status: 400 });
  }
  const p = await verifyKey(await publicKey(env), body?.key);
  if (!p || p.m !== env.MOD_ID) return Response.json({ error: "not a key of this mod" }, { status: 403 });
  // the supporter: their e-mail (all their keys), else the payment of the key
  const mail = p.e ? await emailKey(p.e) : null;
  const share = await useFrom(env, request, mail ? mail.slice(5) : `pay-${p.i}`, p.n);
  const answer = (key, reason) => Response.json({ key, ...share, ...(reason ? { reason } : {}) });
  if ((mail && (await env.KEYS.get(`revoked:${mail.slice(5)}`))) || (await env.KEYS.get(`revoked:pay-${p.i}`))) {
    await notify(env, `Revoked key used: ${p.n} (${p.t}, payment ${p.i}): the game removes it`);
    return Response.json({ key: null, revoked: true, ...share });
  }
  if (share.blocked) return answer(null, "used from too many networks: not renewed");
  if (body.renew === false) return answer(null);
  if (!mail) return answer(null, "key without e-mail");
  const list = JSON.parse((await env.KEYS.get(mail)) || "[]");
  const now = Math.floor(Date.now() / 1000);
  // the newest key of the supporter that ends later than the one sent (0 = never ends)
  const end = (x) => (x.exp ? x.exp : Infinity);
  const better = list.filter((x) => (!x.exp || x.exp > now) && end(x) > end(p)).sort((a, b) => end(b) - end(a))[0];
  if (better) await notify(env, `Key renewed by the mod: ${p.n} (${p.t}), until ${until(better)}`);
  return answer(better ? better.key : null);
}

// ---------- share detection ----------

/**
 * A use of the key of a supporter (who: SHA-256 of their e-mail, or "pay-<payment id>") from the network of the request:
 * the networks of the last SHARE_DAYS days, as HMACs of the IP addresses (ADMIN_TOKEN: not readable, not guessable). The
 * author is told once when the supporter goes above SHARE_WARN_IPS, and above SHARE_BLOCK_IPS.
 * @returns {{ips: number, warn: boolean, blocked: boolean, days: number, blockAt: number}} (days, blockAt: for the texts of the game)
 */
async function useFrom(env, request, who, name) {
  const days = num(env.SHARE_DAYS, 30), warnAt = num(env.SHARE_WARN_IPS, 5), blockAt = num(env.SHARE_BLOCK_IPS, 10);
  const ip = request.headers.get("CF-Connecting-IP") || "unknown";
  const net = (await hmac(env.ADMIN_TOKEN || env.MOD_ID, ip)).slice(0, 16);
  const id = `ips:${who}`;
  const map = JSON.parse((await env.KEYS.get(id)) || "{}");
  const now = Math.floor(Date.now() / 1000);
  let changed = false;
  for (const k of Object.keys(map)) if (map[k] < now - days * 86400) { delete map[k]; changed = true; }
  const isNew = !map[net];
  // written for a new network, or once a day for a known one (the free plan of KV: about 1000 writes a day)
  if (isNew || map[net] < now - 86400) { map[net] = now; changed = true; }
  if (changed) await env.KEYS.put(id, JSON.stringify(map), { expirationTtl: days * 86400 });
  const ips = Object.keys(map).length;
  if (isNew && (ips === warnAt + 1 || ips === blockAt + 1))
    await notify(env, `Share check: the key of ${name} was used from ${ips} networks in ${days} days` +
      (ips > blockAt ? ` - above ${blockAt}: not renewed any more` : ` - above ${warnAt}: the player is warned`));
  return { ips, warn: ips > warnAt, blocked: ips > blockAt, days, blockAt };
}

/**
 * Tries per network (rate limiting binding of Cloudflare, wrangler.toml [[ratelimits]]: no KV write): /claim must not be
 * a way to try e-mails one after the other. Without the binding: allowed.
 */
async function allowed(limiter, request) {
  if (!limiter) return true;
  try {
    const { success } = await limiter.limit({ key: request.headers.get("CF-Connecting-IP") || "unknown" });
    return success;
  } catch (e) {
    console.error("rate limit", e);
    return true;
  }
}

async function hmac(secret, text) {
  const k = await crypto.subtle.importKey("raw", new TextEncoder().encode(String(secret)), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  const s = await crypto.subtle.sign("HMAC", k, new TextEncoder().encode(text));
  return [...new Uint8Array(s)].map((b) => b.toString(16).padStart(2, "0")).join("");
}

// ---------- issue (author) ----------

async function issue(request, env) {
  const auth = request.headers.get("Authorization") || "";
  if (!env.ADMIN_TOKEN || auth !== `Bearer ${env.ADMIN_TOKEN}`) return new Response("unauthorized", { status: 401 });
  const o = await request.json();
  const k = await makeKey(await privateKey(env), { mod: env.MOD_ID, name: o.name, email: o.email, tier: o.tier || "gift", days: num(o.days, 0) });
  if (o.email) await keepKey(env, o.email, k);
  return Response.json({ key: k.key, payload: k.payload });
}

// ---------- revoke (author) ----------

async function revoke(request, env) {
  const auth = request.headers.get("Authorization") || "";
  if (!env.ADMIN_TOKEN || auth !== `Bearer ${env.ADMIN_TOKEN}`) return new Response("unauthorized", { status: 401 });
  const o = await request.json();
  const ids = [];
  if (o.key) {
    const p = await verifyKey(await publicKey(env), o.key);
    if (!p || p.m !== env.MOD_ID) return Response.json({ error: "not a key of this mod" }, { status: 400 });
    ids.push(p.e ? (await emailKey(p.e)).slice(5) : `pay-${p.i}`);
  }
  if (o.email) ids.push((await emailKey(o.email)).slice(5));
  if (o.id) ids.push(`pay-${o.id}`);
  if (!ids.length) return Response.json({ error: "key, email or id" }, { status: 400 });
  for (const id of ids) {
    if (o.undo) await env.KEYS.delete(`revoked:${id}`);
    else await env.KEYS.put(`revoked:${id}`, JSON.stringify({ at: Math.floor(Date.now() / 1000), reason: o.reason || "" }));
  }
  await notify(env, `${o.undo ? "Revocation undone" : "Revoked"}: ${ids.join(", ")}${o.reason ? ` (${o.reason})` : ""}`);
  return Response.json({ revoked: !o.undo, ids });
}

// ---------- helpers ----------

let _key, _pub;
async function privateKey(env) {
  return (_key ??= await importPrivateKey(env.LICENSE_PRIVATE_JWK));
}
async function publicKey(env) {
  return (_pub ??= await importPublicKey(env.LICENSE_PRIVATE_JWK));
}

async function notify(env, content) {
  if (!env.DISCORD_WEBHOOK_URL) return;
  try {
    await fetch(env.DISCORD_WEBHOOK_URL, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ content: content.slice(0, 1900) }) });
  } catch (e) {
    console.error("discord", e);
  }
}

function num(v, def) {
  const n = parseFloat(v);
  return Number.isFinite(n) ? n : def;
}

const until = (p) => (p.exp ? new Date(p.exp * 1000).toISOString().slice(0, 10) : "never");

const esc = (s) => String(s ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);

function html(body, status = 200) {
  return new Response(body, { status, headers: { "Content-Type": "text/html; charset=utf-8" } });
}

function layout(env, inner) {
  return `<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>${esc(env.MOD_NAME)} - Supporter key</title>
<style>body{font-family:system-ui,sans-serif;max-width:640px;margin:40px auto;padding:0 16px;background:#f6f1e7;color:#2b2118}
h1{font-size:1.4em}input,button,textarea{font:inherit;padding:8px;border-radius:6px;border:1px solid #b49a77}
input{width:100%;box-sizing:border-box}button{background:#7a3b1d;color:#fff;border:none;cursor:pointer;margin-top:8px}
textarea{width:100%;box-sizing:border-box;height:130px;word-break:break-all;font-family:monospace;font-size:12px}
.msg{color:#8a1c0c}.note{color:#6b5a45;font-size:.9em}</style></head><body>${inner}</body></html>`;
}

function claimPage(env, msg) {
  return layout(env, `<h1>${esc(env.MOD_NAME)} - Supporter key</h1>
<p>Enter the e-mail of your Ko-fi payment to get your key.</p>
<form method="post"><input type="email" name="email" required placeholder="you@example.com"><button>Get my key</button></form>
${msg ? `<p class="msg">${esc(msg)}</p>` : ""}
${env.KOFI_URL ? `<p class="note">Not a supporter yet? <a href="${esc(env.KOFI_URL)}">${esc(env.KOFI_URL)}</a></p>` : ""}`);
}

function keyPage(env, k, share) {
  const warn = share?.warn
    ? `<p class="msg">This key was used from ${share.ips} different networks in the last ${num(env.SHARE_DAYS, 30)} days. A key is for one supporter: ` +
      `do not share it. A VPN or a mobile network can count as several networks. Above ${num(env.SHARE_BLOCK_IPS, 10)} the key is not renewed any more.</p>`
    : "";
  return layout(env, `<h1>${esc(env.MOD_NAME)} - Supporter key</h1>${warn}
<p>Thank you, ${esc(k.name)}! Your key (until ${esc(until(k))}):</p>
<textarea id="k" readonly>${esc(k.key)}</textarea>
<button onclick="navigator.clipboard.writeText(document.getElementById('k').value);this.textContent='Copied'">Copy</button>
<p class="note">In the game: title screen, button "${esc(env.MOD_NAME)}: enter key", paste the key, Save, restart the game.</p>`);
}
