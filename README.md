# Happy Paws Clinic Demo

ระบบจัดการคลินิกสัตวแพทย์ มีหน้าเว็บของคลินิกพร้อมจองนัดออนไลน์ และหน้าจอพนักงานสำหรับคิว ปฏิทินนัด และทะเบียนลูกค้ากับสัตว์เลี้ยง

repo นี้เป็นเวอร์ชันสาธิต มีเฉพาะบางส่วนของระบบเต็ม ทั้งโค้ดหน้าเว็บและโค้ด API ชื่อ เบอร์โทร และข้อมูลคลินิกทั้งหมดเป็นข้อมูลสมมติ

A veterinary clinic system, demo subset. It has a public website with online booking confirmed by a one-time code sent to the phone, staff sign-in with TOTP two-factor authentication, a live queue board and waiting-room TV screens over Server-Sent Events, an appointment calendar, and the customer and pet register. Built with Next.js 15, React 19, TypeScript and Tailwind CSS 4 on the web side, and ASP.NET Core 10, EF Core 10 and PostgreSQL 17 on the API side, in a Clean Architecture layout. It has 364 unit tests and 402 integration tests that run against a real PostgreSQL in Docker.

![หน้าแรกของคลินิก](docs/images/home.png)

## ฟีเจอร์ในเดโมนี้

### หน้าเว็บสาธารณะ

หน้าแรก บริการและราคา ทีมสัตวแพทย์ บทความสุขภาพสัตว์ เกี่ยวกับคลินิก ติดต่อเรา หน้ากรณีฉุกเฉินที่บอกว่าแต่ละสาขาเปิดอยู่ไหมตอนนี้ และเครื่องมือคำนวณตารางวัคซีนจากวันเกิดของสัตว์เลี้ยง

ทุกหน้าอ่านข้อมูลจาก API เช่น กล่อง "ว่างเร็วสุดวันนี้" บนหน้าแรกคำนวณจากตารางเวรของสัตวแพทย์ มี sitemap, robots และ structured data (JSON-LD) ดูรายละเอียดใน [SEO](docs/seo.md)

### จองนัดออนไลน์โดยไม่ต้องสมัครสมาชิก

1. เลือกบริการ
2. เลือกวันและเวลาที่ว่าง
3. กรอกเบอร์โทร ระบบกันเวลานั้นไว้ 10 นาที และส่งรหัส OTP
4. ใส่รหัส OTP
5. เลือกสัตว์เลี้ยงที่มีอยู่ หรือเพิ่มตัวใหม่
6. ได้นัด

- เบอร์ที่คลินิกบันทึกไว้แล้วผูกกับประวัติเดิม ไม่สร้างลูกค้าซ้ำ
- PostgreSQL exclusion constraint กันนัดชนในฐานข้อมูล สองคำขอที่มาพร้อมกันจองเวลาเดียวกันของสัตวแพทย์คนเดียวกันไม่ได้
- กดยืนยันซ้ำก็ได้นัดเดียว เพราะคำขอมี `Idempotency-Key`

![หน้าจองนัด](docs/images/booking.png)

### เข้าสู่ระบบพนักงานและคิว

- เข้าสู่ระบบด้วยรหัสผ่านและรหัส 6 หลักจากแอป authenticator (TOTP) มีลืมรหัสผ่าน และดูหรือปิด session ของตัวเองได้
- กระดานคิวอัปเดตเองผ่าน Server-Sent Events ออกบัตรคิว walk-in มอบหมายสัตวแพทย์และห้อง เรียกคิว ข้ามคิว ปรับความเร่งด่วน และดูประวัติคิว
- จอทีวีในห้องรอจับคู่ด้วยรหัสตั้งค่าที่ใช้ได้ครั้งเดียว แล้วใช้ token ของจอเอง ฐานข้อมูลเก็บแค่ hash ของ token จอเห็นแค่เลขคิวกับห้อง ไม่เห็นข้อมูลคนไข้

![กระดานคิว](docs/images/queue-board.png)

### ปฏิทินนัด ลูกค้า และสัตว์เลี้ยง

- ปฏิทินรายวันแยกคอลัมน์ตามสัตวแพทย์ สร้างนัด ยืนยัน เลื่อน ยกเลิก และเช็กอินเข้าคิว
- ค้นหาลูกค้าด้วยชื่อ เบอร์โทร HN หรือชื่อสัตว์ ลงทะเบียนลูกค้าและสัตว์เลี้ยง ระบบออกเลข HN ให้
- หน้าสัตว์เลี้ยงมีแถบเตือนการแพ้ยา ผู้ดูแลร่วม แก้ข้อมูล และบันทึกการเสียชีวิต ซึ่งยกเลิกนัดที่ค้างอยู่ให้ด้วย

![ปฏิทินนัด](docs/images/calendar.png)

## การออกแบบ

| เรื่อง | ทำอย่างไร |
|---|---|
| สถาปัตยกรรม | Clean Architecture แยก Domain, Application, Infrastructure และ Api หนึ่ง use case หนึ่งโฟลเดอร์ หน้าเว็บแยกโค้ดตาม feature |
| session | เบราว์เซอร์คุยกับ Next.js อย่างเดียว token อยู่ในคุกกี้ httpOnly ที่ JavaScript อ่านไม่ได้ middleware ต่ออายุ refresh token ก่อนหน้าเว็บ render |
| สิทธิ์ | API ตรวจทุกคำขอด้วย scope เช่น `queue:call` และ `customer:write` endpoint ที่ไม่ได้ระบุสิทธิ์ถูกปฏิเสธเป็นค่าเริ่มต้น scope ที่อ่อนไหวต้องผ่าน 2FA |
| ความถูกต้องของข้อมูล | optimistic concurrency ด้วย `xmin` กับ `If-Match`, idempotency key, exclusion constraint กันนัดชน และ audit log ของการเปลี่ยนแปลงสำคัญ |
| จำกัดการใช้งาน | rate limit ต่อผู้ใช้ และต่อ IP บน endpoint ที่ไม่ต้องเข้าสู่ระบบ เช่น การขอรหัส OTP |
| อัปเดตสด | SSE จาก ASP.NET Core ผ่าน route handler ของ Next.js ไปถึงกระดานคิวและจอทีวี |
| การทดสอบ | unit test 364 รายการ และ integration test 402 รายการที่เปิด API จริงกับ PostgreSQL จริงผ่าน Testcontainers |

## เทคโนโลยี

| ส่วน | เทคโนโลยี | โฟลเดอร์ | พอร์ตปกติ |
|---|---|---|---|
| หน้าเว็บ | Next.js 15 (App Router, Server Actions), React 19, TypeScript, Tailwind CSS 4, Zod 4 | `frontend/` | 3000 |
| API | ASP.NET Core 10, Entity Framework Core 10, FluentValidation | `backend/` | 5080 |
| ฐานข้อมูล | PostgreSQL 17 ใน Docker | `docker-compose.yml` | 5432 |
| ทดสอบ | xUnit v3, Testcontainers | `backend/tests/` | ไม่มี |

## วิธีรันบนเครื่อง

ต้องมี Docker Desktop, .NET SDK 10 และ Node.js 22 ถ้ามี PostgreSQL บนเครื่องใช้พอร์ต 5432 อยู่แล้ว อ่าน [เริ่มต้นใช้งาน](docs/getting-started.md) ก่อน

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

# 4. API (Terminal ที่หนึ่ง)
dotnet run --project src/HappyPaws.Api

# 5. หน้าเว็บ (Terminal ที่สอง)
cd frontend
npm install
npm run dev
```

หน้าเว็บอยู่ที่ http://localhost:3000 และพนักงานเข้าสู่ระบบที่ http://localhost:3000/login

- **เข้าสู่ระบบพนักงาน:** `bootstrap` พิมพ์รหัสผ่านและ TOTP secret ออกมาครั้งเดียว ใส่ secret หรือ `otpauth://` URI ในแอป authenticator แล้วใช้รหัส 6 หลักจากแอปตอนเข้าสู่ระบบ
- **ลองจองนัด:** เดโมไม่ได้ต่อผู้ให้บริการ SMS รหัส OTP จึงไปอยู่ใน log ของ API เฉพาะโหมด Development
- **`seed-demo`:** ใส่เวลาทำการ บริการ 5 รายการ ตารางเวรสัตวแพทย์ 21 วัน ลูกค้าและสัตว์เลี้ยงตัวอย่าง นัดในอีกไม่กี่วัน และคิว walk-in ของวันนี้ รันซ้ำได้ ข้อมูลไม่เพิ่มซ้ำ

ทดสอบ API ด้วย `dotnet test backend/HappyPaws.slnx` (integration test ต้องเปิด Docker ไว้) และตรวจหน้าเว็บด้วย `npm run typecheck` กับ `npm run lint` ในโฟลเดอร์ `frontend` คำสั่งอื่นและปัญหาที่เจอบ่อยอยู่ใน [วิธีรันและพัฒนา](docs/development.md)

## โครงสร้างโปรเจกต์

```
backend/
  src/HappyPaws.Domain           entity และกฎทางธุรกิจ ไม่พึ่ง framework
  src/HappyPaws.Application      use case หนึ่งเรื่องหนึ่งโฟลเดอร์ พร้อม validator และ DTO
  src/HappyPaws.Infrastructure   EF Core, repository, migration, JWT, TOTP, SSE broker, งานเบื้องหลัง
  src/HappyPaws.Api              controller, การยืนยันตัวตนและสิทธิ์, rate limit, คำสั่ง operator
  tests/                         unit test และ integration test
frontend/src/
  app/                           route ของ Next.js แยกกลุ่ม public, auth, staff, display, screen
  features/                      โค้ดตาม feature: api, actions, components, content, lib, types
  components/  lib/              ส่วนกลางที่ใช้ร่วมกัน
docs/                            เอกสาร
```

## เอกสาร

### เริ่มต้น

| เอกสาร | เนื้อหา |
|---|---|
| [เริ่มต้นใช้งาน](docs/getting-started.md) | รันระบบครั้งแรกทีละขั้น |
| [วิธีรันและพัฒนา](docs/development.md) | คำสั่ง operator ตัวแปรแวดล้อม การทดสอบ และปัญหาที่เจอบ่อย |

### การออกแบบ

| เอกสาร | เนื้อหา |
|---|---|
| [สถาปัตยกรรม](docs/architecture.md) | ภาพรวม เส้นทางของคำขอ และการตัดสินใจสำคัญ |
| [โครงสร้างโค้ด](docs/code-structure.md) | ชั้นของโค้ด และวิธีเพิ่ม use case หรือหน้าจอใหม่ |
| [ฐานข้อมูล](docs/database.md) | ตาราง ความสัมพันธ์ constraint transaction และ migration |
| [การอัปเดตสด](docs/realtime.md) | SSE ของกระดานคิวและจอทีวี |
| [การยืนยันตัวตน](docs/authentication.md) | token, session และ 2FA |
| [สิทธิ์](docs/authorization.md) | scope และการตรวจสิทธิ์ที่ API |
| [การออกแบบ UI/UX](docs/ui-ux.md) | หลักการที่หน้าจอทุกหน้าใช้ร่วมกัน |
| [SEO](docs/seo.md) | sitemap, robots, structured data และภาพแชร์ลิงก์ |
| [ความปลอดภัย](docs/security/README.md) | การป้องกันคำขอ ข้อมูลและความลับ audit log และความเป็นส่วนตัว |

### ฟีเจอร์และข้อตกลง

| เอกสาร | เนื้อหา |
|---|---|
| [ฟีเจอร์](docs/features/README.md) | เอกสารของแต่ละฟีเจอร์ในเดโมนี้ |
| [ส่วนขยาย contract](docs/contract-extensions.md) | endpoint และกฎที่เพิ่มจากสัญญา API |
| [ข้อสมมติ](docs/assumptions.md) | จุดกำกวมในสัญญา API และวิธีที่โค้ดตีความ |

เลขข้อในสองเอกสารสุดท้ายตามระบบเต็ม และโค้ดอ้างเลขเหล่านั้น เดโมนี้มีเฉพาะข้อที่ใช้ เลขบางข้อจึงข้ามไป

## สิทธิ์การใช้งาน

© 2026 สงวนลิขสิทธิ์ โค้ดใน repo นี้เผยแพร่เพื่อแสดงผลงานเท่านั้น ไม่อนุญาตให้นำไปใช้หรือดัดแปลงเพื่อการค้า
