# license-worker - supporter keys of the mods of Fouru

A Cloudflare Worker (free plan, `doc-license`) that signs the keys of the licensed mods / software for their Ko-fi
**members**: one Worker, one Ko-fi webhook, several products, each with its own key pair, its own membership tiers and its
own addresses. ModLib checks the keys (`LicenseHelper`, its key format and renewal call: [ModLib guide/07-Build-Deploy](../GuiGuBaHuang-ModLib/docs/guide/07-Build-Deploy.md#licensed-mods-supporter-keys)).
Operation guide (Vietnamese): [docs/DaoOfCreation/06-Supporter-Keys.md](../docs/DaoOfCreation/06-Supporter-Keys.md).

```
Ko-fi membership payment ──webhook──► /kofi ── a key of each product of its tier (private key of the product: secret) ──► KV
       (one-off donation, shop order: no key)                                                  └─► Discord message to the author (optional)
Member ──► /<product>/claim (e-mail of the Ko-fi payment) ──► the key of that product ──► game: "<mod>: enter key", Save, restart
Game: 7 days before the end of the key ──► /<product>/renew ──► the newest key of the same e-mail for that product (a newer payment)
Game: ModLib checks the signature with the public key of the mod (LICENSE_PUBLIC_KEY), offline
```

| File | |
|---|---|
| `src/license.mjs` | key format, signing (Web Crypto: Worker and Node) |
| `src/worker.js` | `POST /kofi` (webhook), `GET/POST /<product>/claim` (claim page), `POST /<product>/renew` (renewal by the mod), `POST /<product>/issue`, `/<product>/revoke` (author), `GET /` (the products) |
| `scripts/generate-keys.mjs` | key pair of a product (once) |
| `scripts/sign-key.mjs` | a key made on this machine (gift, test) |
| `scripts/test-worker.mjs` | test of the Worker on this machine (two products, in-memory KV): `node license-worker/scripts/test-worker.mjs` |
| `wrangler.toml` | the Worker: name, `PRODUCTS`, share detection, KV, rate limits |

Requirements: Node 18+ (`npx wrangler` downloads Wrangler), a Cloudflare account, a Ko-fi page.

## Products

`PRODUCTS` of `wrangler.toml` (JSON): id -> `{mod, name, tiers, days, jwk, kv}`

| Field | |
|---|---|
| id | in the addresses: `/<id>/claim`, `/<id>/renew`, `/<id>/issue`, `/<id>/revoke` |
| `mod` | the mod id written in its keys (payload `m`): the mod checks it, `/renew` and `/revoke` refuse a key of another mod |
| `name` | on the pages and in the Discord messages |
| `tiers` | the Ko-fi membership tiers that get its key (no case). A tier in the `tiers` of several products (an "All mods" tier) gets a key of each |
| `days` | days of the key of each monthly payment (60: longer than a month, the next payment comes before the end) |
| `jwk` | the secret holding its private JWK (one key pair per product) |
| `kv` | prefix of its KV entries; `""` for Dao of Creation (its entries from before the products), `<id>:` when left out |

Rules:
- Only a **membership** (Ko-fi type `Subscription`) gets a key; a one-off donation or a shop order gets none (the author is
  told on Discord). A tier of no product gets none.
- `/<id>/claim` and `/<id>/renew` give only the keys of that product: kept under its prefix, of one of its tiers, or made by the
  author (`/<id>/issue`, kept with `admin: true`). A key of another tier or an older one-off donation key kept in KV is not
  given nor used to renew (a key already copied by a player still works until its end).
- `DEFAULT_PRODUCT` (`doc`): `/claim`, `/renew`, `/issue`, `/revoke` without a product are the ones of Dao of Creation
  (the addresses of its 1.0.00 builds).

A new product: its key pair (`scripts/generate-keys.mjs`), its secret, an entry in `PRODUCTS`, its tier on Ko-fi, then in
the mod `LICENSE_URL = https://<worker>/<id>/claim`, `LICENSE_RENEW_URL = https://<worker>/<id>/renew`.

## 1. Key pair (Dao of Creation: done, `LICENSE_PUBLIC_KEY` of `ModMain.cs`)

```
node license-worker/scripts/generate-keys.mjs <safe folder>/<id>-license-private.jwk.json
```

- the printed public key -> the mod: `public const string LICENSE_PUBLIC_KEY = "...";` (+ `LICENSE_NAME`, `LICENSE_URL`)
- the private JWK -> the secret named by `jwk` of the product, and a backup outside git (lost = every key of the product must be
  made again with a new pair and a new build of the mod; leaked = anyone can make its keys: new pair, new build)

## 2. Worker

From the root of the repository:

```
npx wrangler login
npx wrangler kv namespace create KEYS -c license-worker/wrangler.toml       # its id -> [[kv_namespaces]] id
npx wrangler secret put LICENSE_PRIVATE_JWK -c license-worker/wrangler.toml  # private JWK of Dao of Creation (jwk of "doc")
npx wrangler secret put KOFI_VERIFICATION_TOKEN -c license-worker/wrangler.toml
npx wrangler secret put ADMIN_TOKEN -c license-worker/wrangler.toml          # a long random text, for /issue and /revoke
npx wrangler secret put DISCORD_WEBHOOK_URL -c license-worker/wrangler.toml  # optional: a PRIVATE channel of the author
node license-worker/scripts/test-worker.mjs                                   # the rules, on this machine
npx wrangler deploy -c license-worker/wrangler.toml
```

Vars of `wrangler.toml`: `PRODUCTS`, `DEFAULT_PRODUCT`, `KOFI_URL`, `SHARE_DAYS` / `SHARE_WARN_IPS` / `SHARE_BLOCK_IPS`
(share detection: 30 / 6 / 12).

## 3. Ko-fi

1. Ko-fi webhooks page (`https://ko-fi.com/manage/webhooks`; menu **More** -> **API**): Webhook URL `https://<worker>/kofi`, Update.
2. On the same page, **Advanced** -> copy the **Verification Token** -> secret `KOFI_VERIFICATION_TOKEN`.
3. **Send Test**: the Worker answers 200; the test is a Donation, so Discord says "no key (only a membership gets a key)".
4. Welcome message of each membership tier: "Get your key at https://<worker>/<id>/claim with the e-mail of your payment".

Each Ko-fi message is done once (KV `msg:<message_id>`: Ko-fi sends it again without a 200). Renewal: 7 days before the
end of its key (in the background; at once when it has ended) the mod sends it to `/<id>/renew`; the Worker checks its
signature and its mod, and answers the newest key of the same e-mail for that product when it ends later: it exists only
when Ko-fi sent a newer membership payment. Ko-fi sends no webhook when a membership is cancelled: no new payment = no new
key, the key ends.

## Share detection

Nothing is blocked: `/<id>/claim` and `/<id>/renew` count the networks (IP addresses) each member's key of the product is
used from over `SHARE_DAYS`, kept as HMACs (`ADMIN_TOKEN`): not readable. Above `SHARE_WARN_IPS` the game shows a notice and
the claim page a warning; above `SHARE_BLOCK_IPS` `/renew` gives no new key; Discord tells the author when a member goes
above each. KV: a known network is written at most once a day (the free plan allows about 1000 writes a day).

## Revocation

`POST /<id>/revoke` (Authorization: Bearer `ADMIN_TOKEN`), JSON `{"key": "..."}` or `{"email": "..."}` or `{"id": "<payment id>"}`,
`"reason"` and `"undo": true` optional: KV `<prefix>revoked:<sha256 of the e-mail>` (every key of that e-mail for the
product, the next ones too) or `<prefix>revoked:pay-<id>`. `/claim` gives no key of it; `/renew` answers `{"revoked": true}`:
the game removes the key (ModLib `LicenseHelper.Revoke`). Per product, online only.

## 4. Keys by hand

```
node license-worker/scripts/sign-key.mjs --mod rLvJjS --name "Someone" [--email a@b.c] --days 60 --jwk <file>   # on this machine
curl -X POST https://<worker>/<id>/issue -H "Authorization: Bearer <ADMIN_TOKEN>" -d '{"name":"Someone","email":"a@b.c","days":0}'
```

`/<id>/issue` with an `email` also keeps the key for `/<id>/claim` (and its renewals).

## Limits

- The check runs in the mod's DLL: anyone can remove it (decompiler). It keeps the honest players honest.
- `/claim` gives the key to whoever knows the e-mail of a payment; the e-mail is readable in the key (base64url payload).
- The game clock decides the expiry.
- Logs: `npx wrangler tail -c license-worker/wrangler.toml`.
