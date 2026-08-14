# Verifix API — Postman

## Import qilish

1. Postman oching → **Import**
2. Ikkita faylni tanlang:
   - `Verifix.API.postman_collection.json`
   - `Verifix.Local.postman_environment.json`
3. Yuqoridan **Verifix Local** environment ni tanlang

## Birinchi test

1. API ishga tushiring: `dotnet run` (`src/Verifix.API`)
2. Environment da `email` va `password` ni tekshiring
3. **00 — Setup → Login** bosing → `token` avtomatik saqlanadi
4. Qolgan so'rovlarni ketma-ket bajaring

## Face API tartibi

1. **09 — Face API → Generate New Embedding** (Send)
2. **Face Enroll** (Send)
3. **Face Verify** (Send) — `isMatch: true` kutiladi

## Telegram

Environment da to'ldiring:
- `telegramBotToken`
- `telegramChatId`

Keyin **10 — Telegram → Upsert Telegram Settings** → **Send Test Notification**

## Phase 4 — AI va Compliance

Environment da `scanFrom` / `scanTo` ni tekshiring (default: `2026-07-01` — `2026-07-31`).

**AI Insights:** **11 — AI Insights** → Scan → Burnout → Acknowledge  
**Compliance:** **12 — Compliance** → Audit → Summary → Resolve

## Phase 5 — Platform va Background Jobs

1. **13 — Platform → Platform Status** — Redis, rate limit, jobs holati
2. **14 — Background Jobs → Enqueue AI Scan Job** — `jobId` saqlanadi
3. 30 soniya kuting (processor ishlashi uchun)
4. **Get Job by ID** — `status: Completed` kutiladi
5. **Get Job Schedules** — cron jadval

**Job turlari:** `AiScan`, `PayrollCalculate`, `ComplianceAudit`

> Redis ixtiyoriy. `appsettings.json` da `Cache:RedisConnectionString` bo'sh bo'lsa in-memory cache ishlatiladi.
