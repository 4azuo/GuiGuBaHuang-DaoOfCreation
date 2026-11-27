// Test of the Worker on this machine (Node 18+, no Cloudflare): two products with their own key pairs, an in-memory KV.
//   node license-worker/scripts/test-worker.mjs
// Checks: only a membership gets a key (a donation / shop order none), the key of the product of its tier only, /claim and
// /renew of a product give only its keys (not another product's, not an older donation key), the addresses without a
// product (Dao of Creation 1.0.00) still work, renewal, keys made by the author, revocation per product.
import worker from "../src/worker.js";
import { readKey } from "../src/license.mjs";

const jwk = async () => {
  const k = await crypto.subtle.generateKey({ name: "RSASSA-PKCS1-v1_5", modulusLength: 2048, publicExponent: new Uint8Array([1, 0, 1]), hash: "SHA-256" }, true, ["sign", "verify"]);
  return JSON.stringify(await crypto.subtle.exportKey("jwk", k.privateKey));
};

const store = new Map();
const KEYS = {
  get: async (k) => (store.has(k) ? store.get(k) : null),
  put: async (k, v) => void store.set(k, v),
  delete: async (k) => void store.delete(k),
};
const env = {
  KEYS,
  KOFI_URL: "https://ko-fi.com/test",
  KOFI_VERIFICATION_TOKEN: "tok",
  ADMIN_TOKEN: "admin",
  LICENSE_PRIVATE_JWK: await jwk(),
  LICENSE_PRIVATE_JWK_OTHER: await jwk(),
  DEFAULT_PRODUCT: "doc",
  SHARE_DAYS: "30", SHARE_WARN_IPS: "6", SHARE_BLOCK_IPS: "12",
  PRODUCTS: JSON.stringify({
    doc: { mod: "rLvJjS", name: "Dao of Creation", tiers: ["ToL-DOC"], days: 60, jwk: "LICENSE_PRIVATE_JWK", kv: "" },
    other: { mod: "OtHeR1", name: "Other Mod", tiers: ["ToL-OTHER", "All Mods"], days: 60, jwk: "LICENSE_PRIVATE_JWK_OTHER" },
  }),
};

let failed = 0, n = 0;
const check = (ok, what) => { n++; if (!ok) failed++; console.log(`${ok ? "OK  " : "FAIL"} ${what}`); };
const call = (path, init = {}) => worker.fetch(new Request(`https://w.test${path}`, { ...init, headers: { "CF-Connecting-IP": "1.2.3.4", ...(init.headers || {}) } }), env);
let msg = 0;
const kofi = (o) => {
  const f = new FormData();
  f.set("data", JSON.stringify({ verification_token: "tok", message_id: `m${++msg}`, kofi_transaction_id: `t${msg}`, from_name: "Jo", amount: "5.00", currency: "USD", ...o }));
  return call("/kofi", { method: "POST", body: f });
};
const claim = async (path, email) => {
  const f = new FormData();
  f.set("email", email);
  const t = await (await call(path, { method: "POST", body: f })).text();
  const m = t.match(/<textarea id="k" readonly>([^<]+)<\/textarea>/);
  return m ? m[1] : null;
};
const renew = async (path, key, renew = true) => {
  const r = await call(path, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ key, renew }) });
  return { status: r.status, body: r.status === 200 ? await r.json() : null };
};

// a one-off donation and a shop order: no key
await kofi({ type: "Donation", email: "don@x.com", amount: "50.00" });
await kofi({ type: "Shop Order", email: "don@x.com" });
check((await claim("/doc/claim", "don@x.com")) === null, "a donation and a shop order get no key");

// an older donation key kept before this rule (KV of Dao of Creation): not given any more
{
  const sha = [...new Uint8Array(await crypto.subtle.digest("SHA-256", new TextEncoder().encode("old@x.com")))].map((b) => b.toString(16).padStart(2, "0")).join("");
  store.set(`mail:${sha}`, JSON.stringify([{ key: "x.y", exp: Math.floor(Date.now() / 1000) + 9999, name: "Old", tier: "Donation" }]));
  check((await claim("/doc/claim", "old@x.com")) === null, "an older donation key is not given by /claim");
}

// a membership of Dao of Creation: its key, not the other product's
await kofi({ type: "Subscription", email: "doc@x.com", tier_name: "ToL-DOC" });
const docKey = await claim("/doc/claim", "doc@x.com");
check(!!docKey && readKey(docKey).m === "rLvJjS" && readKey(docKey).t === "ToL-DOC", "membership ToL-DOC: a key of Dao of Creation on /doc/claim");
check((await claim("/other/claim", "doc@x.com")) === null, "membership ToL-DOC: no key on /other/claim");
check((await claim("/claim", "doc@x.com")) === docKey, "/claim without a product = Dao of Creation (mods 1.0.00)");
check([...store.keys()].some((k) => k.startsWith("mail:")) && ![...store.keys()].some((k) => k.startsWith("doc:")), "Dao of Creation keeps its KV entries without a prefix");

// a membership of the other product: its key only, signed by its own key pair
await kofi({ type: "Subscription", email: "oth@x.com", tier_name: "ToL-OTHER" });
const otherKey = await claim("/other/claim", "oth@x.com");
check(!!otherKey && readKey(otherKey).m === "OtHeR1", "membership ToL-OTHER: a key of Other Mod on /other/claim");
check((await claim("/doc/claim", "oth@x.com")) === null, "membership ToL-OTHER: no key on /doc/claim");
check([...store.keys()].some((k) => k.startsWith("other:mail:")), "Other Mod: its KV entries under other:");
check((await renew("/doc/renew", otherKey)).status === 403, "/doc/renew refuses a key of Other Mod");
check((await renew("/other/renew", docKey)).status === 403, "/other/renew refuses a key of Dao of Creation");

// a tier of no product: no key
await kofi({ type: "Subscription", email: "none@x.com", tier_name: "Coffee Club" });
check((await claim("/doc/claim", "none@x.com")) === null && (await claim("/other/claim", "none@x.com")) === null, "a tier of no product: no key");

// a tier of several products would give each its key: "All Mods" is a tier of Other Mod only here
await kofi({ type: "Subscription", email: "all@x.com", tier_name: "all mods" });
check(!!(await claim("/other/claim", "all@x.com")) && (await claim("/doc/claim", "all@x.com")) === null, "tiers are matched without case, per product");

// renewal: the next monthly payment gives a key that ends later
{
  const first = await renew("/doc/renew", docKey);
  check(first.status === 200 && first.body.key === null, "renew: no newer payment, no new key");
  await new Promise((r) => setTimeout(r, 1100));
  await kofi({ type: "Subscription", email: "doc@x.com", tier_name: "ToL-DOC" });
  const next = await renew("/renew", docKey);
  check(next.status === 200 && !!next.body.key && readKey(next.body.key).exp > readKey(docKey).exp, "renew (address without a product): the key of the next payment");
  check(typeof next.body.ips === "number" && next.body.warn === false, "renew: share detection fields");
}

// a key made by the author: given by /claim of its product
{
  const r = await call("/other/issue", { method: "POST", headers: { Authorization: "Bearer admin" }, body: JSON.stringify({ name: "Friend", email: "gift@x.com", days: 0 }) });
  const j = await r.json();
  check(r.status === 200 && j.product === "other" && readKey(j.key).m === "OtHeR1", "/other/issue: a key of Other Mod");
  check((await claim("/other/claim", "gift@x.com")) === j.key, "a key made by the author is given by /claim of its product");
  check((await call("/doc/issue", { method: "POST", body: "{}" })).status === 401, "/issue needs the admin token");
}

// revocation: per product
{
  await call("/doc/revoke", { method: "POST", headers: { Authorization: "Bearer admin" }, body: JSON.stringify({ email: "doc@x.com", reason: "test" }) });
  check((await claim("/doc/claim", "doc@x.com")) === null, "revoked on /doc: no key on /doc/claim");
  const r = await renew("/doc/renew", docKey);
  check(r.body?.revoked === true, "revoked on /doc: /doc/renew answers revoked");
  await call("/doc/revoke", { method: "POST", headers: { Authorization: "Bearer admin" }, body: JSON.stringify({ email: "doc@x.com", undo: true }) });
  check(!!(await claim("/doc/claim", "doc@x.com")), "revocation undone");
}

// pages
check((await call("/nope/claim")).status === 404, "an unknown product: 404");
check((await (await call("/")).text()).includes("/other/claim"), "the index lists the products");
check((await call("/kofi", { method: "POST", body: (() => { const f = new FormData(); f.set("data", JSON.stringify({ verification_token: "bad" })); return f; })() })).status === 401, "/kofi checks the verification token");

console.log(`\n${n - failed}/${n} passed`);
process.exit(failed ? 1 : 0);
