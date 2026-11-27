# Key ủng hộ: cài đặt Ko-fi, Cloudflare, Discord và vận hành

Dao of Creation là mod dành cho người ủng hộ: chỉ chạy khi có key do tác giả ký. Tài liệu này hướng dẫn cài đặt một lần
(Ko-fi, Cloudflare, Discord), cách phát hành bản mới qua Discord và các việc vận hành thường gặp.

Mã nguồn: `license-worker/` (Cloudflare Worker, `wrangler.toml`, `README.md` kỹ thuật); kiểm tra key trong game: ModLib
`LicenseHelper` (từ 2.3.05) và `Helper/DocLicense.cs` (DOC tự kiểm tra lại bằng public key của nó).

## Toàn cảnh

```
Người ủng hộ trả tiền trên Ko-fi (membership "ToL-DOC" hoặc donate >= 2$)
   │ webhook
   ▼
Cloudflare Worker  doc-license.hiroshi-kaze1994.workers.dev
   ├─ /kofi   ký key 60 ngày (private key = secret), lưu theo email, báo Discord #license-log
   ├─ /claim  trang người ủng hộ nhập email -> nhận key
   └─ /renew  game gọi mỗi lần mở: đếm mạng (phát hiện share), còn <= 7 ngày thì đổi sang key mới nếu đã có thanh toán mới
   │
   ▼
Game: màn hình tiêu đề -> cửa sổ nhập key (QR Ko-fi, "Lấy key", "Ủng hộ") -> dán key -> Lưu -> khởi động lại game
```

Quy tắc hiện tại (`license-worker/wrangler.toml`): membership tier `ToL-DOC` -> key 60 ngày mỗi kỳ thanh toán;
donate một lần từ 3 trở lên -> key 60 ngày; phát hiện share trong 30 ngày: trên 6 mạng cảnh báo, trên 12 mạng không gia
hạn nữa. Đổi quy tắc: xem [Đổi quy tắc](#đổi-quy-tắc).

## 1. Cloudflare (Worker)

Cần: tài khoản Cloudflare (gói Free), Node 18+ trên máy (đã có Node 24). Chạy các lệnh ở thư mục gốc repo.

1. Đăng nhập: `npx wrangler login` (mở trình duyệt, cho phép).
2. KV (đã làm, id trong `wrangler.toml`): `npx wrangler kv namespace create KEYS -c license-worker/wrangler.toml`.
3. Secret (mỗi lệnh hỏi giá trị; secret có hiệu lực ngay, không cần deploy lại):

   | Secret | Giá trị |
   |---|---|
   | `LICENSE_PRIVATE_JWK` | toàn bộ nội dung `C:\Users\PHONG HUYNH\.doc-license\doc-license-private.jwk.json` |
   | `KOFI_VERIFICATION_TOKEN` | Verification Token của Ko-fi (bước Ko-fi 3) |
   | `ADMIN_TOKEN` | một chuỗi ngẫu nhiên dài tự đặt (dùng cho `/issue`, và làm khóa băm IP: đổi nó thì bộ đếm mạng bắt đầu lại) |
   | `DISCORD_WEBHOOK_URL` | webhook của kênh riêng `#license-log` (bước Discord 3) |

   ```
   npx wrangler secret put LICENSE_PRIVATE_JWK -c license-worker/wrangler.toml
   ```
4. Deploy: `npx wrangler deploy -c license-worker/wrangler.toml`. Kết quả liệt kê các biến (`SUBSCRIPTION_DAYS ("60")`,
   `TIERS ("ToL-DOC")`, `SHARE_*`, `CLAIM_LIMITER`...) và địa chỉ `https://doc-license.hiroshi-kaze1994.workers.dev`.
5. Kiểm tra: mở `https://doc-license.hiroshi-kaze1994.workers.dev/claim` (trang "Dao of Creation - Supporter key").
6. Theo dõi: `npx wrangler tail -c license-worker/wrangler.toml` (log trực tiếp). Lỗi 5xx / `10001` khi deploy: xem
   https://www.cloudflarestatus.com trước (sự cố phía Cloudflare), đợi rồi chạy lại; vẫn lỗi `10001` thì
   `npx wrangler logout` rồi `npx wrangler login`.

Giới hạn gói Free: 100.000 request/ngày, KV khoảng 1.000 lượt ghi/ngày (Worker chỉ ghi khi có thanh toán, khi gặp mạng
mới, hoặc mỗi mạng tối đa 1 lần/ngày). Mỗi mạng thử `/claim` tối đa 5 lần/phút, `/renew` 30 lần/phút.

**Private key**: sao lưu file `.jwk.json` ra nơi an toàn (USB, trình quản lý mật khẩu), không để trong repo hay thư mục
đồng bộ công khai. Mất: phải tạo cặp khóa mới, đổi `LICENSE_PUBLIC_KEY` trong `ModMain.cs`, build và phát hành lại, mọi key
cũ hết hiệu lực. Lộ: ai cũng tự tạo được key, xử lý như mất.

## 2. Ko-fi

1. Membership: Ko-fi -> **Memberships** -> tạo (hoặc sửa) tier tên đúng **`ToL-DOC`** (Worker so tên tier,
   không phân biệt hoa thường; đổi tên tier thì đổi `TIERS` trong `wrangler.toml` và deploy lại).
2. Webhook: `https://ko-fi.com/manage/webhooks` (menu **More** -> **API**) -> Webhook URL
   `https://doc-license.hiroshi-kaze1994.workers.dev/kofi` -> **Update**.
3. Cùng trang, mở **Advanced** -> copy **Verification Token** -> secret `KOFI_VERIFICATION_TOKEN` (bước Cloudflare 3).
4. **Send Test**: Discord `#license-log` báo "Ko-fi Donation of Jo Example ... key until ...". Bản test loại
   Subscription không có tên tier nên báo "no key (rules)": đúng như thiết kế.
5. Lời cảm ơn trỏ tới `/claim`: Ko-fi gửi lời cảm ơn cho người vừa ủng hộ (màn hình sau khi thanh toán và email). Đặt nội
   dung có link trang nhận key để họ biết lấy key ở đâu:
   - **Settings** -> **Donations** (Thank you message) và **Memberships** -> tier `ToL-DOC` -> **Welcome
     message** (và nếu có, tin nhắn cho thành viên):

     > Thank you for supporting Dao of Creation! Get your key at https://doc-license.hiroshi-kaze1994.workers.dev/claim
     > with the e-mail of this payment, then download the mod on Discord (#doc-download) and enter the key on the title
     > screen of the game. Each key lasts 60 days; a new one comes every month while your membership is paid and the game renews it by itself.
   - Bài giới thiệu tier trên trang Ko-fi: ghi rõ "Dao of Creation key (60 days, renewed every month)".
6. (Tùy chọn) Ko-fi **Settings** -> **Discord**: kết nối server Discord, gán role (ví dụ `Supporter`) cho tier: người ủng
   hộ có role để vào kênh riêng. Không bắt buộc cho key (key do Worker cấp).

## 3. Discord

Server: `discord.gg/XKaP3EYfw` (Fouru Community).

1. Kênh (gợi ý):

   | Kênh | Ai xem | Dùng cho |
   |---|---|---|
   | `#doc-announcements` | mọi người | tin bản mới |
   | `#doc-download` | mọi người, chỉ tác giả đăng | file zip của mod + hướng dẫn cài (mod cần key nên để công khai cũng được) |
   | `#doc-discussion`, `#doc-bug-reports` | mọi người | đã có |
   | `#license-log` | **chỉ tác giả** | thông báo của Worker: thanh toán, key, gia hạn, cảnh báo share (có chứa key) |
   | `#supporters` (tùy chọn) | role Supporter (Ko-fi) | trò chuyện riêng |
2. `#license-log` phải là kênh riêng: Edit Channel -> Permissions -> `@everyone` tắt View Channel.
3. Webhook: Edit Channel `#license-log` -> **Integrations** -> **Webhooks** -> **New Webhook** -> **Copy Webhook URL** ->
   secret `DISCORD_WEBHOOK_URL`.

## 4. Phát hành bản mới trên Discord

1. ModLib trước (khi DOC cần ModLib mới): build, commit DLL, release, upload Workshop ModLib (`3385996759`).
2. DOC: tăng `DAO_OF_CREATION_VERSION` (`Const/ModConst.cs`), cập nhật `ModAssets/doc_description.bbcode` (dòng đầu có
   phiên bản), build (`3844723387/scripts/build-project.ps1`), autotest.
3. Đóng gói: `powershell -NoProfile -ExecutionPolicy Bypass -File GuiGuBaHuang-ModLib/scripts/release/package-release.ps1`
   -> `dist/DaoOfCreation-<version>.zip` (thư mục `debug/Mod_rLvJjS`); hoặc tag release (CI chỉ tạo zip, để ở Artifacts
   của lần chạy trong Actions: không upload lên đâu cả).
4. Đăng zip vào `#doc-download` kèm hướng dẫn cài (mẫu dưới), báo ở `#doc-announcements`.
5. Không upload DOC lên Steam Workshop (`PRIVATE_MOD = true` chặn nút upload trong trình chỉnh sửa mod của game). Item
   Workshop cũ `3844723387`: chuyển Hidden/Private trên trang Workshop.

Mẫu bài đăng `#doc-download`:

> **Dao of Creation <version>** (supporter mod: needs a key)
> 1. Subscribe Fouru's ModLib on the Steam Workshop (v2.3.05+) and move it to the TOP of your mod list.
> 2. Close the game, extract the zip and copy the `Mod_rLvJjS` folder into the `ModExportData` folder of the game (the
>    folder of `guigubahuang.exe`). Update: delete the old `Mod_rLvJjS` first. Unsubscribe the old Workshop item if you had it.
> 3. Get a key: support on Ko-fi (ko-fi.com/fouru): membership "ToL-DOC" (a key for 60 days, a new one every month)
>    or a one-off donation of $2+ (a key for 60 days), then
>    https://doc-license.hiroshi-kaze1994.workers.dev/claim with the e-mail of your payment.
> 4. Start the game: the key window opens on the title screen, paste the key, Save, restart the game.

## 5. Vận hành

- **Tặng key / người ủng hộ không có email** (Discord báo "NO e-mail: send the key yourself"):
  `node license-worker/scripts/sign-key.mjs --mod rLvJjS --name "Tên" --email "email" --days 60 --jwk "C:\Users\PHONG HUYNH\.doc-license\doc-license-private.jwk.json"`
  rồi gửi key qua Discord (tin nhắn riêng). Có email: key tự gia hạn được nếu sau này họ thanh toán bằng email đó.
- **Thu hồi key** (lộ key, hoàn tiền, chargeback): gửi key (copy từ `#license-log`), email hoặc mã thanh toán:
  ```
  curl -X POST https://doc-license.hiroshi-kaze1994.workers.dev/revoke -H "Authorization: Bearer <ADMIN_TOKEN>" -H "Content-Type: application/json" -d "{\"key\":\"<key>\",\"reason\":\"refund\"}"
  ```
  Thay `"key"` bằng `"email":"a@b.c"` hoặc `"id":"<mã thanh toán>"`. Key có email: thu hồi mọi key của email đó (kể cả
  key tháng sau). Lần mở game kế tiếp có mạng, game xóa key và báo "key đã bị thu hồi"; từ lần mở sau đó mod bị khóa.
  `/claim` không đưa key của email đó nữa. Hủy thu hồi: thêm `"undo":true`. Discord báo mỗi lần thu hồi và mỗi lần key
  bị thu hồi còn được dùng.
- **Cảnh báo share** (`#license-log`: "Share check ... above 6" / "above 12"): xem người đó có dùng VPN / mạng di động
  không; trên 12 mạng thì key không tự gia hạn, họ vẫn lấy được key của lần thanh toán sau ở `/claim`. Bộ đếm là 30 ngày
  trượt: tự giảm khi các mạng cũ quá 30 ngày.
- **Key dev** (máy tác giả): `C:\Users\PHONG HUYNH\.doc-license\dev-key-1y.txt`, đang dùng trong
  `...\LocalLow\guigugame\guigubahuang\mod\rLvJjS\globals\license.key`, hết hạn 2027-11-27. Hết hạn: ký lại bằng lệnh tặng
  key với `--name "Author (dev)" --days 365`. Không chia sẻ, không commit.
- **Kiểm tra key trong game**: log ModLib `...\mod\flQrxq\debug-<ngày>.log`: `License: rLvJjS: Valid (...)`,
  `DaoOfCreation-License: valid key`, `License: rLvJjS check: ...` (gia hạn / số mạng).

## Đổi quy tắc

Sửa `license-worker/wrangler.toml` rồi deploy. Text trong game cần sửa theo:

| Đổi | Sửa thêm |
|---|---|
| `TIERS`, `MIN_AMOUNT`, `SUBSCRIPTION_DAYS`, `DONATION_DAYS` | `doc_ui_license_info` (`3844723387/ModProject/ModConf/ui_localText.json` + `vi/`), mục "Supporter key" của `ModAssets/doc_description.bbcode`, lời cảm ơn Ko-fi, bài đăng Discord |
| `SHARE_DAYS`, `SHARE_BLOCK_IPS` | không: thông báo trong game lấy số từ Worker |
| `SHARE_WARN_IPS` | không |

Key đã cấp giữ hạn cũ; quy tắc mới áp dụng cho các thanh toán sau khi deploy.

## Giới hạn

- Key được ký RSA-2048 (không giả được). DOC tự kiểm tra lại key bằng public key của nó (`Helper/DocLicense.cs`): một
  ModLib build lại để luôn nói "có key" không đủ; nhưng ai sửa được DLL của DOC thì bỏ được phần kiểm tra.
- Đồng hồ: hạn key tính theo thời điểm lớn nhất từng thấy (đồng hồ máy, giờ của Cloudflare trong câu trả lời `/renew`,
  ngày cấp key), lưu ở `license.time` cạnh `license.key`: chỉnh lùi giờ không làm key hết hạn sống lại. Xóa file đó và
  chặn mạng thì vẫn lùi được về ngày cấp key (tối đa 60 ngày).
- Thu hồi chỉ có tác dụng khi game có mạng (game hỏi `/renew` mỗi lần mở).
- `/claim` đưa key cho ai biết email thanh toán (tối đa 5 lần thử/phút mỗi mạng).
- Ko-fi không báo khi hủy membership: không có thanh toán mới thì không có key mới, key cũ tự hết hạn.
