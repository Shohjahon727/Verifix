# WorkPulse — System Architecture

> **Version:** 1.0.0 | **Date:** 2026-07-09 | **Status:** Pre-Development

---

## Table of Contents

1. [Architecture Overview](#1-architecture-overview)
2. [Client Layer](#2-client-layer)
3. [API Gateway Layer](#3-api-gateway-layer)
4. [Data Layer](#4-data-layer)
5. [AI & Recognition Layer](#5-ai--recognition-layer)
6. [Maps & Location Layer](#6-maps--location-layer)
7. [Integration Layer](#7-integration-layer)
8. [Security Architecture](#8-security-architecture)
9. [Scalability & Performance](#9-scalability--performance)
10. [Disaster Recovery](#10-disaster-recovery)
11. [Appendices](#11-appendices)

---

## 1. Architecture Overview

### 1.1 Design Philosophy

WorkPulse follows a **modern, cloud-native, serverless-first architecture** designed for:
- **Rapid development** with minimal infrastructure overhead
- **Horizontal scalability** from 1 to 10,000+ companies without architecture changes
- **Offline-first resilience** for Uzbekistan's variable connectivity
- **AI-native intelligence** built into every layer, not bolted on
- **Privacy-by-design** with data localization and employee controls
- **Multi-tenancy** from day one with strict data isolation

### 1.2 High-Level Architecture

```
CLIENT LAYER
├── MOBILE APP (React Native + Expo SDK 52)
│   ├── Face Auth, GPS Tracking, Offline Sync, Push Notifications
├── WEB APP (Next.js 15 App Router)
│   ├── Employee Self-Service, Manager Dashboard, Admin Panel
├── ADMIN PANEL (Next.js 15)
│   ├── Multi-company Mgmt, Billing, Support, Analytics
└── TELEGRAM BOT (Node.js)
    ├── Webhooks, Inline Keyboards, Rich Notifications

API GATEWAY (Supabase Edge Functions)
├── Auth Middleware, Rate Limiting, Request Validation
├── API Versioning, CORS Handling, Logging
└── Webhook Processing, File Upload, Caching

DATA LAYER
├── POSTGRESQL 16 + PostGIS (Relational Data, Geospatial, RLS)
├── SUPABASE STORAGE (Employee Photos, Documents, Receipts)
├── VECTOR DB (pgvector) (Face Embeddings, Semantic Search, RAG)
└── SUPABASE REALTIME (WebSocket, Live Subscriptions, Broadcast)

EXTERNAL SERVICES
├── YANDEX MAPS (Geocoding, Routing, Traffic, Tiles)
├── AI/ML (OpenAI GPT-4o, Replicate, Custom Models)
├── PUSH (Expo Push, FCM, APNs)
└── ANALYTICS (PostHog, Sentry, Mixpanel)
```

### 1.3 Technology Stack

| Layer | Technology | Version | Purpose |
|-------|-----------|---------|---------|
| Mobile | React Native + Expo | 0.76+ / SDK 52 | Cross-platform iOS/Android |
| Web | Next.js | 15 (App Router) | SSR/SSG, API routes, PWA |
| State | Zustand | 4.5+ | Lightweight global state |
| Server State | TanStack Query | 5+ | Caching, background sync |
| Backend | Supabase | Latest | Database, Auth, Storage, Realtime |
| Database | PostgreSQL | 16 | Relational data, ACID |
| Geospatial | PostGIS | 3.4+ | Geofencing, route queries |
| Vector DB | pgvector | 0.7+ | Face embeddings, semantic search |
| Edge Functions | Deno/TypeScript | 1.4+ | Serverless API logic |
| Face AI | MediaPipe + TFLite | Latest | On-device face detection |
| Face Embedding | FaceNet/ArcFace | TFLite | 512-dim vector generation |
| Maps Mobile | react-native-yamap-plus | 6.9.1 | Yandex MapKit SDK wrapper |
| Maps Web | Yandex Maps JS API | 2.1+ | Web geofencing, visualization |
| AI/ML Cloud | OpenAI API | GPT-4o-mini | NLP, chatbot, insights |
| Push | Expo Notifications | Latest | Cross-platform push |
| Monitoring | Sentry + PostHog | Latest | Error tracking, analytics |
| Hosting | Vercel + Supabase | Edge | Global CDN, auto-scaling |

---

## 2. Client Layer

### 2.1 Mobile App (React Native + Expo)

#### 2.1.1 Architecture Pattern

Feature-based modular architecture with clear separation:

```
PRESENTATION LAYER
├── Screens (app/) — Expo Router file-based routing
├── Components (components/) — Reusable UI
├── Hooks (hooks/) — Custom React hooks
└── Animations (Reanimated) — Smooth 60fps animations

STATE LAYER
├── Zustand Stores — Global state (auth, attendance, location)
├── TanStack Query — Server state caching
├── Context (rare) — Theme, locale
└── Local State — Component-level

BUSINESS LOGIC LAYER
├── Face Auth Service — Recognition pipeline
├── Location Service — GPS tracking
├── Offline Sync Service — Background sync
└── Notification Service — Push/local notifications

DATA ACCESS LAYER
├── Supabase Client — Cloud API
├── SQLite (Local) — Offline storage
├── Secure Store — Tokens, credentials
└── File System — Photos, documents
```

#### 2.1.2 Navigation (Expo Router v3)

```
app/
├── (auth)/                    # Auth group (no tabs)
│   ├── _layout.tsx           # Auth layout
│   ├── login.tsx
│   ├── register.tsx
│   └── forgot-password.tsx
├── (tabs)/                    # Main app group (bottom tabs)
│   ├── _layout.tsx           # Tab layout
│   ├── index.tsx             # Dashboard
│   ├── checkin.tsx
│   ├── schedule.tsx
│   ├── team.tsx
│   └── profile.tsx
├── checkin/                   # Check-in sub-flow
│   ├── face-auth.tsx
│   ├── gps-verify.tsx
│   └── success.tsx
└── _layout.tsx               # Root layout (auth gate, providers)
```

Deep Links: `workpulse://checkin`, `workpulse://schedule`, `workpulse://payslip/:id`, `workpulse://approve/:requestId`

#### 2.1.3 Face Recognition Module

On-Device Pipeline (60fps camera):
```
Camera Frame
    │
    ▼
Face Detection (MediaPipe Face Mesh, TFLite 5MB)
    │ 468 landmarks, position, orientation
    ▼
Quality Check
    │ Lighting, blur, occlusion, size (min 128x128px)
    │ Yaw/Pitch/Roll <15 degrees
    ▼
Liveness Check
    │ Passive: depth map, texture, reflection
    │ Active: blink challenge (if needed)
    ▼
Face Embedding (FaceNet/ArcFace, TFLite 8MB)
    │ 512-dimension vector
    ▼
Matching
    │ Cosine similarity vs stored template (threshold 0.65)
    │ Returns match/no-match + confidence
```

Anti-Spoofing Layers:
1. Passive Liveness: Depth map, texture, reflection analysis
2. Active Liveness: Blink challenge with natural eye movement
3. Screen Detection: Moire pattern identification
4. Photo Detection: Flat surface, unnatural shadow analysis
5. Device Fingerprinting: Unique hardware signature per device
6. Rate Limiting: Max 5 attempts/minute, exponential backoff
7. Anti-Replay: Cryptographically secure nonce per request

#### 2.1.4 Offline-First Module

SQLite Local Schema:
```sql
-- Pending attendance records
CREATE TABLE pending_attendance (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    employee_id TEXT NOT NULL,
    type TEXT CHECK(type IN ('check_in','check_out','break_start','break_end')),
    timestamp TEXT NOT NULL,
    lat REAL, lng REAL, accuracy REAL,
    face_photo_path TEXT,
    face_embedding BLOB,  -- 512-dim float32
    sync_status TEXT DEFAULT 'pending',
    retry_count INTEGER DEFAULT 0,
    error_message TEXT,
    created_at TEXT DEFAULT CURRENT_TIMESTAMP
);

-- Pending location updates
CREATE TABLE pending_locations (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    employee_id TEXT NOT NULL,
    lat REAL NOT NULL, lng REAL NOT NULL,
    accuracy REAL, altitude REAL, speed REAL, heading REAL,
    battery_level REAL, signal_strength REAL,
    timestamp TEXT NOT NULL,
    sync_status TEXT DEFAULT 'pending',
    created_at TEXT DEFAULT CURRENT_TIMESTAMP
);

-- Sync queue
CREATE TABLE sync_queue (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    table_name TEXT NOT NULL,
    record_id INTEGER NOT NULL,
    priority INTEGER DEFAULT 5,  -- 1=critical, 5=low
    attempts INTEGER DEFAULT 0,
    next_retry_at TEXT,
    created_at TEXT DEFAULT CURRENT_TIMESTAMP
);

-- Local employee cache
CREATE TABLE local_employees (
    id TEXT PRIMARY KEY,
    full_name TEXT, position TEXT, department TEXT,
    face_embedding BLOB,
    work_schedule TEXT,  -- JSON
    cached_at TEXT DEFAULT CURRENT_TIMESTAMP
);
```

Sync Algorithm:
- Upload photo first (if exists)
- Sync to Supabase with is_offline_sync = true
- Mark as synced locally
- Exponential backoff on failure (1s, 2s, 4s, 8s, 16s)
- Max 5 retries, then mark as failed
- Background sync triggered by network state change

#### 2.1.5 Location Tracking Module

Tracking Modes:
| Mode | Frequency | Battery | Use Case |
|------|-----------|---------|----------|
| Continuous | Every 30s | ~5%/hour | Field workers, delivery |
| Geofence | Enter/exit only | ~1%/hour | Office workers |
| Minimal | Check-in/out only | ~0.5%/hour | Battery-sensitive |

Adaptive Tracking: Reduces frequency as battery drains (<20% = 2min intervals, <50% = 1min). Adjusts based on activity (stationary = slower, driving = faster).

Background Location:
- iOS: NSLocationAlwaysAndWhenInUseUsageDescription, UIBackgroundModes location
- Android: ACCESS_FINE_LOCATION, ACCESS_BACKGROUND_LOCATION, FOREGROUND_SERVICE_LOCATION

### 2.2 Web App (Next.js 15)

#### 2.2.1 App Router Structure

```
app/
├── (dashboard)/                    # Route group with shared layout
│   ├── layout.tsx                   # Dashboard shell (sidebar + header)
│   ├── page.tsx                     # Overview dashboard
│   ├── loading.tsx                  # Skeleton loading
│   ├── error.tsx                    # Error boundary
│   ├── employees/
│   │   ├── page.tsx                 # Employee list (server component)
│   │   ├── loading.tsx
│   │   └── [id]/
│   │       ├── page.tsx             # Employee detail
│   │       └── edit/
│   │           └── page.tsx         # Edit employee
│   ├── attendance/
│   │   ├── page.tsx
│   │   ├── reports/
│   │   │   └── page.tsx
│   │   └── corrections/
│   │       └── page.tsx
│   ├── schedule/
│   │   ├── page.tsx
│   │   └── builder/
│   │       └── page.tsx
│   ├── geofencing/
│   │   └── page.tsx
│   ├── payroll/
│   │   ├── page.tsx
│   │   └── [period]/
│   │       └── page.tsx
│   ├── analytics/
│   │   └── page.tsx
│   └── settings/
│       ├── page.tsx
│       ├── profile/
│       │   └── page.tsx
│       └── billing/
│           └── page.tsx
├── api/
│   └── webhooks/
│       └── telegram/
│           └── route.ts
├── auth/
│   ├── login/
│   │   └── page.tsx
│   └── callback/
│       └── route.ts
└── layout.tsx
```

#### 2.2.2 Rendering Strategy

| Page | Strategy | Reason |
|------|----------|--------|
| Dashboard | Server Component + Client islands | Data-heavy, real-time |
| Employee List | Server Component + Pagination | Large datasets |
| Employee Detail | Server Component | SEO, fast initial load |
| Schedule Builder | Client Component | Complex interactivity |
| Geofencing Map | Client Component | Browser APIs required |
| Analytics | Server Component + Streaming | Heavy computation |

#### 2.2.3 Real-Time Integration

Supabase Realtime Hook:
```typescript
export function useRealtimeTable<T>(table: string, filter?: string): T[] {
  const [data, setData] = useState<T[]>([]);
  const supabase = createClient();

  useEffect(() => {
    // Initial fetch
    supabase.from(table).select('*').then(({ data: initial }) => setData(initial || []));

    // Real-time subscription
    const channel = supabase
      .channel(`${table}_changes`)
      .on('postgres_changes', { event: '*', schema: 'public', table, filter },
        (payload) => {
          setData(current => {
            switch (payload.eventType) {
              case 'INSERT': return [...current, payload.new];
              case 'UPDATE': return current.map(r => r.id === payload.new.id ? payload.new : r);
              case 'DELETE': return current.filter(r => r.id !== payload.old.id);
              default: return current;
            }
          });
        }
      )
      .subscribe();

    return () => { supabase.removeChannel(channel); };
  }, [table, filter]);

  return data;
}
```

### 2.3 Business Admin Panel

Separate Next.js application for platform-level operations:
- Companies management
- Subscription & billing
- Support tickets
- Platform analytics
- Super admin role required
- Audit logging for all admin actions

---

## 3. API Gateway Layer

### 3.1 Supabase Edge Functions

Function Catalog:
| Function | Purpose | Trigger |
|----------|---------|---------|
| face-verify | Server-side face matching | HTTP |
| payroll-calculate | Monthly payroll computation | HTTP + Cron |
| compliance-check | Labor law audit | HTTP + Cron |
| ai-anomaly-detect | ML anomaly detection | HTTP + Cron |
| shift-optimize | AI schedule generation | HTTP |
| telegram-webhook | Bot message handler | HTTP (webhook) |
| export-report | Report generation | HTTP |
| sync-offline | Offline reconciliation | HTTP |
| process-payment | Stripe payment handling | HTTP (webhook) |
| send-notification | Push/SMS/email dispatch | HTTP + Trigger |

### 3.2 Request Flow

```
Client Request
    │
    ▼
CDN (Vercel) — Static assets, edge caching
    │
    ▼
Edge Function (Supabase) — Deno runtime, <50ms cold start
    │ JWT validation, rate limiting
    │
    ├── Cache (Redis) — Rate limits, sessions
    ├── Auth Check — Supabase Auth (GoTrue)
    │
    ▼
Business Logic — Zod validation, RLS enforcement
    │
    ▼
PostgreSQL + PostGIS — Row Level Security, ACID transactions
```

### 3.3 Rate Limiting

Tiered Limits:
| Tier | Requests/Min | Requests/Hour | Burst |
|------|-------------|---------------|-------|
| Free | 60 | 1,000 | 10 |
| Starter | 120 | 5,000 | 20 |
| Business | 300 | 20,000 | 50 |
| Enterprise | Unlimited | Unlimited | 100 |

Token bucket algorithm with Redis backend. Per-user and per-company limits enforced.

---

## 4. Data Layer

### 4.1 PostgreSQL Schema Design

Multi-Tenancy: Shared Database, Shared Schema with Row Level Security (RLS). Each table has company_id foreign key. RLS policies enforce company isolation at database level.

Partitioning:
- attendance_logs: Partitioned by month (range)
- location_history: Partitioned by week (range)
- face_auth_logs: Partitioned by month (range)

Indexing:
- B-tree: employees(company_id), attendance_logs(employee_id, timestamp DESC)
- GiST: work_zones(center), attendance_logs(location)
- ivfflat: employees(face_embedding) for vector similarity
- Partial: attendance_logs(is_offline_sync) WHERE is_offline_sync = true
- Composite: shifts(employee_id, scheduled_start, scheduled_end)

### 4.2 Data Flow — Check-In

```
Employee opens app
    │
    ▼
Face Auth (Mobile, on-device) — <2 seconds
    │ embedding + photo
    ▼
GPS Check (Mobile) — Location verification, geofence validation
    │ location data
    ▼
Offline Store (SQLite) — Instant response
    │ (background sync)
    ▼
Supabase (Edge Function) — Cloud persistence, RLS enforcement
    │
    ▼
Realtime (WebSocket) — Broadcast to managers, dashboard update
```

### 4.3 Data Flow — Payroll Calculation

```
Cron Trigger (1st of month, 9 AM)
    │
    ▼
Edge Function: payroll-calculate
    │ Fetch attendance data
    │ Apply labor law rules
    │ Calculate deductions
    ▼
PostgreSQL: Insert payroll_records
    │
    ▼
Realtime: Notify managers payroll ready
    │
    ▼
Email: Send payslip notification to employees
```

### 4.4 Supabase Storage

Buckets:
- `employee-photos`: Face enrollment photos, check-in photos
- `documents`: Contracts, NDAs, policies
- `receipts`: Expense receipts
- `exports`: Report exports (PDF, Excel, CSV)
- `avatars`: User profile pictures

Policies: Company isolation via RLS; public read for avatars; private read/write for company members.

### 4.5 Supabase Realtime

Channels:
- `attendance_changes`: Live check-in/out updates
- `location_updates`: GPS streaming during shifts
- `shift_changes`: Status updates, swaps, pickups
- `alert_broadcasting`: Emergency, compliance violations
- `dashboard_sync`: Live command center updates

---

## 5. AI & Recognition Layer

### 5.1 On-Device Models (Mobile)

| Model | Framework | Size | Purpose |
|-------|-----------|------|---------|
| MediaPipe Face Mesh | TFLite | ~5MB | Face detection, 468 landmarks |
| FaceNet/ArcFace | TFLite | ~8MB | 512-dim embedding generation |
| Custom Liveness CNN | TFLite | ~3MB | Anti-spoofing classification |
| **Total** | | **~16MB** | |

Model Loading Strategy:
- Lazy load on first face auth attempt
- Cache in memory after first load
- Unload when app backgrounded for >5 minutes
- Preload on app launch if face auth is primary check-in method

### 5.2 Cloud Models

| Model | Technology | Deployment | Purpose |
|-------|-----------|------------|---------|
| Anomaly Detection | Isolation Forest (scikit-learn) | Edge Function | Fraud pattern detection |
| Burnout Prediction | XGBoost | Edge Function / Replicate | Employee risk scoring |
| Shift Optimization | CSP Solver + Genetic Algorithm | Edge Function | Optimal schedule generation |
| NLP/Chatbot | GPT-4o-mini | OpenAI API | HR assistant, natural language |
| Sentiment Analysis | DistilBERT | Edge Function | Pulse survey analysis |

### 5.3 Model Serving Strategy

| Size | Deployment | Latency |
|------|-----------|---------|
| <20MB | On-device (mobile) or Edge Function (cloud) | <100ms |
| 20-100MB | Replicate / serverless GPU | <500ms |
| >100MB | OpenAI API / dedicated inference server | <2s |

### 5.4 Data Pipeline

```
Raw Data (Supabase)
    │
    ▼
Feature Store (PostgreSQL materialized views, daily refresh)
    │
    ├── Train Pipeline (Daily batch)
    │   ├── Extract features
    │   ├── Train model
    │   ├── Validate accuracy
    │   └── Deploy to production
    │
    └── Inference Pipeline (Real-time)
        ├── Extract features
        ├── Load model
        ├── Predict
        └── Store result + trigger alerts
```

---

## 6. Maps & Location Layer

### 6.1 Yandex Maps Integration

**Why Yandex Maps:**
- Superior Central Asian coverage (most detailed for UZ, KZ, KG, TJ)
- 29M+ addresses in CIS region
- Comprehensive POI database
- Native Uzbek/Russian language support
- Cost-effective vs Google Maps API

**Mobile Integration:**
- Library: `react-native-yamap-plus` v6.9.1 (actively maintained)
- Native MapKit SDK performance
- Offline tile caching for configured zones
- Custom markers, clustering, heatmaps

**Web Integration:**
- Yandex Maps JavaScript API v2.1+
- Geocoding, routing, traffic overlay
- Satellite view for zone verification
- Polygon drawing for custom geofences

**Cost Management:**
- Free tier: 25,000 requests/day
- Redis caching (1-hour TTL)
- Batch geocoding requests
- MapKit SDK (lower cost than JS API)
- 80% quota alerts

### 6.2 Geofencing Architecture

```
Work Zone Definition (Web Admin)
    │
    ├── Circular: Center + radius
    ├── Polygon: Custom shape (unlimited vertices)
    ├── Polyline: Route-based
    └── Multi-point: Collection
    │
    ▼
Zone Storage (PostgreSQL + PostGIS)
    │
    ▼
Mobile Cache (SQLite) — Offline geofence checking
    │
    ▼
Check-In Validation
    │
    ├── In zone: Allow check-in
    ├── Out of zone: Reject + alert manager
    └── Near boundary: Warning + suggest correct zone
```

### 6.3 Route Intelligence

GPS Point Storage: 90-day retention; 1 point per 30 seconds during active shifts; compressed storage (lat/lng/accuracy/timestamp only).

Route Replay: Animated path on Yandex Maps; speed heatmap overlay; stop markers with duration; photo markers at check-in points.

Route Optimization: Multi-stop day suggestions; Yandex Traffic API integration; vehicle type consideration (car, motorcycle, bicycle, walking); ETA per stop; re-route for delays.

---

## 7. Integration Layer

### 7.1 Telegram Bot

Architecture: Node.js webhook server; inline keyboards for quick actions; photo/location sharing; Markdown formatting; multi-language (Uzbek, Russian).

Commands: /checkin, /checkout, /schedule, /payslip, /balance, /request, /kudos, /help.

Notifications: Shift reminders, check-in confirmation, approval/rejection, payroll processed, company announcements, emergency alerts.

### 7.2 Accounting Software

Supported: 1C:Enterprise (UZ #1), MyOffice, 1C:Accounting (KZ), Excel/CSV.

Data Sync: Employee master data, attendance, leave, payroll. One-way: WorkPulse -> Accounting.

Frequency: Real-time (employee data), daily (attendance), monthly (payroll).

Format: 1C XML, Excel templates, REST API for custom.

### 7.3 Zapier / Make.com

Triggers: New check-in, late arrival, leave request, payroll processed, compliance violation.

Actions: Create employee, update schedule, send notification, export report.

Authentication: API key + webhook signature verification.

### 7.4 Bank APIs (Future)

Direct salary transfer initiation; payment status tracking; reconciliation.

---

## 8. Security Architecture

### 8.1 Authentication

Multi-Factor:
- Primary: Phone OTP (SMS/Telegram)
- Secondary: Email + password (optional)
- Biometric: Face ID / Touch ID / Fingerprint (app lock)
- Session: JWT 1-hour expiry, refresh token 30-day expiry

### 8.2 Authorization

RBAC: owner, admin, manager, employee.

RLS Policies:
```sql
CREATE POLICY company_isolation ON companies
  USING (id IN (SELECT company_id FROM company_users WHERE user_id = auth.uid()));

CREATE POLICY employee_isolation ON employees
  USING (company_id IN (SELECT company_id FROM company_users WHERE user_id = auth.uid()));

CREATE POLICY attendance_isolation ON attendance_logs
  USING (employee_id IN (
    SELECT id FROM employees WHERE company_id IN (
      SELECT company_id FROM company_users WHERE user_id = auth.uid()
    )
  ));
```

### 8.3 Data Security

Encryption: At rest AES-256 (Supabase); in transit TLS 1.3; face embeddings encrypted; local storage encrypted with device keychain/Keystore.

Face Data: Store embeddings (vectors), not photos; photos deleted after embedding extraction (24h retention); employee can request deletion; never shared with third parties.

Backup: Automated daily backups; point-in-time recovery (7 days); cross-region replication; annual disaster recovery drill.

### 8.4 Compliance

Uzbekistan Labor Code: Automated checking against max 40h week, 12h rest, overtime compensation (1.5x first 2h, 2x thereafter), night shift premium (+20%, 22:00-06:00), public holiday (2x), annual leave (15 days min), sick leave documentation.

Data Protection: Uzbekistan PDPL compliance; GDPR readiness; data localization; data portability; right to deletion within 30 days.

Audit Trail: All modifications logged (who, what, when, old, new); immutable append-only logs; 7-year retention; restricted access (owner + super admin).

### 8.5 Penetration Testing

Schedule: Pre-launch full test by third-party; quarterly automated scanning; annual full test; post-major-release focused review.

Scope: OWASP Top 10 (web + mobile); API security (injection, auth bypass, IDOR); face recognition spoofing; GPS spoofing detection; reverse engineering resistance.

---

## 9. Scalability & Performance

### 9.1 Horizontal Scaling

Database: Read replicas for analytics queries; connection pooling (PgBouncer); query optimization via materialized views.

Edge Functions: Auto-scaling based on request volume; regional deployment (Tashkent, Almaty, Moscow); CDN caching for static responses.

Storage: CDN for employee photos; image optimization (WebP, responsive sizes); multipart upload for large files.

### 9.2 Performance Targets

| Metric | Target | Measurement |
|--------|--------|-------------|
| API Response Time (p95) | <200ms | Edge Function latency |
| Database Query Time (p95) | <50ms | pg_stat_statements |
| Face Recognition | <2s | On-device timing |
| App Launch Time | <3s | Cold start |
| Dashboard Load | <3s | Time to interactive |
| Map Load | <2s | Yandex Maps API |
| Report Export (10K rows) | <10s | Server-side generation |
| Real-time Event Delivery | <5s | WebSocket latency |
| Offline Sync | <30s | From reconnect to completion |

### 9.3 Caching Strategy

| Layer | Technology | TTL | Invalidation |
|-------|-----------|-----|-------------|
| CDN | Vercel Edge | 1 hour | Manual purge |
| API Response | Redis | 5 minutes | Key-based |
| Employee Data | TanStack Query | 5 minutes | Stale-while-revalidate |
| Map Tiles | Yandex Cache | 24 hours | Zone update |
| Face Embeddings | In-memory | Session | Logout |
| Reports | Redis | 1 hour | Schedule change |

---

## 10. Disaster Recovery

### 10.1 Backup Strategy

| Data | Frequency | Retention | Location |
|------|-----------|-----------|----------|
| Database | Daily automated | 30 days | Primary region |
| Database | Weekly cross-region | 90 days | Secondary region |
| Storage (photos) | Real-time replication | 1 year | Primary + secondary |
| Audit Logs | Real-time append | 7 years | Immutable storage |
| Edge Functions | Git version control | Forever | GitHub |

### 10.2 Recovery Objectives

| Scenario | RTO | RPO | Procedure |
|----------|-----|-----|-----------|
| Database corruption | 1 hour | 0 (point-in-time) | Restore from snapshot |
| Region outage | 2 hours | 1 hour | Failover to secondary region |
| Complete data loss | 4 hours | 1 day | Cross-region restore |
| Face recognition outage | 0 (degraded) | N/A | Fallback to QR code + manager verification |
| Maps API outage | 0 (degraded) | N/A | Offline cached zones, GPS only |

### 10.3 Business Continuity

Offline-First Design: Core functionality (check-in, schedule view, payslip) works without internet. Sync resumes when connectivity restored.

Degraded Mode: If face recognition fails, fallback to QR code + GPS. If maps fail, use cached zone boundaries. If real-time fails, queue for later sync.

---

## 11. Appendices

### Appendix A: Network Architecture

```
Internet
    │
    ▼
┌─────────────────┐
│  Cloudflare /   │  DDoS protection, WAF, SSL termination
│  Vercel Edge    │
└────────┬────────┘
         │
    ┌────┴────┐
    ▼         ▼
┌────────┐  ┌────────┐
│ Web    │  │ API    │
│ (Vercel)│  │ (Supabase)│
└────────┘  └────┬───┘
                 │
                 ▼
          ┌─────────────┐
          │  PostgreSQL │
          │  (Supabase) │
          └─────────────┘
```

### Appendix B: Data Retention Policy

| Data Type | Retention | Archival | Deletion |
|-----------|-----------|----------|----------|
| Attendance logs | 2 years | After 1 year | After 2 years |
| Location history | 90 days | After 90 days | After 90 days |
| Face photos | 24 hours | N/A | After embedding extraction |
| Face embeddings | Duration of employment | N/A | Upon employee request |
| Payroll records | 7 years | After 2 years | After 7 years |
| Audit logs | 7 years | After 1 year | After 7 years |
| Support tickets | 3 years | After 1 year | After 3 years |
| Analytics events | 1 year | After 6 months | After 1 year |

### Appendix C: Compliance Matrix

| Requirement | Implementation | Evidence |
|-------------|---------------|----------|
| Uzbekistan PDPL | Data localization, consent, deletion | Audit logs, privacy policy |
| GDPR (future) | Data portability, right to erasure | Export functionality, deletion API |
| SOC 2 Type II | Access controls, monitoring, encryption | Penetration test reports, audit trails |
| ISO 27001 (future) | ISMS, risk management | Security documentation |
| Labor Code UZ | Automated compliance checks | Compliance reports, violation logs |

### Appendix D: Monitoring & Alerting

| Metric | Tool | Threshold | Alert Channel |
|--------|------|-----------|---------------|
| API Error Rate | Sentry | >0.1% | Slack #alerts |
| API Latency (p95) | PostHog | >500ms | Slack #alerts |
| Database CPU | Supabase | >80% | Slack #alerts |
| Storage Usage | Supabase | >80% | Slack #alerts |
| Face Auth Success | PostHog | <95% | Slack #alerts |
| Offline Sync Backlog | Custom | >100 records | Slack #alerts |
| Failed Login Attempts | Sentry | >10/min | Slack #security |
| Compliance Violations | Custom | >0 critical | Email + Slack |

---

> **Document Control:**
> - Version: 1.0.0
> - Last Updated: 2026-07-09
> - Next Review: 2026-08-09
> - Owner: Architecture Team
> - Distribution: Internal — Engineering Team

---
*End of System Architecture Document*
