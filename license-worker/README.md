# license-worker - supporter keys of Dao of Creation

A Cloudflare Worker (free plan, `doc-license`) that signs the keys of Dao of Creation for its Ko-fi supporters. ModLib
checks them (`LicenseHelper`, its key format and renewal call: [ModLib guide/07-Build-Deploy](../GuiGuBaHuang-ModLib/docs/guide/07-Build-Deploy.md#licensed-mods-supporter-keys));
how keys are issued is up to each mod: this Worker is the one of Dao of Creation.

```
Ko-fi payment ──webhook──► Worker /kofi ── signs a key (private key: secret) ──► KV (by SHA-256 of the e-mail)
                                                                              └─► Discord message to the author (optional)
Supporter ──► Worker /claim (e-mail of the Ko-fi payment) ──► key ──► game: title screen, "<mod>: enter key", Save, restart
Game: 7 days before the end of the key ──► Worker /renew ──► the newest key of the same e-mail (a newer payment: membership still paid)
Game: ModLib checks the signature with the public key of the mod (LICENSE_PUBLIC_KEY), offline
```

| File | |
|---|---|
| `src/license.mjs` | key format, signing (Web Crypto: Worker and Node) |
| `src/worker.js` | `POST /kofi` (webhook), `GET/POST /claim` (claim page), `POST /renew` (renewal by the mod), `POST /issue` (key by the author) |
| `scripts/generate-keys.mjs` | key pair of a mod (once) |
| `scripts/sign-key.mjs` | a key made on this machine (gift, test) |
| `wrangler.toml` | the Worker of Dao of Creation: name, vars (rules of the keys, share detection), KV |

Requirements: Node 18+ (`npx wrangler` downloads Wrangler), a Cloudflare account, a Ko-fi page.

## 1. Key pair (done: `LICENSE_PUBLIC_KEY` of `ModMain.cs`)

```
node license-worker/scripts/generate-keys.mjs <safe folder>/doc-license-private.jwk.json
```

- the printed public key -> the mod: `public const string LICENSE_PUBLIC_KEY = "...";` (+ `LICENSE_NAME`, `LICENSE_URL`)
- the private JWK -> the Worker secret `LICENSE_PRIVATE_JWK`, and a backup outside git (lost = every key must be made
  again with a new pair and a new build of the mod; leaked = anyone can make keys: new pair, new build)

## 2. Worker

From the root of the repository:

```
npx wrangler login
npx wrangler kv namespace create KEYS -c license-worker/wrangler.toml       # its id -> [[kv_namespaces]] id
npx wrangler secret put LICENSE_PRIVATE_JWK -c license-worker/wrangler.toml  # paste the content of the .jwk.json
npx wrangler secret put KOFI_VERIFICATION_TOKEN -c license-worker/wrangler.toml
npx wrangler secret put ADMIN_TOKEN -c license-worker/wrangler.toml          # a long random text, for /issue
npx wrangler secret put DISCORD_WEBHOOK_URL -c license-worker/wrangler.toml  # optional: a PRIVATE channel of the author
npx wrangler deploy -c license-worker/wrangler.toml
```

The address printed (`https://<name>.<account>.workers.dev`) serves `/claim`; set `LICENSE_URL` of the mod to it.

Vars of `wrangler.toml`: `MOD_ID`, `MOD_NAME`, `KOFI_URL`, `SUBSCRIPTION_DAYS` (key of each monthly membership payment,
60: longer than a month, so the next payment comes before the end), `DONATION_DAYS` (one-off donation / shop order, 0 = never expires), `MIN_AMOUNT` (lowest one-off amount, 2),
`TIERS` (membership tiers that get a key, empty = all), `SHARE_DAYS` / `SHARE_WARN_IPS` / `SHARE_BLOCK_IPS` (share detection: 30 / 6 / 12).

## 3. Ko-fi

1. Ko-fi webhooks page (`https://ko-fi.com/manage/webhooks`; menu **More** -> **API**): Webhook URL `https://<worker>/kofi`, Update.
2. On the same page, **Advanced** -> copy the **Verification Token** -> secret `KOFI_VERIFICATION_TOKEN` (deploy again
   is not needed: secrets apply at once).
3. **Send Test** on the same page: the Worker answers 200 (the test has the type "Donation" and a test e-mail; with a
   Discord webhook the author sees it).
4. Thank-you message (Ko-fi **Settings** -> Donation thank-you message, membership tier welcome message): "Get your key at
   https://<worker>/claim with the e-mail of your payment".

Each Ko-fi message is done once (KV `msg:<message_id>`: Ko-fi sends it again without a 200). Membership: a key of
`SUBSCRIPTION_DAYS` at each monthly payment. Renewal (`LICENSE_RENEW_URL` of the mod = `https://<worker>/renew`): 7 days
before the end of its key (in the background; at once when it has ended) the mod sends it to `/renew`; the Worker checks
its signature and answers the newest key of the same e-mail (payload `e`) when it ends later: it exists only when Ko-fi
sent a newer payment, i.e. the membership is still paid. Ko-fi sends no webhook when a membership is cancelled: no new
payment = no new key, the key ends. Keys made before the e-mail was in the payload are not renewed (claim once).

## Share detection

Nothing is blocked: `/claim` and `/renew` (called by the mod at each start, in the background) count the networks (IP
addresses) each supporter's key is used from over `SHARE_DAYS`, kept as HMACs (`ADMIN_TOKEN`): not readable. Above
`SHARE_WARN_IPS` the game shows a small notice ("do not share; a VPN or a mobile network can count several") and the claim
page a warning; above `SHARE_BLOCK_IPS` `/renew` gives no new key (the supporter still gets the key of their next
payment on `/claim`); Discord tells the author when a supporter goes above each. KV: a known network is written at most
once a day (the free plan allows about 1000 writes a day). The texts of the game say 30 days and 10 networks: change them
(ModLib `libtxt999990062` / `063`) with the vars.

## Revocation

`POST /revoke` (Authorization: Bearer `ADMIN_TOKEN`), JSON `{"key": "..."}` or `{"email": "..."}` or `{"id": "<payment id>"}`,
`"reason"` and `"undo": true` optional: KV `revoked:<sha256 of the e-mail>` (every key of that e-mail, the next ones too) or
`revoked:pay-<id>`. `/claim` gives no key of a revoked e-mail; `/renew` answers `{"revoked": true}`: the game removes the key
(ModLib `LicenseHelper.Revoke`, notice `libtxt999990064`); the mod is locked from the next start. Online only.

## 4. Keys by hand

```
node license-worker/scripts/sign-key.mjs --mod rLvJjS --name "Someone" [--email a@b.c] --days 60 --jwk <file>   # on this machine
curl -X POST https://<worker>/issue -H "Authorization: Bearer <ADMIN_TOKEN>" -d '{"name":"Someone","email":"a@b.c","days":0}'
```

`/issue` with an `email` also keeps the key for `/claim`.

## Limits

- The check runs in the mod's DLL: anyone can remove it (decompiler). It keeps the honest players honest.
- `/claim` gives the key to whoever knows the e-mail of a payment; the e-mail is readable in the key (base64url payload).
- The game clock decides the expiry.
- Logs: `npx wrangler tail -c license-worker/wrangler.toml`.
