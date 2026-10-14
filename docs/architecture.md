# สถาปัตยกรรม

เอกสารนี้อธิบายว่าระบบประกอบด้วยอะไร คำขอหนึ่งเดินผ่านอะไรบ้าง ข้อมูลเก็บที่ไหน และทำไมจึงออกแบบแบบนี้ สัญญา API ฉบับเต็ม (`API Reference.dc.html`) เป็นของระบบเต็มและไม่ได้อยู่ใน repo เดโมนี้ endpoint ที่เดโมมีดูได้จากเอกสาร OpenAPI ที่ `/v1/openapi/v1.json` ในโหมด Development (ต้องส่ง token) ส่วนว่าเดโมนี้มีหน้าจออะไรบ้างดูที่ [ฟีเจอร์](features/README.md)

## ภาพรวม

```text
เบราว์เซอร์
   │  https, ถือแค่คุกกี้ httpOnly ของหน้าเว็บ (hp_at, hp_rt, hp_branch)
   ▼
หน้าเว็บ Next.js 15 (frontend/, พอร์ต 3000)
   │  server component, server action, route handler /api/queue/stream
   │  แนบ Bearer token แล้วเรียก API จากฝั่งเซิร์ฟเวอร์เท่านั้น
   ▼
API ASP.NET Core 10 (backend/src/HappyPaws.Api, พอร์ต 5080, path base /v1)
   │  controller → handler (Application) → domain → repository (Infrastructure)
   ▼
PostgreSQL 17 ฐานข้อมูลเดียวของคลินิก
```

**หนึ่งคลินิกคือหนึ่ง deployment** ตามที่สัญญาเขียนไว้ว่า "หนึ่งคลินิก = หนึ่ง instance แยกขาด" จึงไม่มี `clinic_id` ใน path ไม่มีคอลัมน์ tenant และไม่มีผู้ดูแลแพลตฟอร์ม การแยกข้อมูลระหว่างคลินิกทำด้วยการแยกเครื่อง ส่วนสาขา (`brn_...`) เป็นแค่ขอบเขตการทำงานภายในคลินิกเดียว

## ส่วนที่ 1: หน้าเว็บ (BFF)

Next.js ทำหน้าที่ 3 อย่าง

1. **แสดงหน้าจอ** หน้าพนักงานเป็น server component ที่อ่านข้อมูลจาก API ใหม่ทุกครั้งที่ render (`app/(staff)/layout.tsx` ตั้ง `dynamic = 'force-dynamic'`) client component มีเฉพาะส่วนที่ต้องโต้ตอบ และรับข้อมูลจาก server component ไม่ดึงเอง
2. **ถือ token แทนเบราว์เซอร์** access token อยู่ในคุกกี้ `hp_at` และ refresh token อยู่ใน `hp_rt` ทั้งคู่เป็น httpOnly script บนหน้าเว็บอ่านไม่ได้ การแก้ข้อมูลทุกอย่างเป็น server action ที่อ่านคุกกี้ แนบ `Authorization: Bearer` แล้วเรียก API
3. **ต่ออายุเซสชันก่อนทุกหน้า** `src/middleware.ts` ทำงานกับ `/login`, `/book`, หน้าพนักงาน (`/queue`, `/appointments`, `/customers`, `/pets`, `/account`) และ `/api/queue/*` ถ้าคุกกี้ `hp_at` หมดแต่ยังมี `hp_rt` จะขอ token คู่ใหม่ เขียนคุกกี้ใหม่ และแก้ header ของคำขอนั้นให้หน้าเห็นคุกกี้ใหม่ทันที

เบราว์เซอร์จึงไม่เคยคุยกับ API ด้วย token หน้าสาธารณะอ่าน API จากฝั่งเซิร์ฟเวอร์ ข้อยกเว้นเดียวคือโลโก้และไอคอนแท็บที่อัปโหลด ซึ่งเบราว์เซอร์โหลดจาก `GET /clinic/logo` และ `GET /clinic/tab-icon` ผ่าน `NEXT_PUBLIC_API_BASE_URL` สองเส้นนี้เป็นสาธารณะ ([contract-extensions.md § 50](contract-extensions.md))

หน้าเว็บซ่อนปุ่มตาม scope ได้ (`src/lib/auth/scopes.ts`) แต่ไม่ใช่ด่านป้องกัน สิทธิ์ทุกอย่างตรวจที่ API รายละเอียดอยู่ใน [การเข้าสู่ระบบ](authentication.md) และ [สิทธิ์](authorization.md)

## ส่วนที่ 2: API

### เส้นทางของคำขอ

ลำดับใน `backend/src/HappyPaws.Api/Program.cs` มีผลกับความถูกต้อง ห้ามสลับโดยไม่เข้าใจเหตุผล

```text
Kestrel
  └─ UsePathBase("/v1")            ตัด /v1 ออก path ที่ไม่มี /v1 ก็ยังผ่าน
       └─ UseExceptionHandler        แปลงทุก exception เป็น error envelope ของสัญญา
            └─ RequestContextMiddleware   ใส่ request id ให้ทุกคำตอบและ log
                 └─ UseCors
                      └─ UseAuthentication      ตรวจ JWT
                           └─ UseRateLimiter        แบ่งตาม subject ของ token ถ้าไม่มี token ใช้ IP
                                └─ UseAuthorization     ต้องเข้าสู่ระบบเป็นค่าตั้งต้น, [RequireScope] ตรวจ scope และ 2FA
                                     └─ IdempotencyMiddleware   เฉพาะ action ที่มี [Idempotent]
                                          └─ controller → handler
```

- rate limiter อยู่หลัง authentication เพราะต้องรู้ว่าใครเรียกก่อน ถ้าอยู่ก่อน ทุกคำขอจะถูกนับตาม IP และทั้งคลินิกที่ออกเน็ตผ่าน IP เดียวจะโดนจำกัดพร้อมกัน
- idempotency อยู่หลัง authorization เพราะ key ผูกกับบัญชี และคำขอที่ไม่มีสิทธิ์ต้องไม่ได้จอง key
- endpoint ที่ไม่ใส่ `[AllowAnonymous]` ต้องเข้าสู่ระบบเสมอ (`FallbackPolicy` ใน `Extensions/AuthorizationExtensions.cs`) ลืมใส่ attribute จึงกลายเป็นปิด ไม่ใช่เปิด
- โหมด Development เปิดเอกสาร OpenAPI ด้วย `MapOpenApi()` (ค่าตั้งต้นคือ `/openapi/v1.json`) ซึ่งไม่ได้ใส่ `AllowAnonymous` จึงต้องมี token เหมือน endpoint อื่น ส่วนโหมดอื่นเปิด HTTPS redirect และ HSTS

### ชั้นของโค้ด

| โปรเจกต์ | หน้าที่ | อ้างอิงได้ |
|---|---|---|
| `HappyPaws.Domain` | entity, value object, state machine, กฎที่อยู่กับข้อมูล | ไม่มี |
| `HappyPaws.Application` | use case (handler), DTO, validator, interface ของสิ่งภายนอก | Domain |
| `HappyPaws.Infrastructure` | EF Core, repository, JWT, TOTP, ที่เก็บไฟล์, SSE broker, งานเบื้องหลัง | Application |
| `HappyPaws.Api` | controller, middleware, auth, OpenAPI, คำสั่ง operator | Application, Infrastructure |

`HappyPaws.Domain.csproj` ไม่มี `PackageReference` เลย Domain จึงพึ่ง ASP.NET Core หรือ EF Core ไม่ได้ Api อ้าง Infrastructure เพื่อเรียก `AddInfrastructure()` ตอนเริ่มเท่านั้น controller ไม่ใช้ type ของ Infrastructure รายละเอียดโฟลเดอร์อยู่ใน [โครงสร้างโค้ด](code-structure.md)

### handler หนึ่งตัวทำอะไร

handler เป็นคลาสธรรมดาที่ลงทะเบียนใน DI และ controller เรียกตรง ไม่มี MediatR ไม่มี service รวมของโมดูล ลำดับในแต่ละ use case ที่เขียนข้อมูลคือ

1. ตรวจ input ด้วย `RequestValidator` (FluentValidation)
2. เปิด `IUnitOfWork.ExecuteInTransactionAsync` แล้ว **โหลดข้อมูลข้างใน callback**
3. ตรวจสิทธิ์ระดับข้อมูล เช่น `BranchGuard`, `PetAccessGuard`, `QueueAccess`
4. `ConcurrencyGuard.Ensure` เทียบ `If-Match` กับ version ที่โหลดมา
5. เรียก method ของ domain ให้เปลี่ยนสถานะ
6. `IAuditTrail.Record` ซึ่งเข้าร่วม transaction เดียวกัน
7. commit แล้วจึงส่งเหตุการณ์ SSE

## ส่วนที่ 3: ข้อมูล

ฐานข้อมูลเดียวคือ PostgreSQL ผ่าน EF Core 10 กับ Npgsql โครงสร้างมาจาก migration ใน `HappyPaws.Infrastructure/Persistence/Migrations/` ไม่มี SQL ที่เขียนมือแยกไว้ กฎบางข้อที่ต้องกันการเขียนพร้อมกันอยู่ในฐานข้อมูลเอง เช่น constraint กันจองเวลาซ้อน และ advisory lock ตอนออกเลขคิวและเลข HN รายละเอียดอยู่ใน [ฐานข้อมูล](database.md)

## ส่วนที่ 4: งานหลัง commit และงานเบื้องหลัง

สิ่งที่ต้องเกิดหลังบันทึกทำใน request เดียวกัน หลัง commit ไม่มีตาราง outbox

- **เหตุการณ์คิว** `IQueueEventStream.Publish` ไม่ throw และไม่รอ ผู้ฟังที่ช้าทำให้การเรียกคิวช้าไม่ได้

งานเบื้องหลังมีตัวเดียวคือ `HousekeepingJob` ซึ่ง `RecurringJobHost` รันทุกชั่วโมง (`Jobs:Housekeeping`) ลบ hold ที่หมดอายุและแถว `idempotency_records` ที่หมดอายุไปแล้วเกินหนึ่งวัน ทั้งสองอย่างไม่มีผลกับความถูกต้อง hold หมดอายุตามเวลาของมันเองอยู่แล้ว ปิดงานทั้งหมดของ instance หนึ่งได้ด้วย `Jobs:Enabled = false`

## ส่วนที่ 5: การอัปเดตสด

กระดานคิวฟัง SSE ที่ `/queue/stream` ผ่าน route handler ของ Next.js เหตุการณ์บอกแค่ว่ามีอะไรเปลี่ยน หน้าเว็บจึงอ่านกระดานใหม่ผ่าน REST เหมือนเดิม รายละเอียดใน [การอัปเดตสด](realtime.md)

## ส่วนที่ 6: บริการภายนอก

| บริการ | สถานะ | โค้ด |
|---|---|---|
| SMS และอีเมล (รหัส OTP และลิงก์รีเซ็ตรหัสผ่าน) | เดโมนี้ไม่มีตัวส่ง ใช้ `LoggingCustomerSignInSenders` เขียนรหัสและลิงก์ลง log เฉพาะเมื่อเปิด `Auth:SignIn:LogUndeliveredSecrets` (เปิดไว้แค่ใน `appsettings.Development.json`) | `Infrastructure/Identity/LoggingCustomerSignInSenders.cs` |
| ที่เก็บไฟล์ | ที่เก็บในเครื่อง (`LocalFileStorage`) ออก URL ที่ลงชื่อแล้วแบบ S3 ดู [contract-extensions.md § 12](contract-extensions.md) | `Infrastructure/Storage/` |

## การตัดสินใจสำคัญ

| เรื่อง | เลือกแบบนี้ | เหตุผล |
|---|---|---|
| รูปแบบระบบ | modular monolith API ตัวเดียว ฐานข้อมูลเดียว | หนึ่งคลินิกหนึ่ง instance ไม่มีเหตุให้แยก service |
| ที่เก็บ token | คุกกี้ httpOnly บนเซิร์ฟเวอร์ Next.js | script ในหน้าเว็บขโมย token ไม่ได้ และ `EventSource` ก็ส่ง header เองไม่ได้อยู่แล้ว |
| การอัปเดตสด | SSE ส่งแค่สัญญาณ แล้วอ่านกระดานใหม่ | กติกาสิทธิ์และลำดับคิวอยู่ที่ API ที่เดียว หน้าจอไม่ต้องเก็บสำเนาคิวเอง |
| ลำดับคิว | เรียงที่ API ใน query เดียว | กระดานที่เคาน์เตอร์กับจอห้องรอต้องตรงกันเสมอ |
| migration | สั่งเองด้วย `migrate` ไม่รันตอนเปิด API | instance ที่ migrate เองตอนเปิดอาจไปเปลี่ยนโครงสร้างกลางวันทำการ |
| งานของผู้ดูแลเครื่อง | คำสั่ง operator ไม่ใช่ endpoint | การสร้างเจ้าของคนแรกหรือรีเซ็ตรหัสผ่านโดยไม่รู้รหัสเดิมต้องไม่มีทางทำผ่าน HTTP |
| version สำหรับ `If-Match` | คอลัมน์ระบบ `xmin` ของ PostgreSQL | ฐานข้อมูลดูแลเอง ไม่มี trigger ไม่มีการบวกเลขด้วยมือ |

## ข้อจำกัดที่รู้อยู่

- รัน API หรือ Next.js มากกว่าหนึ่งตัวไม่ได้ SSE broker (`QueueEventBroker`) และตัวกันการ refresh ซ้ำ (`src/lib/auth/refresh-session.ts`) อยู่ในหน่วยความจำของ process เดียว
- ไม่มีตัวส่ง SMS และอีเมล ตามตารางด้านบน
- ค่าใน `appsettings.json` หมวด `Auth` ที่ใช้จริงมีแค่ `Auth:Jwt` และ `Auth:SignIn` ส่วน `RefreshTokenLifetimeDays`, `RefreshTokenRotation`, `PasswordResetLinkLifetimeMinutes` และ `BookingHoldLifetimeMinutes` ไม่มีโค้ดอ่าน อายุจริงฝังอยู่ใน Domain เช่น `UserSession.Lifetime` 30 วัน
- challenge ที่ได้จาก `POST /auth/staff/login` คือ refresh token ของเซสชันที่ยังไม่ผ่าน 2FA `POST /auth/refresh` ปฏิเสธเซสชันแบบนี้แล้ว แต่การแยก challenge เป็นค่าของตัวเองจะปลอดภัยกว่า ดู [การเข้าสู่ระบบ](authentication.md)

## ลำดับการทำงานสำคัญ

### พนักงานเข้าสู่ระบบด้วยรหัสผ่านและ 2FA จนได้คุกกี้

```mermaid
sequenceDiagram
    autonumber
    participant B as เบราว์เซอร์
    participant NX as Next.js server action
    participant MW as middleware.ts
    participant API as API
    participant DB as PostgreSQL

    B->>NX: ส่งอีเมลและรหัสผ่าน (signIn)
    NX->>NX: ตรวจรูปแบบด้วย zod
    NX->>API: POST /v1/auth/staff/login
    API->>DB: หาบัญชีและตรวจ hash (ไม่มีบัญชีก็ตรวจกับ hash หลอกให้ใช้เวลาเท่ากัน)
    API->>DB: เปิด user_sessions ที่ยังไม่ผ่าน 2FA
    API-->>NX: 200 two_factor_required, challenge, methods totp (ไม่มี token ไม่มีคุกกี้)
    NX-->>B: state ของฟอร์มขั้น second_factor
    B->>NX: ส่งรหัส 6 หลักจากแอป (verifySecondFactor)
    NX->>API: POST /v1/auth/2fa/verify challenge, code
    API->>DB: หาเซสชันจาก hash ของ challenge และตรวจว่าไม่เกิน 5 นาที
    API->>API: ตรวจรหัส TOTP
    API->>DB: ทำเครื่องหมายผ่าน 2FA และหมุน refresh token
    API-->>NX: 200 access_token, expires_at และ Set-Cookie hp_refresh
    NX->>NX: แยก hp_refresh ออกจาก Set-Cookie
    NX-->>B: Set-Cookie hp_at และ hp_rt (httpOnly) แล้ว redirect ไป /queue
    Note over B,MW: 15 นาทีต่อมา คุกกี้ hp_at หมดก่อน token 30 วินาที
    B->>MW: GET /queue พร้อม hp_rt
    MW->>API: POST /v1/auth/refresh พร้อมคุกกี้ hp_refresh
    API->>DB: ตรวจและหมุน refresh token (ตัวเก่าใช้ซ้ำแล้วเซสชันถูกเพิกถอน)
    API-->>MW: token คู่ใหม่
    MW-->>B: เขียนคุกกี้ใหม่ และส่งคำขอต่อให้หน้า queue ด้วยคุกกี้ใหม่
```

### จากเช็กอินถึงเรียกคิว และกระดานคิวอัปเดตสด

ผู้เรียก `check-in` ในภาพคือปุ่มเช็กอินบนปฏิทินนัด (`/appointments`) หรือ client อื่นที่ถือ token ที่มี `appointment:checkin` หรือลูกค้าที่ดูแลสัตว์ตัวนั้น

```mermaid
sequenceDiagram
    autonumber
    participant Q as เบราว์เซอร์ที่เปิดกระดานคิว
    participant NX as Next.js
    participant C as ผู้เรียก check-in
    participant API as API
    participant DB as PostgreSQL
    participant BR as QueueEventBroker

    Q->>NX: GET /queue
    NX->>API: GET /v1/staff/queue?branch=brn_x
    NX-->>Q: หน้ากระดานคิว
    Q->>NX: EventSource /api/queue/stream?branch=brn_x
    NX->>API: GET /v1/queue/stream?branch=brn_x พร้อม Bearer
    API->>API: ตรวจ queue:read และสาขา (BranchGuard)
    API-->>Q: event board.refresh (ผ่าน Next.js)
    C->>API: POST /v1/appointments/{id}/check-in พร้อม Idempotency-Key
    API->>DB: transaction เดียว นัดเป็น CheckedIn, lock เลขคิวของสาขา, ออกบัตรคิว
    API->>BR: หลัง commit Publish ticket.updated
    BR-->>API: ส่งให้ทุกสตรีมของสาขานั้น
    API-->>Q: event ticket.updated ticket_id, branch_id
    Q->>Q: รอ 150 มิลลิวินาทีรวมเหตุการณ์ แล้ว router.refresh()
    Q->>NX: render server component ใหม่
    NX->>API: GET /v1/staff/queue?branch=brn_x
    Q->>NX: กดเรียก callTicketAction ticketId, version
    NX->>API: POST /v1/staff/queue/{id}/call พร้อม If-Match
    API->>DB: บันทึกสถานะ called
    API->>BR: Publish ticket.called
    API-->>NX: 200 ticket พร้อม ETag
    NX->>NX: revalidatePath /queue
    API-->>Q: event ticket.called แล้วหน้าอ่านกระดานใหม่อีกรอบ
```

รายละเอียดของแต่ละขั้นอยู่ใน [คิว](features/queue.md) และ [การนัดหมาย](features/booking-and-appointments.md)

## โค้ดที่เกี่ยวข้อง

| ไฟล์ | หน้าที่ |
|---|---|
| `backend/src/HappyPaws.Api/Program.cs` | ลำดับ middleware และจุดแยกไปคำสั่ง operator |
| `backend/src/HappyPaws.Api/Extensions/` | ตั้งค่า authentication, authorization, rate limit, OpenAPI |
| `backend/src/HappyPaws.Application/DependencyInjection.cs` | ลงทะเบียนโมดูลของ Application |
| `backend/src/HappyPaws.Infrastructure/DependencyInjection.cs` | ลงทะเบียน DbContext, repository และ adapter ทั้งหมด |
| `backend/src/HappyPaws.Infrastructure/Persistence/UnitOfWork.cs` | ขอบเขต transaction และการ retry |
| `frontend/src/middleware.ts` | ต่ออายุเซสชันก่อนทุกหน้า |
| `frontend/src/lib/api/` | ที่เดียวที่เรียก `fetch` ไปหา API |
