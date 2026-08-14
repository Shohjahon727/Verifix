# Verifix API — Test Qo'llanmasi (Phase 1–5)

> **Versiya:** 1.3 | **Sana:** 2026-07-11  
> **Maqsad:** Barcha API modullarini ketma-ket test qilish

---

## Mundarija

1. [Boshlash](#1-boshlash)
2. [Umumiy qoidalar](#2-umumiy-qoidalar)
3. [Test ketma-ketligi (tezkor)](#3-test-ketma-ketligi-tezkor)
4. [Phase 1 — Auth & Company](#4-phase-1--auth--company)
5. [Phase 1 — Employees](#5-phase-1--employees)
6. [Phase 1 — Work Zones](#6-phase-1--work-zones)
7. [Phase 1 — Attendance](#7-phase-1--attendance)
8. [Phase 2 — Shifts](#8-phase-2--shifts)
9. [Phase 2 — Leave](#9-phase-2--leave)
10. [Phase 3 — Reports](#10-phase-3--reports)
11. [Phase 3 — Payroll](#11-phase-3--payroll)
12. [Phase 3 — Face API](#12-phase-3--face-api)
13. [Phase 3 — Telegram](#13-phase-3--telegram)
14. [Phase 4 — AI Insights](#14-phase-4--ai-insights)
15. [Phase 4 — Compliance](#15-phase-4--compliance)
16. [Phase 5 — Platform & Jobs](#16-phase-5--platform--jobs)
17. [Xatoliklar va tekshiruv](#17-xatoliklar-va-tekshiruv)
18. [Test checklist](#18-test-checklist)

---

## 1. Boshlash

### 1.1 Talablar

| Narsa | Holat |
|-------|-------|
| PostgreSQL ishlayapti | `localhost:5432` |
| Database | `VerifixDb` |
| .NET 8 SDK | o'rnatilgan |
| API | `http://localhost:5080` |

### 1.2 API ni ishga tushirish

```powershell
cd f:\Verifix_API\src\Verifix.API
dotnet run
```

Muvaffaqiyatli bo'lsa:
- Swagger: http://localhost:5080/swagger
- Health: http://localhost:5080/health

### 1.3 Test usullari (3 ta variant)

| Usul | Qayerda |
|------|---------|
| **Swagger UI** | http://localhost:5080/swagger — eng oson |
| **HTTP fayl** | `src/Verifix.API/Verifix.API.http` — VS/Cursor ichida |
| **curl / Postman** | Quyidagi misollar yoki `docs/postman/` collection |

### 1.4 Swagger da token qo'yish

1. `POST /api/v1/auth/login` yoki `register` bajaring
2. Javobdan `data.accessToken` ni nusxalang
3. Swagger yuqorisidagi **Authorize** tugmasini bosing
4. Qiymat: `Bearer {token}` — masalan: `Bearer eyJhbGciOiJIUzI1NiIs...`
5. **Authorize** → endi barcha himoyalangan endpointlar ishlaydi

---

## 2. Umumiy qoidalar

### 2.1 Javob formati

Barcha endpointlar bir xil formatda javob qaytaradi:

```json
{
  "success": true,
  "message": "Login successful.",
  "data": { },
  "errors": null
}
```

| Maydon | Ma'nosi |
|--------|---------|
| `success` | `true` = muvaffaqiyat, `false` = xato |
| `message` | Qisqa xabar |
| `data` | Asosiy ma'lumot |
| `errors` | Validatsiya xatolari ro'yxati |

### 2.2 Autentifikatsiya

| Endpoint guruhi | Token kerakmi? |
|-----------------|----------------|
| `POST /auth/register` | Yo'q |
| `POST /auth/login` | Yo'q |
| Barcha qolganlari | **Ha** |

Header:
```
Authorization: Bearer {accessToken}
```

### 2.3 Muhim: ID larni saqlang

Test davomida quyidagi ID larni yozib boring (keyingi so'rovlar uchun):

| O'zgaruvchi | Qayerdan olinadi |
|-------------|------------------|
| `TOKEN` | login/register javobidagi `data.accessToken` |
| `COMPANY_ID` | `data.companies[0].companyId` |
| `EMPLOYEE_ID` | employee yaratgandan `data.id` |
| `WORKZONE_ID` | work zone yaratgandan `data.id` |
| `SHIFT_ID` | shift yaratgandan `data.id` |
| `LEAVE_REQUEST_ID` | leave so'rovidan `data.id` |
| `PAYROLL_ID` | payroll hisoblagandan `data.id` |
| `INSIGHT_ID` | AI scan yoki insights ro'yxatidan `data.highlights[0].id` |
| `VIOLATION_ID` | compliance audit yoki violations ro'yxatidan `data.highlights[0].id` |
| `JOB_ID` | job enqueue yoki jobs ro'yxatidan `data.id` |

### 2.4 Parol qoidalari (register)

- Kamida **8 belgi**
- Kamida **1 raqam**
- Kamida **1 kichik** va **1 katta** harf

Misol: `Admin123!`

---

## 3. Test ketma-ketligi (tezkor)

### Phase 1–2 (asos)

```
[0] Health check
[1] Register  → TOKEN
[2] Create employee  → EMPLOYEE_ID
[3] Create work zone  → WORKZONE_ID
[4] Attendance check-in / check-out
[5] Create shift, leave balance, leave approve
```

### Phase 3 (yangi)

```
[13] Employee ga maosh belgilash (payType, baseSalary)
[14] Dashboard hisobot
[15] Kunlik davomat hisoboti
[16] Payroll hisoblash  → PAYROLL_ID
[17] Payroll tasdiqlash
[18] Face enroll + verify
[19] Telegram sozlash + test xabar
```

### Phase 4 (yangi)

```
[20] AI Scan  → INSIGHT_ID
[21] Burnout risk ro'yxati
[22] AI Insight acknowledge
[23] Compliance Audit  → VIOLATION_ID
[24] Compliance Summary
[25] Violation resolve
```

### Phase 5 (yangi)

```
[26] Platform Status (Redis, rate limit, jobs)
[27] Enqueue Background Job  → JOB_ID
[28] Get Job by ID (status: Pending → Running → Completed)
[29] Job Schedules ko'rish
```

> **Phase 5** uchun Redis ixtiyoriy — bo'lmasa in-memory cache ishlatiladi. Background job processor API ishga tushganda avtomatik yoqiladi.

> **Eslatma:** Phase 3–4 uchun avval `TOKEN`, `EMPLOYEE_ID` va attendance yozuvlari bo'lishi kerak. Scan/audit faqat **Manager** token bilan ishlaydi.

---

## 4. Phase 1 — Auth & Company

### 4.1 Health Check

**So'rov:**
```http
GET http://localhost:5080/health
```

**Kutilgan:** `200 OK` (PostgreSQL ulangan bo'lsa `Healthy`)

---

### 4.2 Register (birinchi marta)

Yangi kompaniya + Owner foydalanuvchi yaratadi.

**So'rov:**
```http
POST http://localhost:5080/api/v1/auth/register
Content-Type: application/json

{
  "email": "admin@test.uz",
  "password": "Admin123!",
  "firstName": "Test",
  "lastName": "Admin",
  "companyName": "Test Company",
  "phone": "+998901234567"
}
```

**curl:**
```bash
curl -X POST http://localhost:5080/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"admin@test.uz\",\"password\":\"Admin123!\",\"firstName\":\"Test\",\"lastName\":\"Admin\",\"companyName\":\"Test Company\",\"phone\":\"+998901234567\"}"
```

**Kutilgan javob (200):**
```json
{
  "success": true,
  "message": "Registration successful.",
  "data": {
    "accessToken": "eyJ...",
    "expiresAt": "2026-07-11T12:00:00Z",
    "userId": "...",
    "email": "admin@test.uz",
    "fullName": "Test Admin",
    "companies": [
      {
        "companyId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
        "companyName": "Test Company",
        "role": "Owner"
      }
    ]
  }
}
```

**Saqlang:** `accessToken` → `TOKEN`, `companies[0].companyId` → `COMPANY_ID`

> **Eslatma:** Agar bu email allaqachon mavjud bo'lsa `409 Conflict` qaytadi — `login` ishlating.

---

### 4.3 Login

**So'rov:**
```http
POST http://localhost:5080/api/v1/auth/login
Content-Type: application/json

{
  "email": "admin@test.uz",
  "password": "Admin123!"
}
```

**Kutilgan:** `200 OK`, `data.accessToken` mavjud

---

### 4.4 Switch Company

Faqat bir nechta kompaniyangiz bo'lsa kerak. Hozircha 1 ta bo'lsa ixtiyoriy.

**So'rov:**
```http
POST http://localhost:5080/api/v1/auth/switch-company
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "companyId": "{COMPANY_ID}"
}
```

**Kutilgan:** Yangi `accessToken` — eski token o'rniga yangisini ishlating.

---

### 4.5 Get Current Company

**So'rov:**
```http
GET http://localhost:5080/api/v1/companies/current
Authorization: Bearer {TOKEN}
```

**Kutilgan (200):**
```json
{
  "success": true,
  "data": {
    "id": "...",
    "name": "Test Company",
    "slug": "test-company-abc123",
    "subscriptionTier": "Free",
    "isActive": true
  }
}
```

---

### 4.6 Update Current Company

**So'rov:**
```http
PUT http://localhost:5080/api/v1/companies/current
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "name": "Test Company MChJ",
  "taxId": "123456789",
  "address": "Toshkent, Chilonzor",
  "phone": "+998901234567",
  "email": "info@test.uz"
}
```

**Kutilgan:** `200 OK`, yangilangan kompaniya `data` da

---

## 5. Phase 1 — Employees

### 5.1 Create Employee

**So'rov:**
```http
POST http://localhost:5080/api/v1/employees
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeCode": "EMP-001",
  "firstName": "Ali",
  "lastName": "Valiyev",
  "email": "ali@test.uz",
  "phone": "+998901112233",
  "position": "Dasturchi",
  "department": "IT",
  "hiredAt": "2026-07-11T11:00:00+05:00"
}
```

**Kutilgan (201):** `data.id` → `EMPLOYEE_ID` saqlang

**Xato holatlar:**
| Kod | Sabab |
|-----|-------|
| 401 | Token yo'q yoki noto'g'ri |
| 409 | `EMP-001` kod allaqachon mavjud |

---

### 5.2 Get All Employees

**So'rov:**
```http
GET http://localhost:5080/api/v1/employees?page=1&pageSize=20&search=ali
Authorization: Bearer {TOKEN}
```

**Kutilgan (200):**
```json
{
  "success": true,
  "data": {
    "items": [ ... ],
    "page": 1,
    "pageSize": 20,
    "totalCount": 1,
    "totalPages": 1,
    "hasNext": false,
    "hasPrevious": false
  }
}
```

---

### 5.3 Get Employee by ID

```http
GET http://localhost:5080/api/v1/employees/{EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
```

---

### 5.4 Update Employee

```http
PUT http://localhost:5080/api/v1/employees/{EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "firstName": "Ali",
  "lastName": "Valiyev",
  "email": "ali.valiyev@test.uz",
  "phone": "+998901112233",
  "position": "Senior Dasturchi",
  "department": "IT",
  "status": "Active",
  "payType": "Fixed",
  "baseSalary": 5000000,
  "hourlyRate": null,
  "hiredAt": "2026-01-15T00:00:00Z"
}
```

**Status:** `Active`, `Inactive`, `Terminated`  
**PayType:** `Fixed`, `Hourly` — `Hourly` bo'lsa `hourlyRate` majburiy

---

### 5.5 Delete Employee (soft delete)

```http
DELETE http://localhost:5080/api/v1/employees/{EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
```

**Kutilgan:** `200 OK`, xodim `Terminated` holatiga o'tadi (DB dan o'chirilmaydi).

---

## 6. Phase 1 — Work Zones

### 6.1 Create Circular Work Zone

Toshkent markazi atrofida misol (geofencing):

**So'rov:**
```http
POST http://localhost:5080/api/v1/workzones
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "name": "Asosiy ofis",
  "description": "Bosh ofis binosi",
  "type": "Circular",
  "centerLatitude": 41.311081,
  "centerLongitude": 69.240562,
  "radiusMeters": 150
}
```

**Kutilgan (201):** `data.id` → `WORKZONE_ID`

**Type qiymatlari:** `Circular`, `Polygon`

**Polygon uchun** qo'shimcha:
```json
{
  "name": "Ombor hududi",
  "type": "Polygon",
  "polygonCoordinates": "[{\"lat\":41.31,\"lng\":69.24},{\"lat\":41.32,\"lng\":69.25}]"
}
```

---

### 6.2 Get All Work Zones

```http
GET http://localhost:5080/api/v1/workzones
Authorization: Bearer {TOKEN}
```

---

### 6.3 Get / Update / Delete Work Zone

```http
GET http://localhost:5080/api/v1/workzones/{WORKZONE_ID}
Authorization: Bearer {TOKEN}
```

```http
PUT http://localhost:5080/api/v1/workzones/{WORKZONE_ID}
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "name": "Asosiy ofis (yangilangan)",
  "description": "1-qavat",
  "type": "Circular",
  "centerLatitude": 41.311081,
  "centerLongitude": 69.240562,
  "radiusMeters": 200,
  "isActive": true
}
```

```http
DELETE http://localhost:5080/api/v1/workzones/{WORKZONE_ID}
Authorization: Bearer {TOKEN}
```

---

## 7. Phase 1 — Attendance

### 7.1 Record Check-In

**So'rov:**
```http
POST http://localhost:5080/api/v1/attendance
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeId": "{EMPLOYEE_ID}",
  "type": "CheckIn",
  "timestamp": "2026-07-11T09:00:00Z",
  "latitude": 41.311081,
  "longitude": 69.240562,
  "accuracyMeters": 10,
  "workZoneId": "{WORKZONE_ID}",
  "isOfflineSync": false,
  "notes": "Ofisga keldi",
  "deviceId": "test-device-001"
}
```

**Type qiymatlari:** `CheckIn`, `CheckOut`, `BreakStart`, `BreakEnd`

**Kutilgan (201):**
- `data.isWithinGeofence` = `true` (ofis ichida bo'lsa)
- `data.employeeName` = xodim ismi

---

### 7.2 Record Check-Out

```http
POST http://localhost:5080/api/v1/attendance
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeId": "{EMPLOYEE_ID}",
  "type": "CheckOut",
  "latitude": 41.311081,
  "longitude": 69.240562,
  "workZoneId": "{WORKZONE_ID}",
  "isOfflineSync": false
}
```

---

### 7.3 Get Attendance List

```http
GET http://localhost:5080/api/v1/attendance?employeeId={EMPLOYEE_ID}&from=2026-07-01T00:00:00Z&to=2026-07-31T23:59:59Z&page=1&pageSize=20
Authorization: Bearer {TOKEN}
```

---

## 8. Phase 2 — Shifts

> **Rol:** Smena yaratish/tahrirlash uchun `Owner`, `Admin` yoki `Manager` kerak. Register qilgan foydalanuvchi avtomatik `Owner`.

### 8.1 Create Shift

**So'rov:**
```http
POST http://localhost:5080/api/v1/shifts
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeId": "{EMPLOYEE_ID}",
  "title": "Ertalabki smena",
  "scheduledStart": "2026-07-12T09:00:00Z",
  "scheduledEnd": "2026-07-12T18:00:00Z",
  "breakDurationMinutes": 60,
  "workZoneId": "{WORKZONE_ID}",
  "notes": "Dushanba smenasi"
}
```

**Kutilgan (201):** `data.id` → `SHIFT_ID`, `data.status` = `"Scheduled"`

**Xato holatlar:**
| Kod | Sabab |
|-----|-------|
| 409 | Smena boshqa smena bilan ustma-ust tushadi |
| 404 | Xodim yoki work zone topilmadi |

---

### 8.2 Get Shifts (filtrlash)

```http
GET http://localhost:5080/api/v1/shifts?employeeId={EMPLOYEE_ID}&from=2026-07-01T00:00:00Z&to=2026-07-31T23:59:59Z&status=Scheduled&page=1&pageSize=20
Authorization: Bearer {TOKEN}
```

**Status filtri:** `Scheduled`, `InProgress`, `Completed`, `Cancelled`, `Absent`

---

### 8.3 Get Shift by ID

```http
GET http://localhost:5080/api/v1/shifts/{SHIFT_ID}
Authorization: Bearer {TOKEN}
```

---

### 8.4 Update Shift

```http
PUT http://localhost:5080/api/v1/shifts/{SHIFT_ID}
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "title": "Ertalabki smena (yangilangan)",
  "scheduledStart": "2026-07-12T08:30:00Z",
  "scheduledEnd": "2026-07-12T17:30:00Z",
  "breakDurationMinutes": 45,
  "workZoneId": "{WORKZONE_ID}",
  "status": "Scheduled",
  "notes": "Vaqt o'zgartirildi"
}
```

---

### 8.5 Cancel Shift

```http
POST http://localhost:5080/api/v1/shifts/{SHIFT_ID}/cancel
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "notes": "Reja o'zgardi"
}
```

**Kutilgan:** `data.status` = `"Cancelled"`

---

### 8.6 Smena overlap testi (ixtiyoriy)

Birinchi smena bilan ustma-ust tushadigan ikkinchi smena yuboring — `409 Conflict` kuting:

```json
{
  "employeeId": "{EMPLOYEE_ID}",
  "scheduledStart": "2026-07-12T10:00:00Z",
  "scheduledEnd": "2026-07-12T19:00:00Z",
  "breakDurationMinutes": 0
}
```

---

## 9. Phase 2 — Leave

### 9.1 Set Leave Balance (Manager)

Xodimga yillik ta'til kunlarini belgilash:

**So'rov:**
```http
PUT http://localhost:5080/api/v1/leave/balances
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeId": "{EMPLOYEE_ID}",
  "leaveType": "Annual",
  "year": 2026,
  "allocatedDays": 15
}
```

**LeaveType (balance uchun):** `Annual`, `Sick`, `Maternity`

**Kutilgan (200):**
```json
{
  "success": true,
  "data": {
    "allocatedDays": 15,
    "usedDays": 0,
    "pendingDays": 0,
    "remainingDays": 15
  }
}
```

---

### 9.2 Create Leave Request

**So'rov:**
```http
POST http://localhost:5080/api/v1/leave/requests
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeId": "{EMPLOYEE_ID}",
  "leaveType": "Annual",
  "startDate": "2026-07-20",
  "endDate": "2026-07-22",
  "reason": "Oilaviy safar"
}
```

**LeaveType (so'rov uchun):** `Annual`, `Sick`, `Unpaid`, `Maternity`, `Other`

**Kutilgan (201):**
- `data.status` = `"Pending"`
- `data.totalDays` = `3` (20, 21, 22 — inclusive)
- Balansda `pendingDays` = 3, `remainingDays` = 12

**Saqlang:** `data.id` → `LEAVE_REQUEST_ID`

---

### 9.3 Get Leave Requests

```http
GET http://localhost:5080/api/v1/leave/requests?employeeId={EMPLOYEE_ID}&status=Pending&page=1&pageSize=20
Authorization: Bearer {TOKEN}
```

**Status filtri:** `Pending`, `Approved`, `Rejected`, `Cancelled`

---

### 9.4 Approve Leave Request

```http
POST http://localhost:5080/api/v1/leave/requests/{LEAVE_REQUEST_ID}/approve
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "reviewNotes": "Tasdiqlandi"
}
```

**Kutilgan:**
- `data.status` = `"Approved"`
- Balans: `usedDays` = 3, `pendingDays` = 0, `remainingDays` = 12

---

### 9.5 Reject Leave Request (alohida test)

Yangi so'rov yarating, keyin:

```http
POST http://localhost:5080/api/v1/leave/requests/{LEAVE_REQUEST_ID}/reject
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "reviewNotes": "Smena yetishmovchiligi sababli rad etildi"
}
```

**Kutilgan:** `pendingDays` qaytariladi

---

### 9.6 Cancel Leave Request

Faqat `Pending` holatdagi so'rov uchun:

```http
POST http://localhost:5080/api/v1/leave/requests/{LEAVE_REQUEST_ID}/cancel
Authorization: Bearer {TOKEN}
```

---

### 9.7 Get Leave Balances

```http
GET http://localhost:5080/api/v1/leave/balances/{EMPLOYEE_ID}?year=2026
Authorization: Bearer {TOKEN}
```

---

### 9.8 Leave overlap testi (ixtiyoriy)

Tasdiqlangan ta'til sanalariga ustma-ust so'rov yuboring — `409 Conflict` kuting.

---

## 10. Phase 3 — Reports

> **Rol:** Manager barcha xodimlarni ko'radi. Employee faqat o'z hisobotini.

### 10.1 Dashboard (bugungi KPI)

```http
GET http://localhost:5080/api/v1/reports/dashboard
Authorization: Bearer {TOKEN}
```

**Kutilgan:** `presentToday`, `absentToday`, `attendanceRate`, `recentCheckIns`

Boshqa sana uchun: `?date=2026-07-11`

---

### 10.2 Kunlik davomat hisoboti

```http
GET http://localhost:5080/api/v1/reports/attendance/daily?from=2026-07-01&to=2026-07-31&employeeId={EMPLOYEE_ID}&page=1&pageSize=20
Authorization: Bearer {TOKEN}
```

**Status qiymatlari:** `Present`, `Partial`, `Absent`, `OnLeave`, `Weekend`

---

### 10.3 Xodim bo'yicha xulosa

```http
GET http://localhost:5080/api/v1/reports/attendance/summary?from=2026-07-01&to=2026-07-31&employeeId={EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
```

> `employeeId` **majburiy** — bitta xodim uchun umumiy statistika.

---

## 11. Phase 3 — Payroll

> **Rol:** Hisoblash va tasdiqlash uchun `Owner` / `Admin` / `Manager` kerak.

### 11.1 Xodimga maosh belgilash

Payroll dan oldin xodimda maosh bo'lishi shart:

```http
PUT http://localhost:5080/api/v1/employees/{EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "firstName": "Ali",
  "lastName": "Valiyev",
  "email": "ali@test.uz",
  "phone": "+998901112233",
  "position": "Dasturchi",
  "department": "IT",
  "status": "Active",
  "payType": "Fixed",
  "baseSalary": 5000000,
  "hourlyRate": null,
  "hiredAt": "2026-01-15T00:00:00Z"
}
```

**Hourly** xodim uchun: `"payType": "Hourly"`, `"hourlyRate": 25000`

---

### 11.2 Oylik ish haqi hisoblash

```http
POST http://localhost:5080/api/v1/payroll/calculate
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "year": 2026,
  "month": 7,
  "employeeId": null,
  "recalculate": false
}
```

| Parametr | Tavsif |
|----------|--------|
| `employeeId` | `null` = barcha faol xodimlar |
| `recalculate` | `true` = mavjud yozuvni qayta hisoblash (Approved/Paid dan tashqari) |

**Kutilgan:** `grossAmount`, `netAmount`, `workedDays`, `absentDays`

**Saqlang:** `data[0].id` → `PAYROLL_ID`

---

### 11.3 Payroll ro'yxati va tasdiqlash

```http
GET http://localhost:5080/api/v1/payroll?year=2026&month=7&page=1&pageSize=20
Authorization: Bearer {TOKEN}
```

```http
GET http://localhost:5080/api/v1/payroll/{PAYROLL_ID}
Authorization: Bearer {TOKEN}
```

```http
POST http://localhost:5080/api/v1/payroll/{PAYROLL_ID}/approve
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "notes": "Iyul oyi tasdiqlandi"
}
```

**Status oqimi:** `Calculated` → `Approved`

---

## 12. Phase 3 — Face API

> **Rol:** Enroll/delete — Manager+. Verify — o'z yoki Manager.

### 12.1 Face enroll (Manager)

Embedding **128, 256 yoki 512** o'lchamda bo'lishi shart:

```http
POST http://localhost:5080/api/v1/face/enroll/{EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "embedding": [0.01, 0.02, 0.03, "... 128 ta float ..."]
}
```

**Tezkor test (PowerShell — 128 o'lcham):**
```powershell
$emb = 1..128 | ForEach-Object { [math]::Round((Get-Random -Minimum 0.0 -Maximum 1.0), 4) }
$body = @{ embedding = $emb } | ConvertTo-Json
# Swagger yoki Invoke-RestMethod bilan yuboring
```

**Kutilgan:** `isEnrolled: true`, `enrolledAt` mavjud

---

### 12.2 Face verify

Enroll qilingan **xuddi shu** embedding bilan yuboring:

```http
POST http://localhost:5080/api/v1/face/verify
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeId": "{EMPLOYEE_ID}",
  "embedding": [0.01, 0.02, 0.03, "... enroll dagi massiv ..."]
}
```

**Kutilgan:** `isMatch: true`, `similarity` ≥ `0.65`

---

### 12.3 Status va o'chirish

```http
GET http://localhost:5080/api/v1/face/status/{EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
```

```http
DELETE http://localhost:5080/api/v1/face/enroll/{EMPLOYEE_ID}
Authorization: Bearer {TOKEN}
```

---

## 13. Phase 3 — Telegram

> **Xavfsizlik:** Bot tokenni chatga yoki gitga yozmang. Faqat API orqali saqlang.

### 13.1 Tayyorgarlik

1. **@BotFather** → `/newbot` → token oling
2. Botga `/start` yozing yoki guruhga qo'shing
3. Chat ID oling (`@userinfobot` yoki guruh ID: `-100...`)

### 13.2 Sozlash

```http
PUT http://localhost:5080/api/v1/integrations/telegram
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "botToken": "BOT_TOKEN_BU_YERGA",
  "chatId": "CHAT_ID_BU_YERGA",
  "isEnabled": true,
  "notifyOnCheckIn": true,
  "notifyOnCheckOut": false,
  "notifyOnLeaveRequest": true
}
```

**Kutilgan:** `isConfigured: true`, `webhookUrl` qaytadi

---

### 13.3 Test xabar

```http
POST http://localhost:5080/api/v1/integrations/telegram/test
Authorization: Bearer {TOKEN}
```

Telegram chatda test xabar kelishi kerak.

---

### 13.4 Davomat bildirishnomasi (avtomatik)

Telegram yoqilgan bo'lsa, attendance yozilganda avtomatik xabar ketadi:

```http
POST http://localhost:5080/api/v1/attendance
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "employeeId": "{EMPLOYEE_ID}",
  "type": "CheckIn",
  "latitude": 41.311081,
  "longitude": 69.240562,
  "workZoneId": "{WORKZONE_ID}"
}
```

> Faqat `CheckIn` / `CheckOut` uchun, `notifyOnCheckIn` yoqilgan bo'lsa.

---

### 13.5 Sozlamalarni ko'rish

```http
GET http://localhost:5080/api/v1/integrations/telegram
Authorization: Bearer {TOKEN}
```

Javobda `botToken` **ko'rsatilmaydi** — faqat `chatId` va sozlamalar.

---

## 14. Phase 4 — AI Insights

> **Rol:** Scan va acknowledge faqat **Owner / Admin / Manager**.  
> Employee faqat o'z insightlarini ko'ra oladi.

### 14.1 AI Scan (butun kompaniya)

```http
POST http://localhost:5080/api/v1/ai/scan
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "from": "2026-07-01",
  "to": "2026-07-31",
  "employeeId": null,
  "persistResults": true
}
```

**Kutilgan javob:**
```json
{
  "success": true,
  "data": {
    "from": "2026-07-01",
    "to": "2026-07-31",
    "employeesScanned": 3,
    "anomaliesDetected": 2,
    "burnoutRisksDetected": 1,
    "insightsPersisted": 3,
    "highlights": [
      {
        "id": "...",
        "category": "LateArrivalStreak",
        "severity": "Medium",
        "score": 55
      }
    ]
  }
}
```

`data.highlights[0].id` → `INSIGHT_ID` sifatida saqlang.

**Anomaliya turlari:**

| Category | Ma'nosi |
|----------|---------|
| `BuddyPunching` | Bir qurilma — ko'p xodim |
| `GeofenceViolation` | Ish zonasidan tashqarida check-in |
| `IrregularHours` | Noodatiy kelish vaqtlari |
| `MissingCheckOut` | Check-out qilinmagan kunlar |
| `WeekendWork` | Dam olish kunida ishlash (ta'tilsiz) |
| `LateArrivalStreak` | Ketma-ket kechikish |
| `OvertimeStreak` | Ketma-ket ortiqcha ish vaqti |
| `BurnoutRisk` | Burnout xavfi (score ≥ 31) |

---

### 14.2 AI Scan (bitta xodim)

```http
POST http://localhost:5080/api/v1/ai/scan
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "from": "2026-07-01",
  "to": "2026-07-31",
  "employeeId": "{EMPLOYEE_ID}",
  "persistResults": true
}
```

---

### 14.3 Insightlar ro'yxati

```http
GET http://localhost:5080/api/v1/ai/insights?from=2026-07-01&to=2026-07-31&page=1&pageSize=20
Authorization: Bearer {TOKEN}
```

**Filtrlar (ixtiyoriy):**

| Parametr | Qiymatlar |
|----------|-----------|
| `employeeId` | UUID |
| `insightType` | `Anomaly`, `BurnoutRisk` |
| `category` | `BuddyPunching`, `GeofenceViolation`, ... |
| `severity` | `Low`, `Medium`, `High`, `Critical` |
| `status` | `Open`, `Acknowledged`, `Dismissed` |

---

### 14.4 Bitta insight

```http
GET http://localhost:5080/api/v1/ai/insights/{INSIGHT_ID}
Authorization: Bearer {TOKEN}
```

---

### 14.5 Insight ni tasdiqlash (acknowledge)

```http
POST http://localhost:5080/api/v1/ai/insights/{INSIGHT_ID}/acknowledge
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "notes": "Ko'rib chiqildi"
}
```

**Kutilgan:** `status: "Acknowledged"`

---

### 14.6 Burnout risk reytingi

```http
GET http://localhost:5080/api/v1/ai/burnout?from=2026-07-01&to=2026-07-31
Authorization: Bearer {TOKEN}
```

Bitta xodim uchun:
```http
GET http://localhost:5080/api/v1/ai/burnout?from=2026-07-01&to=2026-07-31&employeeId={EMPLOYEE_ID}
```

**Kutilgan javob:**
```json
{
  "success": true,
  "data": [
    {
      "employeeId": "...",
      "employeeName": "Ali Valiyev",
      "riskScore": 45,
      "riskLevel": "Medium",
      "summary": "Burnout xavfi medium (45/100).",
      "factors": ["3 marta kechikish qayd etilgan."]
    }
  ]
}
```

| RiskLevel | Score |
|-----------|-------|
| `Low` | 0–30 |
| `Medium` | 31–60 |
| `High` | 61–80 |
| `Critical` | 81–100 |

---

## 15. Phase 4 — Compliance

> **Rol:** Audit, summary va resolve faqat **Owner / Admin / Manager**.

### 15.1 Compliance Audit

```http
POST http://localhost:5080/api/v1/compliance/audit
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "from": "2026-07-01",
  "to": "2026-07-31",
  "employeeId": null,
  "persistResults": true
}
```

**Kutilgan javob:**
```json
{
  "success": true,
  "data": {
    "employeesAudited": 3,
    "violationsFound": 4,
    "warningsFound": 2,
    "criticalFound": 0,
    "violationsPersisted": 4,
    "highlights": [
      {
        "id": "...",
        "ruleCode": "UzWeeklyHoursMax",
        "severity": "Violation",
        "title": "Haftalik ish vaqti limiti oshirilgan"
      }
    ]
  }
}
```

`data.highlights[0].id` → `VIOLATION_ID` sifatida saqlang.

**Tekshiriladigan qoidalar (O'zbekiston Mehnat kodeksi):**

| RuleCode | Qoida |
|----------|-------|
| `UzWeeklyHoursMax` | Haftalik 40 soat limiti |
| `UzDailyHoursMax` | Kunlik 12 soat limiti |
| `UzRestBetweenShifts` | Smenalar orasida min. 11 soat dam |
| `UzAnnualLeaveMin` | Yillik ta'til kamida 15 kun |
| `UzOvertimeUnreflected` | Overtime payroll da aks etmagan |
| `UzNightShiftHours` | Tungi smena (22:00–06:00) +20% ustama |

---

### 15.2 Qoidabuzarliklar ro'yxati

```http
GET http://localhost:5080/api/v1/compliance/violations?from=2026-07-01&to=2026-07-31&page=1&pageSize=20
Authorization: Bearer {TOKEN}
```

**Filtrlar (ixtiyoriy):**

| Parametr | Qiymatlar |
|----------|-----------|
| `employeeId` | UUID |
| `ruleCode` | `UzWeeklyHoursMax`, `UzDailyHoursMax`, ... |
| `severity` | `Warning`, `Violation`, `Critical` |
| `status` | `Open`, `Resolved`, `Ignored` |

---

### 15.3 Bitta qoidabuzarlik

```http
GET http://localhost:5080/api/v1/compliance/violations/{VIOLATION_ID}
Authorization: Bearer {TOKEN}
```

---

### 15.4 Qoidabuzarlikni hal qilish (resolve)

```http
POST http://localhost:5080/api/v1/compliance/violations/{VIOLATION_ID}/resolve
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "notes": "Hal qilindi — smena qayta rejalashtirildi"
}
```

**Kutilgan:** `status: "Resolved"`

---

### 15.5 Compliance xulosasi (dashboard)

```http
GET http://localhost:5080/api/v1/compliance/summary
Authorization: Bearer {TOKEN}
```

**Kutilgan javob:**
```json
{
  "success": true,
  "data": {
    "openViolations": 2,
    "openWarnings": 3,
    "openCritical": 0,
    "resolvedThisMonth": 1,
    "byRule": [
      { "ruleCode": "UzWeeklyHoursMax", "openCount": 2, "resolvedCount": 0 }
    ]
  }
}
```

---

## 16. Phase 5 — Platform & Jobs

> **Rol:** Platform status va job boshqaruvi faqat **Owner / Admin / Manager**.

### 16.1 Platform Status

```http
GET http://localhost:5080/api/v1/platform/status
Authorization: Bearer {TOKEN}
```

**Kutilgan javob:**
```json
{
  "success": true,
  "data": {
    "apiVersion": "Phase 5",
    "rateLimitingEnabled": true,
    "redisConnected": false,
    "backgroundJobsEnabled": true,
    "pendingJobs": 0,
    "runningJobs": 0,
    "serverTimeUtc": "2026-07-11T09:48:00Z"
  }
}
```

| Maydon | Ma'nosi |
|--------|---------|
| `redisConnected` | `false` = in-memory cache (dev), `true` = Redis ulangan |
| `rateLimitingEnabled` | So'rov limiti yoqilganmi |
| `backgroundJobsEnabled` | Fon ishlar ishlayaptimi |

**Redis yoqish (ixtiyoriy):**
```json
"Cache": {
  "RedisConnectionString": "localhost:6379"
}
```

---

### 16.2 Background Job enqueue

**AI Scan job:**
```http
POST http://localhost:5080/api/v1/jobs
Authorization: Bearer {TOKEN}
Content-Type: application/json

{
  "jobType": "AiScan",
  "from": "2026-07-01",
  "to": "2026-07-31"
}
```

**Payroll job:**
```json
{
  "jobType": "PayrollCalculate",
  "year": 2026,
  "month": 7
}
```

**Compliance Audit job:**
```json
{
  "jobType": "ComplianceAudit",
  "from": "2026-07-01",
  "to": "2026-07-31"
}
```

**Job turlari:** `PayrollCalculate`, `AiScan`, `ComplianceAudit`

**Kutilgan:** `status: "Pending"`, `data.id` → `JOB_ID`

---

### 16.3 Job status tekshirish

```http
GET http://localhost:5080/api/v1/jobs/{JOB_ID}
Authorization: Bearer {TOKEN}
```

**Status oqimi:**
```
Pending → Running → Completed
                  ↘ Failed
```

30 soniyadan keyin qayta so'rang — processor jobni bajaradi.

---

### 16.4 Joblar ro'yxati

```http
GET http://localhost:5080/api/v1/jobs?page=1&pageSize=20&status=Completed
Authorization: Bearer {TOKEN}
```

---

### 16.5 Reja jadvali (schedules)

```http
GET http://localhost:5080/api/v1/jobs/schedules
Authorization: Bearer {TOKEN}
```

**Default cron jadvallar:**

| Job | Cron | Ma'nosi |
|-----|------|---------|
| PayrollCalculate | `0 9 1 * *` | Har oy 1-kuni 09:00 UTC |
| AiScan | `0 8 * * 1` | Har dushanba 08:00 UTC |
| ComplianceAudit | `0 8 * * 1` | Har dushanba 08:00 UTC |

---

### 16.6 Rate Limiting test

`appsettings.json` da yoqilgan. Limit oshganda:

```json
{
  "success": false,
  "message": "Too many requests. Please try again later."
}
```

HTTP status: **429**

| Policy | Limit |
|--------|-------|
| Auth (`/auth/login`, `/auth/register`) | 20 / min per IP |
| Authenticated | 300 / min per user |
| Global (anonim) | 100 / min per IP |

---

### 16.7 Cache test

Dashboard va Compliance Summary cache qilinadi (5 daqiqa).

1. `GET /api/v1/reports/dashboard` — birinchi so'rov DB dan
2. Ikkinchi so'rov — cache dan (tezroq)
3. `redisConnected: true` bo'lsa — Redis orqali

---

## 17. Xatoliklar va tekshiruv

| HTTP kod | Ma'nosi | Nima qilish |
|----------|---------|-------------|
| **400** | Validatsiya xatosi | `errors` ro'yxatini o'qing |
| **401** | Token yo'q/noto'g'ri | Qayta login qiling |
| **403** | Ruxsat yo'q | Rol yetarli emas (masalan Employee smena yarata olmaydi) |
| **404** | Topilmadi | ID to'g'riligini tekshiring |
| **409** | Konflikt | Duplicate kod, overlap smena/ta'til |
| **500** | Server xatosi | API loglarini ko'ring (terminal) |

### Phase 4 maxsus xatolar

| Xato | Sabab | Yechim |
|------|-------|--------|
| `403 Only managers can run AI scans` | Employee token | Owner/Manager bilan login qiling |
| `403 Only managers can run compliance audits` | Employee token | Owner/Manager bilan login qiling |
| `Scan period cannot exceed 90 days` | Juda uzun davr | `from`/`to` oralig'ini 90 kungacha qisqartiring |
| `Only open insights can be acknowledged` | Insight allaqachon acknowledged | Yangi scan qiling yoki boshqa insight tanlang |
| `Only open violations can be resolved` | Violation allaqachon resolved | Yangi audit qiling |
| `insightsPersisted: 0` | Dublikat ochiq insightlar bor | Normal — bir xil davr/category uchun qayta yozilmaydi |

### Phase 5 maxsus xatolar

| Xato | Sabab | Yechim |
|------|-------|--------|
| `429 Too many requests` | Rate limit | 1 daqiqa kuting |
| `Invalid job type` | Noto'g'ri `jobType` | `PayrollCalculate`, `AiScan`, `ComplianceAudit` |
| Job `Pending` da qoladi | Processor o'chiq | API ishga tushganini tekshiring |
| Job `Failed` | Ichki xato | `errorMessage` va `resultJson` ni ko'ring |
| `redisConnected: false` | Redis yo'q | Normal (dev) — yoki Redis ulang |

### Token muddati

Token **60 daqiqa** amal qiladi (`appsettings.json` → `AccessTokenExpirationMinutes`).  
Muddati tugasa qayta `login` qiling.

### PostgreSQL ulanishi

`/health` xato bersa:
1. PostgreSQL ishlayaptimi tekshiring
2. `appsettings.json` dagi connection string to'g'rimi
3. `VerifixDb` mavjudmi

### Migration

Jadval yo'q xatosi bo'lsa:
```powershell
cd f:\Verifix_API
dotnet ef database update --project src/Verifix.Infrastructure --startup-project src/Verifix.API
```

---

## 18. Test checklist

### Phase 1
- [ ] Health, Register, Login
- [ ] Employee CRUD
- [ ] Work zone CRUD
- [ ] Attendance check-in/out + geofence

### Phase 2
- [ ] Shift CRUD + overlap 409
- [ ] Leave balance, request, approve/reject

### Phase 3
- [ ] Employee `payType` + `baseSalary` yangilandi
- [ ] Dashboard hisobot ishlaydi
- [ ] Kunlik davomat hisoboti ishlaydi
- [ ] Payroll calculate + approve ishlaydi
- [ ] Face enroll + verify ishlaydi
- [ ] Telegram sozlash + test xabar keldi
- [ ] Check-in da Telegram bildirishnoma keldi

### Phase 4
- [ ] AI Scan ishlaydi (`anomaliesDetected` / `burnoutRisksDetected`)
- [ ] AI Insights ro'yxati va bitta insight olinadi
- [ ] AI Insight acknowledge ishlaydi
- [ ] Burnout risk reytingi qaytadi
- [ ] Compliance Audit ishlaydi (`violationsFound` > 0 yoki 0)
- [ ] Compliance violations ro'yxati olinadi
- [ ] Violation resolve ishlaydi
- [ ] Compliance summary dashboard ishlaydi

### Phase 5
- [ ] Platform status qaytadi (`apiVersion: Phase 5`)
- [ ] Background job enqueue ishlaydi
- [ ] Job `Pending` → `Completed` ga o'tadi
- [ ] Job schedules ro'yxati chiqadi
- [ ] Rate limiting 429 qaytaradi (limit oshganda)
- [ ] Dashboard cache ishlaydi (ikkinchi so'rov tez)

---

## Qo'shimcha fayllar

| Fayl | Vazifasi |
|------|----------|
| `docs/postman/Verifix.API.postman_collection.json` | Postman collection (import) |
| `docs/postman/Verifix.Local.postman_environment.json` | Postman environment |
| `src/Verifix.API/Verifix.API.http` | Cursor/VS da bir bosishda test |
| `src/Verifix.API/appsettings.json` | DB, JWT, Telegram webhook URL |
| `docs/blueprint.txt` | Mahsulot rejasi |
| `docs/postman/README.md` | Postman qisqa qo'llanma |

---

**Keyingi qadam:** Production deploy — Redis, HTTPS, JWT secret, environment variables.
