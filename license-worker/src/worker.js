// Cloudflare Worker: keys of the licensed mods / software (ModLib LicenseHelper) for their Ko-fi members.
// Products (PRODUCTS of wrangler.toml, JSON): id -> {mod, name, tiers, days, jwk, kv}: the mod id written in its keys, its
// name, the Ko-fi membership tiers that get its key, the days of a key, the secret holding its private JWK (each mod has
// its own key pair), the prefix of its KV entries ("" for the first product, Dao of Creation: its entries from before the
// products; "<id>:" by default).
//   POST /kofi              Ko-fi webhook (one for the account): checks the verification token; a membership payment
//                           (Subscription) gets a key of each product whose tiers have its tier, kept (KV) for /claim;
//                           a one-off donation or a shop order gets no key; tells the author (Discord webhook, optional)
//   GET  /<product>/claim   page where a member gets the key of the product with the e-mail of their Ko-fi payment
//   POST /<product>/renew   check by the mod at each start: JSON {key (a key of this product), renew (default true)} ->
//                           {key, ips, warn, blocked}: key = the newest key of the same e-mail when renew and it ends
//                           later (a newer membership payment came), else null; ips = networks the key was used from
//   POST /<product>/issue   key made by the author (gift, test): Authorization: Bearer <ADMIN_TOKEN>, JSON {name, email?, days?, tier?}
//   POST /<product>/revoke  keys taken back by the author: Authorization: Bearer <ADMIN_TOKEN>, JSON {key? | email? | id?, undo?}
//   /claim, /renew, /issue, /revoke: the same for DEFAULT_PRODUCT (the addresses of the mods released before the products)
// Only the keys of the product are given by its /claim and /renew: its mod id, a tier of the product (or made by the
// author with /issue): a key of another product, of another tier, or of an older one-off donation is not.
// Share detection: /claim and /renew count the networks (IP addresses, kept as an HMAC) of each member of a product over
// SHARE_DAYS; above SHARE_WARN_IPS the mod and the claim page warn, above SHARE_BLOCK_IPS the key is not renewed any more.
// Tries per network: CLAIM_LIMITER, RENEW_LIMITER (rate limiting bindings of wrangler.toml).
// Secrets: the private JWK of each product (PRODUCTS[].jwk, e.g. LICENSE_PRIVATE_JWK), KOFI_VERIFICATION_TOKEN,
//          ADMIN_TOKEN, DISCORD_WEBHOOK_URL (optional)
// Vars (wrangler.toml): PRODUCTS, DEFAULT_PRODUCT, KOFI_URL, SHARE_DAYS, SHARE_WARN_IPS, SHARE_BLOCK_IPS
// KV binding: KEYS

import { importPrivateKey, importPublicKey, makeKey, verifyKey } from "./license.mjs";

const KEEP = 5; // keys kept per e-mail and product (latest first)
const ADMIN_TIER = "gift"; // tier of a key made by the author when none is given

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    try {
      const parts = url.pathname.split("/").filter(Boolean);
      if (parts.length === 0) return html(indexPage(env));
      if (parts.length === 1 && parts[0] === "kofi" && request.method === "POST") return await kofi(request, env);
      // /<product>/<action>, or /<action> of the default product
      const [id, action] = parts.length === 1 ? [env.DEFAULT_PRODUCT, parts[0]] : parts;
      const p = product(env, id);
      if (!p || parts.length > 2) return new Response("Not found", { status: 404 });
      if (action === "claim" && request.method === "GET") return html(claimPage(env, p));
      if (action === "claim" && request.method === "POST") {
        if (!(await allowed(env.CLAIM_LIMITER, request))) return html(claimPage(env, p, "Too many tries: wait a minute."), 429);
        return await claim(request, env, p);
      }
      if (action === "renew" && request.method === "POST") {
        if (!(await allowed(env.RENEW_LIMITER, request))) return Response.json({ error: "too many requests" }, { status: 429 });
        return await renew(request, env, p);
      }
      if (action === "issue" && request.method === "POST") return await issue(request, env, p);
      if (action === "revoke" && request.method === "POST") return await revoke(request, env, p);
      return new Response("Not found", { status: 404 });
    } catch (e) {
      console.error(e);
      return new Response("Error", { status: 500 });
    }
  },
};

// ---------- products ----------

/** Every product of PRODUCTS (a JSON text or an object), with its defaults. */
export function products(env) {
  const raw = typeof env.PRODUCTS === "string" ? JSON.parse(env.PRODUCTS || "{}") : env.PRODUCTS || {};
  return Object.entries(raw).map(([id, o]) => ({
    id,
    mod: o.mod,
    name: o.name || id,
    tiers: (o.tiers || []).map((t) => String(t).trim().toLowerCase()).filter(Boolean),
    tierNames: o.tiers || [],
    days: num(o.days, 60),
    jwk: o.jwk || "LICENSE_PRIVATE_JWK",
    kv: o.kv ?? `${id}:`,
  }));
}

function product(env, id) {
  return id ? products(env).find((p) => p.id === String(id).toLowerCase()) || null : null;
}

/** The products whose membership tiers have this tier. */
function productsOfTier(env, tier) {
  const t = String(tier || "").trim().toLowerCase();
  return t ? products(env).filter((p) => p.tiers.includes(t)) : [];
}

/** A kept key that /claim and /renew of the product may give: made by the author, or of a membership tier of the product. */
function eligible(p, x) {
  return !!x && (x.admin === true || p.tiers.includes(String(x.tier || "").toLowerCase()));
}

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
  const what = `Ko-fi ${d.type} of ${d.from_name} (${d.amount} ${d.currency}${d.tier_name ? ", " + d.tier_name : ""})`;

  // only a membership gets a key: one of each product of its tier
  const list = d.type === "Subscription" ? productsOfTier(env, d.tier_name) : [];
  if (!list.length) {
    await env.KEYS.put(seen, "skipped", { expirationTtl: 60 * 60 * 24 * 30 });
    await notify(env, `${what}: no key (${d.type === "Subscription" ? `no product has the tier "${d.tier_name}"` : "only a membership gets a key"})`);
    return new Response("ok (no key)");
  }
  const lines = [];
  for (const p of list) {
    const k = await makeKey(await privateKey(env, p), {
      mod: p.mod,
      name: d.from_name,
      email: d.email,
      id: d.kofi_transaction_id || d.message_id,
      tier: d.tier_name,
      days: p.days,
    });
    if (d.email) await keepKey(env, p, d.email, k);
    lines.push(`${p.name}: key until ${until(k.payload)}\n\`\`\`${k.key}\`\`\``);
  }
  await env.KEYS.put(seen, "done", { expirationTtl: 60 * 60 * 24 * 30 });
  await notify(env, `${what}:` + (d.email ? " kept for /claim" : " NO e-mail: send the key yourself") + "\n" + lines.join("\n"));
  return new Response("ok");
}

// ---------- claim ----------

async function claim(request, env, p) {
  const form = await request.formData();
  const email = String(form.get("email") || "").trim();
  if (!email) return html(claimPage(env, p, "Enter your e-mail."));
  const sha = await sha256(email);
  if (await env.KEYS.get(`${p.kv}revoked:${sha}`)) return html(claimPage(env, p, "The keys of this e-mail were revoked: write to the author."));
  const list = await keptKeys(env, p, sha);
  const now = Math.floor(Date.now() / 1000);
  const mine = list.filter((x) => eligible(p, x));
  const valid = mine.filter((x) => (!x.exp || x.exp > now) && !x.revoked);
  if (!valid.length)
    return html(claimPage(env, p, mine.length
      ? `Your key has expired: it comes back with your next membership payment (${tierText(p)}).`
      : `No key of ${p.name} for this e-mail. A key comes with the Ko-fi membership ${tierText(p)} (a one-off donation gets no key); use the e-mail of your Ko-fi payment, a payment takes a minute to arrive.`));
  const share = await useFrom(env, p, request, sha, valid[0].name);
  return html(keyPage(env, p, valid[0], share));
}

/** The keys kept for an e-mail (SHA-256) and a product, latest first. */
async function keptKeys(env, p, sha) {
  return JSON.parse((await env.KEYS.get(`${p.kv}mail:${sha}`)) || "[]");
}

async function keepKey(env, p, email, k, admin = false) {
  const sha = await sha256(email);
  const list = await keptKeys(env, p, sha);
  list.unshift({ key: k.key, exp: k.payload.exp, iat: k.payload.iat, name: k.payload.n, tier: k.payload.t, ...(admin ? { admin: true } : {}) });
  await env.KEYS.put(`${p.kv}mail:${sha}`, JSON.stringify(list.slice(0, KEEP)));
}

// e-mails are not kept: their SHA-256 is in the KV keys
async function sha256(email) {
  const h = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(String(email).trim().toLowerCase()));
  return [...new Uint8Array(h)].map((b) => b.toString(16).padStart(2, "0")).join("");
}

// ---------- renew (mod) ----------

async function renew(request, env, p) {
  let body;
  try {
    body = await request.json();
  } catch {
    return Response.json({ error: "bad request" }, { status: 400 });
  }
  const k = await verifyKey(await publicKey(env, p), body?.key);
  if (!k || k.m !== p.mod) return Response.json({ error: `not a key of ${p.name}` }, { status: 403 });
  // the member: their e-mail (all their keys of the product), else the payment of the key
  const sha = k.e ? await sha256(k.e) : null;
  const who = sha || `pay-${k.i}`;
  const share = await useFrom(env, p, request, who, k.n);
  const answer = (key, reason) => Response.json({ key, ...share, ...(reason ? { reason } : {}) });
  if ((sha && (await env.KEYS.get(`${p.kv}revoked:${sha}`))) || (await env.KEYS.get(`${p.kv}revoked:pay-${k.i}`))) {
    await notify(env, `${p.name}: revoked key used: ${k.n} (${k.t}, payment ${k.i}): the game removes it`);
    return Response.json({ key: null, revoked: true, ...share });
  }
  if (share.blocked) return answer(null, "used from too many networks: not renewed");
  if (body.renew === false) return answer(null);
  if (!sha) return answer(null, "key without e-mail");
  const now = Math.floor(Date.now() / 1000);
  // the newest key of the member for this product (its tiers, or made by the author) that ends later than the one sent
  const end = (x) => (x.exp ? x.exp : Infinity);
  const better = (await keptKeys(env, p, sha))
    .filter((x) => eligible(p, x) && (!x.exp || x.exp > now) && end(x) > end(k))
    .sort((a, b) => end(b) - end(a))[0];
  if (better) await notify(env, `${p.name}: key renewed by the mod: ${k.n} (${better.tier}), until ${until(better)}`);
  return answer(better ? better.key : null);
}

// ---------- share detection ----------

/**
 * A use of the key of a member of a product (who: SHA-256 of their e-mail, or "pay-<payment id>") from the network of the
 * request: the networks of the last SHARE_DAYS days, as HMACs of the IP addresses (ADMIN_TOKEN: not readable, not
 * guessable). The author is told once when the member goes above SHARE_WARN_IPS, and above SHARE_BLOCK_IPS.
 * @returns {{ips: number, warn: boolean, blocked: boolean, days: number, blockAt: number}} (days, blockAt: for the texts of the game)
 */
async function useFrom(env, p, request, who, name) {
  const days = num(env.SHARE_DAYS, 30), warnAt = num(env.SHARE_WARN_IPS, 5), blockAt = num(env.SHARE_BLOCK_IPS, 10);
  const ip = request.headers.get("CF-Connecting-IP") || "unknown";
  const net = (await hmac(env.ADMIN_TOKEN || p.mod, ip)).slice(0, 16);
  const id = `${p.kv}ips:${who}`;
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
    await notify(env, `${p.name}: share check: the key of ${name} was used from ${ips} networks in ${days} days` +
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

// ---------- issue / revoke (author) ----------

const isAdmin = (request, env) => !!env.ADMIN_TOKEN && (request.headers.get("Authorization") || "") === `Bearer ${env.ADMIN_TOKEN}`;

async function issue(request, env, p) {
  if (!isAdmin(request, env)) return new Response("unauthorized", { status: 401 });
  const o = await request.json();
  const k = await makeKey(await privateKey(env, p), { mod: p.mod, name: o.name, email: o.email, tier: o.tier || ADMIN_TIER, days: num(o.days, 0) });
  if (o.email) await keepKey(env, p, o.email, k, true);
  return Response.json({ product: p.id, key: k.key, payload: k.payload });
}

async function revoke(request, env, p) {
  if (!isAdmin(request, env)) return new Response("unauthorized", { status: 401 });
  const o = await request.json();
  const ids = [];
  if (o.key) {
    const k = await verifyKey(await publicKey(env, p), o.key);
    if (!k || k.m !== p.mod) return Response.json({ error: `not a key of ${p.name}` }, { status: 400 });
    ids.push(k.e ? await sha256(k.e) : `pay-${k.i}`);
  }
  if (o.email) ids.push(await sha256(o.email));
  if (o.id) ids.push(`pay-${o.id}`);
  if (!ids.length) return Response.json({ error: "key, email or id" }, { status: 400 });
  for (const id of ids) {
    if (o.undo) await env.KEYS.delete(`${p.kv}revoked:${id}`);
    else await env.KEYS.put(`${p.kv}revoked:${id}`, JSON.stringify({ at: Math.floor(Date.now() / 1000), reason: o.reason || "" }));
  }
  await notify(env, `${p.name}: ${o.undo ? "revocation undone" : "revoked"}: ${ids.join(", ")}${o.reason ? ` (${o.reason})` : ""}`);
  return Response.json({ product: p.id, revoked: !o.undo, ids });
}

// ---------- helpers ----------

const _keys = new Map();
/** The private key of a product (its secret PRODUCTS[].jwk), and its public part for the checks. */
async function privateKey(env, p) {
  const k = `sign:${p.id}`;
  if (!_keys.has(k)) _keys.set(k, await importPrivateKey(jwkOf(env, p)));
  return _keys.get(k);
}
async function publicKey(env, p) {
  const k = `verify:${p.id}`;
  if (!_keys.has(k)) _keys.set(k, await importPublicKey(jwkOf(env, p)));
  return _keys.get(k);
}
function jwkOf(env, p) {
  const jwk = env[p.jwk];
  if (!jwk) throw new Error(`no secret ${p.jwk} (private key of ${p.id})`);
  return jwk;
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

const tierText = (p) => p.tierNames.map((t) => `"${t}"`).join(" or ") || "of this product";

const esc = (s) => String(s ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);

function html(body, status = 200) {
  return new Response(body, { status, headers: { "Content-Type": "text/html; charset=utf-8" } });
}

function layout(title, inner) {
  return `<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>${esc(title)}</title>
<style>body{font-family:system-ui,sans-serif;max-width:640px;margin:40px auto;padding:0 16px;background:#f6f1e7;color:#2b2118}
h1{font-size:1.4em}input,button,textarea{font:inherit;padding:8px;border-radius:6px;border:1px solid #b49a77}
input{width:100%;box-sizing:border-box}button{background:#7a3b1d;color:#fff;border:none;cursor:pointer;margin-top:8px}
textarea{width:100%;box-sizing:border-box;height:130px;word-break:break-all;font-family:monospace;font-size:12px}
.msg{color:#8a1c0c}.note{color:#6b5a45;font-size:.9em}</style></head><body>${inner}</body></html>`;
}

function indexPage(env) {
  const list = products(env).map((p) => `<li><a href="/${esc(p.id)}/claim">${esc(p.name)}</a> - membership ${esc(tierText(p))}</li>`).join("");
  return layout("Supporter keys", `<h1>Supporter keys</h1><p>Get the key of your membership:</p><ul>${list}</ul>
${env.KOFI_URL ? `<p class="note">Not a member yet? <a href="${esc(env.KOFI_URL)}">${esc(env.KOFI_URL)}</a></p>` : ""}`);
}

function claimPage(env, p, msg) {
  return layout(`${p.name} - Supporter key`, `<h1>${esc(p.name)} - Supporter key</h1>
<p>Enter the e-mail of your Ko-fi membership ${esc(tierText(p))} to get your key.</p>
<form method="post"><input type="email" name="email" required placeholder="you@example.com"><button>Get my key</button></form>
${msg ? `<p class="msg">${esc(msg)}</p>` : ""}
${env.KOFI_URL ? `<p class="note">Not a member yet? <a href="${esc(env.KOFI_URL)}">${esc(env.KOFI_URL)}</a> (membership ${esc(tierText(p))}; a one-off donation gets no key)</p>` : ""}`);
}

function keyPage(env, p, k, share) {
  const warn = share?.warn
    ? `<p class="msg">This key was used from ${share.ips} different networks in the last ${num(env.SHARE_DAYS, 30)} days. A key is for one supporter: ` +
      `do not share it. A VPN or a mobile network can count as several networks. Above ${num(env.SHARE_BLOCK_IPS, 10)} the key is not renewed any more.</p>`
    : "";
  return layout(`${p.name} - Supporter key`, `<h1>${esc(p.name)} - Supporter key</h1>${warn}
<p>Thank you, ${esc(k.name)}! Your key (until ${esc(until(k))}):</p>
<textarea id="k" readonly>${esc(k.key)}</textarea>
<button onclick="navigator.clipboard.writeText(document.getElementById('k').value);this.textContent='Copied'">Copy</button>
<p class="note">In the game: title screen, button "${esc(p.name)}: enter key", paste the key, Save, restart the game.</p>`);
}
