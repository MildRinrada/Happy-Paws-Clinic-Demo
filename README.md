# Happy Paws Clinic — Demo

ระบบจัดการคลินิกสัตวแพทย์ ตั้งแต่หน้าเว็บของคลินิกและการจองนัดออนไลน์ ไปจนถึงหน้าจอพนักงานสำหรับคิว ปฏิทินนัด และทะเบียนลูกค้ากับสัตว์เลี้ยง

repo นี้เป็น**เวอร์ชันสาธิต** ที่เลือกเฉพาะบางส่วนของระบบมาให้ดูทั้งโค้ดฝั่งหน้าเว็บและฝั่ง API

> **English summary** — A full-stack veterinary clinic system (demo subset): public website with online booking verified with a phone one-time code, staff sign-in with TOTP two-factor authentication, a real-time queue board over Server-Sent Events with waiting-room TV displays, an appointment calendar, and the customer & pet register. Built with **Next.js 15 / React 19 / TypeScript / Tailwind CSS 4** and **ASP.NET Core 10 / EF Core 10 / PostgreSQL 17** in a Clean Architecture layout, covered by 364 unit tests and 402 integration tests that run against a real PostgreSQL in Docker.

![หน้าแรกของคลินิก](docs/images/home.png)

## ฟีเจอร์ในเดโมนี้

### 1. หน้าเว็บสาธารณะ

หน้าแรก บริการและราคา ทีมสัตวแพทย์ บทความสุขภาพสัตว์ เกี่ยวกับคลินิก ติดต่อเรา หน้ากรณีฉุกเฉิน (บอกว่าแต่ละสาขาเปิดอยู่ไหมตอนนี้) และเครื่องมือคำนวณตารางวัคซีนจากวันเกิดของน้อง ข้อมูลทุกส่วนอ่านจาก API จริง เช่น กล่อง "ว่างเร็วสุดวันนี้" บนหน้าแรกคำนวณจากตารางเวรของสัตวแพทย์ มี sitemap, robots และ structured data (JSON-LD) สำหรับ SEO

### 2. จองนัดออนไลน์โดยไม่ต้องสมัครสมาชิก

เลือกบริการ → เลือกวันและเวลาที่ว่างจริง → กรอกเบอร์โทร ระบบกันเวลานั้นไว้ 10 นาทีและส่งรหัส OTP → ยืนยันรหัส → เลือกน้องที่มีอยู่หรือเพิ่มน้องตัวใหม่ → จองสำเร็จ

- เบอร์ที่คลินิกเคยบันทึกไว้จะผูกกับประวัติเดิมอัตโนมัติ ไม่สร้างลูกค้าซ้ำ
- กันการจองชนกันที่ระดับฐานข้อมูลด้วย PostgreSQL exclusion constraint คำขอสองรายการที่มาพร้อมกันจองเวลาเดียวกันของหมอคนเดียวกันไม่ได้
- กดยืนยันซ้ำก็ได้นัดเดียว เพราะใช้ `Idempotency-Key`

![หน้าจองนัด](docs/images/booking.png)

### 3. เข้าสู่ระบบพนักงานและคิวแบบเรียลไทม์

- เข้าสู่ระบบด้วยรหัสผ่านและรหัส 6 หลักจากแอป authenticator (TOTP) ลืมรหัสผ่านได้ จัดการ session ของตัวเองได้
- กระดานคิวอัปเดตสดผ่าน Server-Sent Events ออกบัตรคิว walk-in มอบหมายหมอและห้อง เรียก ข้าม ปรับความเร่งด่วน และดูประวัติคิว
- จอทีวีในห้องรอจับคู่ด้วยรหัสตั้งค่าแบบใช้ครั้งเดียว แล้วใช้ token ของจอเอง (เก็บแค่ค่า hash) เห็นแค่เลขคิวและห้อง ไม่เห็นข้อมูลคนไข้

![กระดานคิว](docs/images/queue-board.png)

### 4. ปฏิทินนัด ลูกค้า และสัตว์เลี้ยง

- ปฏิทินรายวันแยกคอลัมน์ตามสัตวแพทย์ สร้างนัด ยืนยัน เลื่อน ยกเลิก และเช็กอินเข้าคิว
- ค้นหาลูกค้าด้วยชื่อ เบอร์ HN หรือชื่อสัตว์ ลงทะเบียนลูกค้าและสัตว์เลี้ยง (ออกเลข HN ให้อัตโนมัติ)
- หน้าสัตว์เลี้ยงมีแถบเตือนการแพ้ยา ผู้ดูแลร่วม แก้ข้อมูล และบันทึกการเสียชีวิต (ยกเลิกนัดที่ค้างอยู่ให้อัตโนมัติ)

![ปฏิทินนัด](docs/images/calendar.png)

## จุดที่น่าสนใจทางเทคนิค

| เรื่อง | ทำอย่างไร |
|---|---|
| สถาปัตยกรรม | Clean Architecture แยก Domain, Application, Infrastructure และ Api หนึ่ง use case หนึ่งโฟลเดอร์ ฝั่งหน้าเว็บแยกตาม feature |
| ความปลอดภัยของ session | เบราว์เซอร์คุยกับ Next.js อย่างเดียว token อยู่ในคุกกี้ httpOnly ที่ JavaScript อ่านไม่ได้ middleware หมุน refresh token ให้ก่อนหน้าเว็บ render |
| สิทธิ์ | ตรวจที่ API ทุกคำขอด้วย scope (`queue:call`, `customer:write`, …) endpoint ที่ลืมใส่สิทธิ์จะถูกล็อกโดยปริยาย scope ที่อ่อนไหวต้องผ่าน 2FA |
| ความถูกต้องของข้อมูล | optimistic concurrency ด้วย `xmin` + `If-Match`, idempotency key, exclusion constraint กันนัดชน, audit log ของการเปลี่ยนแปลงสำคัญ |
| การป้องกันการใช้งานเกิน | rate limit แยกตามผู้ใช้ และจำกัดตาม IP บน endpoint ที่ไม่ต้องเข้าสู่ระบบ เช่น การขอรหัส OTP |
| เรียลไทม์ | SSE จาก ASP.NET Core ผ่าน route handler ของ Next.js ไปถึงกระดานคิวและจอทีวี |
| การทดสอบ | unit test 364 รายการ และ integration test 402 รายการที่บูต API จริงกับ PostgreSQL จริงผ่าน Testcontainers |

## เทคโนโลยี

| ส่วน | เทคโนโลยี | โฟลเดอร์ |
|---|---|---|
| หน้าเว็บ | Next.js 15 (App Router, Server Actions), React 19, TypeScript, Tailwind CSS 4, Zod | `frontend/` |
| API | ASP.NET Core 10, Entity Framework Core 10, FluentValidation | `backend/` |
| ฐานข้อมูล | PostgreSQL 17 | `docker-compose.yml` |
| ทดสอบ | xUnit v3, Testcontainers | `backend/tests/` |

## วิธีรันบนเครื่อง

ต้องมี Docker Desktop, .NET SDK 10 และ Node.js 22 รายละเอียดทีละขั้นอยู่ใน [เริ่มต้นใช้งาน](docs/getting-started.md)

```bash
# 1. ไฟล์ตั้งค่า
cp .env.example .env
cp frontend/.env.example frontend/.env.local

# 2. ฐานข้อมูล
docker compose up -d postgres

# 3. สร้างตาราง เจ้าของคลินิก และข้อมูลตัวอย่าง (ทำครั้งเดียว)
cd backend
dotnet run --project src/HappyPaws.Api -- migrate
dotnet run --project src/HappyPaws.Api -- bootstrap --owner-email owner@happypaws.test --owner-name "เจ้าของคลินิก" --clinic-name "Happy Paws Clinic"
dotnet run --project src/HappyPaws.Api -- seed-staff
dotnet run --project src/HappyPaws.Api -- seed-articles
dotnet run --project src/HappyPaws.Api -- seed-contacts
dotnet run --project src/HappyPaws.Api -- seed-demo

# 4. API (terminal ที่หนึ่ง)
dotnet run --project src/HappyPaws.Api

# 5. หน้าเว็บ (terminal ที่สอง)
cd frontend
npm install
npm run dev
```

เปิด http://localhost:3000 สำหรับหน้าเว็บ และ http://localhost:3000/login สำหรับพนักงาน

- **เข้าสู่ระบบพนักงาน** `bootstrap` พิมพ์รหัสผ่านและ TOTP secret ให้ครั้งเดียว ใส่ secret (หรือ `otpauth://` URI) ในแอป authenticator แล้วใช้รหัส 6 หลักจากแอปตอนเข้าสู่ระบบ
- **ลองจองนัด** เดโมนี้ไม่ได้ต่อผู้ให้บริการ SMS รหัส OTP จะแสดงใน log ของ API ที่รันอยู่ (เฉพาะโหมด Development)
- **`seed-demo`** ใส่เวลาทำการ บริการ 5 รายการ ตารางเวรสัตวแพทย์ 21 วัน ลูกค้าและสัตว์เลี้ยงตัวอย่าง นัดในอีกไม่กี่วัน และคิว walk-in ของวันนี้ รันซ้ำได้โดยไม่เพิ่มข้อมูลซ้ำ ชื่อและเบอร์ทั้งหมดเป็นข้อมูลสมมติ

ทดสอบ: `dotnet test backend/HappyPaws.slnx` (integration test ต้องเปิด Docker ไว้) และฝั่งหน้าเว็บ `npm run typecheck` กับ `npm run lint`

## โครงสร้างโปรเจกต์

```
backend/
  src/HappyPaws.Domain           entity กฎทางธุรกิจ ไม่พึ่ง framework
  src/HappyPaws.Application      use case หนึ่งเรื่องหนึ่งโฟลเดอร์ พร้อม validator และ DTO
  src/HappyPaws.Infrastructure   EF Core, repository, migration, JWT, TOTP, SSE broker, background job
  src/HappyPaws.Api              controller, การยืนยันตัวตนและสิทธิ์, rate limit, คำสั่ง operator
  tests/                         unit test และ integration test
frontend/src/
  app/                           route ของ Next.js แยกกลุ่ม public, auth, staff, display, screen
  features/                      โค้ดตาม feature: api, actions, components, content, lib, types
  components/  lib/              ส่วนกลางที่ใช้ร่วมกัน
docs/                            เอกสารออกแบบ
```

## เอกสาร

| เอกสาร | เนื้อหา |
|---|---|
| [เริ่มต้นใช้งาน](docs/getting-started.md) | รันระบบครั้งแรกทีละขั้น |
| [สถาปัตยกรรม](docs/architecture.md) | ภาพรวม เส้นทางของคำขอ และการตัดสินใจสำคัญ |
| [โครงสร้างโค้ด](docs/code-structure.md) | ชั้นของโค้ด และวิธีเพิ่ม use case หรือหน้าจอใหม่ |
| [ฐานข้อมูล](docs/database.md) | ตาราง ความสัมพันธ์ และ constraint |
| [การอัปเดตสด](docs/realtime.md) | SSE ของกระดานคิวและจอทีวี |
| [การยืนยันตัวตน](docs/authentication.md) และ [สิทธิ์](docs/authorization.md) | token, session, 2FA, scope |
| [ความปลอดภัย](docs/security/README.md) | การป้องกันคำขอ ความลับ และ audit log |
| [ฟีเจอร์](docs/features/README.md) | เอกสารของแต่ละฟีเจอร์ในเดโมนี้ |

## สิทธิ์การใช้งาน

© 2026 สงวนลิขสิทธิ์ โค้ดใน repo นี้เผยแพร่เพื่อแสดงผลงานเท่านั้น ไม่อนุญาตให้นำไปใช้หรือดัดแปลงเพื่อการค้า
