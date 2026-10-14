# ข้อมูลและความลับ

ส่วนหนึ่งของ [ความปลอดภัย](README.md)

เอกสารนี้บอกว่าข้อมูลที่ใช้พิสูจน์ตัวตนเก็บอย่างไร ความลับของระบบอยู่ที่ไหน และค่าตั้งค่าตัวไหนมีผลจริง โครงสร้างตารางทั้งหมดอยู่ใน [ฐานข้อมูล](../database.md)

## รหัสผ่าน

ใช้ `PasswordHasher<T>` ของ ASP.NET Core Identity ผ่าน `IdentityPasswordHasher` ใช้เฉพาะตัว hash ไม่ได้ใช้ระบบคุกกี้หรือหน้าจอของ Identity เพราะ contract กำหนด endpoint token เซสชัน และ 2FA ของตัวเอง

- รูปแบบเป็น Identity รุ่น 3 คือ PBKDF2 HMAC-SHA512 100,000 รอบ salt สุ่ม 16 ไบต์ต่อบัญชี ค่าทั้งหมดเก็บในข้อความ hash เอง ค่า hash หลอกใน `StaffLoginHandler` เข้ารหัสค่าชุดนี้ไว้ด้วย
- ถ้าวันหนึ่งเพิ่มจำนวนรอบ hash เก่ายังตรวจผ่าน และถูก hash ใหม่ตอนเข้าสู่ระบบครั้งถัดไป (`SuccessRehashNeeded`)
- เก็บใน `user_accounts.password_hash` บัญชีที่ยังไม่มีรหัสผ่านมีค่าเป็น null
- ยาว 8 ถึง 256 ตัวอักษร ไม่บังคับตัวพิมพ์ใหญ่ ตัวเลข หรือสัญลักษณ์ เพราะกฎแบบนั้นผลักให้คนใช้รหัสที่เดาง่าย ด่านจริงคือ 2FA
- ยังไม่ตรวจกับรายการรหัสผ่านที่รั่วไหล
- รหัสผ่านที่คำสั่ง operator สร้างให้คือ 18 ไบต์สุ่ม (144 บิต) เข้ารหัส base64 แบบปลอดภัยต่อ URL

## Token ที่เก็บเป็น hash

ค่าที่สุ่มยาวพอไม่ต้องใช้ hash ที่ช้า SHA-256 ธรรมดาพอ เพราะไม่มีอะไรให้เดา จุดประสงค์คือสำเนาฐานข้อมูลที่หลุดออกไปต้องไม่ให้เซสชันหรือ token ที่ใช้ได้

| ค่า | สุ่ม | เก็บ | เทียบ |
|---|---|---|---|
| refresh token | 32 ไบต์ | SHA-256 ใน `user_sessions` ทั้งรุ่นปัจจุบันและรุ่นก่อน | ค้นด้วย hash ใน query |
| challenge ของ 2FA | คือ refresh token ของเซสชันที่ยังไม่ผ่าน 2FA | เหมือน refresh token | ค้นด้วย hash |
| รหัส OTP ของลูกค้า | 6 หลัก | SHA-256 ของ "เบอร์:รหัส" ใน `phone_verifications.code_hash` | เทียบ hash เดาผิดได้ 5 ครั้งต่อรหัส อายุ 5 นาที |
| token ในลิงก์รีเซ็ตรหัสผ่าน | 32 ไบต์ | SHA-256 ใน `password_reset_requests.token_hash` | ค้นด้วย hash ใช้ได้ครั้งเดียว อายุ 30 นาที |
| access token | ไม่เก็บ | JWT ลงนาม ตรวจด้วยกุญแจ | ลายเซ็น |
| token ของจอห้องรอ (`hpdsp_`) | 32 ไบต์ | SHA-256 ใน `queue_displays.token_hash` ไม่มี ciphertext ไม่มีที่ไหนแสดงซ้ำ | ค้นด้วย hash แล้ว `FixedTimeEquals` |
| รหัสตั้งจอห้องรอ | 8 ตัวจาก 30 ตัวอักษร | SHA-256 ใน `queue_displays.setup_code_hash` ล้างทิ้งตอนแลกเป็น token หรือตอนยกเลิก | ค้นด้วย hash ใช้ได้ครั้งเดียว อายุ 30 นาที |
| URL อัปโหลดและดาวน์โหลดไฟล์ | ไม่เก็บ | ลงชื่อด้วย HMAC-SHA256 บอกสิทธิ์ key ชนิด ขนาด และเวลาหมดอายุไว้ในตัว | `FixedTimeEquals` |

รหัส OTP มีแค่ล้านแบบ hash จึงกันการเดาไม่ได้ถ้าใครได้สำเนาฐานข้อมูลไป สิ่งที่กันจริงคืออายุ 5 นาที และการใช้ได้ครั้งเดียว

ลิงก์รีเซ็ตรหัสผ่านวาง token ไว้หลัง `#` (`PasswordResetUrlTemplate` เป็น `.../reset-password#token={token}`) เบราว์เซอร์ไม่ส่งส่วนนี้ไปเซิร์ฟเวอร์ token จึงไม่อยู่ใน access log และ header `Referer`

**กุญแจลงชื่อ URL ของไฟล์** อยู่ที่ `Storage:SigningKey` ถ้าไม่ตั้ง คำนวณจากกุญแจ JWT ด้วย HMAC จึงไม่ใช่กุญแจเดียวกัน ใครได้ URL ไปก็โหลดไฟล์ได้จนกว่าจะหมดอายุ เหมือน pre-signed URL ของ S3

**ไฟล์ที่คนไม่เข้าสู่ระบบเปิดได้มีแค่โลโก้ ไอคอนบนแท็บ และรูปพนักงานบนหน้าทีม** ([contract-extensions.md § 50 และ § 32](../contract-extensions.md)) ไม่มี URL ถาวรของไฟล์หรือ bucket สาธารณะ `GET /clinic/logo` และ `GET /clinic/tab-icon` ส่งต่อ (`302`) ไปที่ลิงก์ที่ลงชื่อแล้วอายุหนึ่งชั่วโมงซึ่งสร้างใหม่ทุกครั้ง `GET /team` สร้างลิงก์รูปอายุหนึ่งชั่วโมงทุกครั้งที่อ่าน และสร้างเฉพาะคนที่ตั้งให้แสดงบนเว็บ รูปของคนที่ซ่อนจึงไม่มีลิงก์ที่คนนอกเห็น และรูปที่นำลงแล้วเปิดได้ต่อไม่เกินหนึ่งชั่วโมงสำหรับคนที่ได้ลิงก์ไปก่อน รายชื่อพนักงานฝั่งพนักงานได้ลิงก์อายุ 30 นาที

## ความลับ TOTP

- สุ่ม 20 ไบต์ เข้ารหัส base32 เก็บใน `user_accounts.two_factor_secret`
- ระหว่างลงทะเบียนเองด้วย `POST /me/2fa/enroll` ความลับที่ยังไม่ได้พิสูจน์เก็บใน `user_accounts.pending_two_factor_secret` และถูกล้างเมื่อยืนยันรหัสจากความลับนั้นสำเร็จ
- API ไม่คืนความลับของบัญชีที่ลงทะเบียนแล้วอีกเลย มีเพียงขั้นแรกของ `POST /me/2fa/enroll` ที่คืนความลับที่ยังรอยืนยัน และคำสั่ง operator ที่พิมพ์บนหน้าจอครั้งเดียว

**ทั้งสองคอลัมน์เก็บแบบไม่เข้ารหัส** `UserAccountConfiguration` กำหนดเพียงความยาว 512 ไม่มีตัวแปลงค่า คำอธิบายใน `UserAccount.cs` ที่บอกว่า "Encrypted at rest by the infrastructure layer" ไม่ตรงกับโค้ด ใครได้สำเนาฐานข้อมูลไปจะสร้างรหัส 2FA ของทุกคนได้ ทางแก้ที่เหมาะกับโค้ดชุดนี้คือ ASP.NET Core Data Protection ใส่เป็นตัวแปลงค่าใน configuration ของ EF แล้วเขียน migration ที่เข้ารหัสค่าเดิม

**รหัสสำรอง** บัญชีที่ลงทะเบียน 2FA เองด้วย `POST /me/2fa/enroll` ได้ recovery code 8 รหัส เก็บเป็น SHA-256 ดู [บัญชีของตัวเอง](../features/account.md)

## กุญแจลงนาม JWT

| ค่า | กติกา |
|---|---|
| `Auth:Jwt:SigningKey` | บังคับ ยาวอย่างน้อย 32 ตัวอักษร ตรวจตอนเปิด API (`ValidateDataAnnotations` กับ `ValidateOnStart`) ไม่ผ่านแล้ว API ไม่เปิด |
| `Auth:Jwt:Issuer` | บังคับ ตรวจตอนเปิดเช่นกัน |
| `Auth:Jwt:Audience` | ค่าเริ่มต้น `happypaws-api` |
| อัลกอริทึม | HS256 ทั้งตอนออกและตอนตรวจ ฝั่งตรวจไม่รับอัลกอริทึมอื่น |

- กุญแจเดียวทั้งออกและตรวจ เพราะแต่ละคลินิกเป็นการติดตั้งของตัวเอง ไม่มีผู้ออก token กลาง
- ยังไม่รองรับกุญแจหลายดอก การเปลี่ยนกุญแจทำให้ access token ที่ออกไปแล้วใช้ไม่ได้ทันที แต่ refresh token ยังใช้ได้ เพราะอยู่ในฐานข้อมูล ผู้ใช้จึงได้ token ใหม่ตอน refresh โดยไม่ต้องเข้าสู่ระบบใหม่
- `appsettings.json` ตั้งกุญแจและ issuer เป็นค่าว่าง API ใน environment อื่นนอกจาก `Development` จึงไม่เปิดจนกว่าจะส่งค่าผ่าน environment เช่น `Auth__Jwt__SigningKey`
- `appsettings.Development.json` มีกุญแจ dev อยู่ใน repository พร้อมคำเตือนว่าห้ามใช้นอกเครื่องตัวเอง ค่านี้ถูก `dotnet publish` คัดลอกไปอยู่ใน image ด้วย และ `docker-compose.yml` ตั้ง `ASPNETCORE_ENVIRONMENT` เป็น `Development` เป็นค่าเริ่มต้น ถ้ารัน compose โดยไม่ตั้งค่า กุญแจนี้คือกุญแจที่ใช้จริง

## ความลับอื่นในค่าตั้งค่า

| ค่า | อยู่ที่ | หมายเหตุ |
|---|---|---|
| รหัสผ่าน PostgreSQL | `ConnectionStrings:Postgres` ใน `appsettings.Development.json` (`happypaws`) และ `POSTGRES_PASSWORD` ใน `.env` | ค่าเริ่มต้นของ compose และของ `.env.example` คือ `happypaws` |
| รหัสผ่านของคำสั่ง operator | `--password`, `--owner-password` หรือ `HAPPYPAWS_OPERATOR_PASSWORD` | ใช้ตัวแปร environment เพื่อไม่ให้อยู่ในประวัติคำสั่ง |

- `.gitignore` กัน `.env`, `.env.local`, `.env.*.local`, `*.pfx`, `*.key`
- เดโมนี้ไม่เชื่อมต่อระบบภายนอก จึงไม่มีความลับของผู้ให้บริการในค่าตั้งค่า
- ยังไม่มีการเข้ารหัสระดับแอปพลิเคชันในคอลัมน์ใด รวมถึงความลับ TOTP การเข้ารหัสดิสก์และสำเนาสำรองเป็นหน้าที่ของโครงสร้างพื้นฐานที่ติดตั้ง

## ค่าตั้งค่าที่มีผลจริง

`appsettings.json` มีค่าหลายตัวที่ดูเหมือนตั้งได้ แต่โค้ดไม่ได้อ่าน ค่าจริงเขียนตายตัวในโค้ด แก้ไฟล์ตั้งค่าแล้วจึงไม่มีอะไรเปลี่ยน

| คีย์ | มีโค้ดอ่าน | ค่าที่ใช้จริงอยู่ที่ |
|---|---|---|
| `Auth:Jwt:*` | อ่าน | `JwtOptions` |
| `Auth:RefreshTokenLifetimeDays` (30) | ไม่อ่าน | `UserSession.Lifetime` 30 วัน |
| `Auth:RefreshTokenRotation` (true) | ไม่อ่าน | หมุนทุกครั้งเสมอ |
| `Auth:PasswordResetLinkLifetimeMinutes` (30) | ไม่อ่าน | `PasswordResetRequest.Lifetime` 30 นาที |
| `Auth:SignIn:LogUndeliveredSecrets`, `PasswordResetUrlTemplate` | อ่าน | `SignInDeliveryOptions` |
| `Storage:LocalRoot`, `SigningKey`, `PublicBaseUrl` | อ่าน | `StorageOptions` |
| `Auth:BookingHoldLifetimeMinutes` (10) | ไม่อ่าน | `SlotHold.Lifetime` 10 นาที |
| `RateLimits:PerTokenPerMinute`, `RateLimits:PerDisplayPerMinute` | อ่าน | `RateLimitingExtensions` |
| `RateLimits:OtpPerPhonePer10Minutes` (3) | อ่าน | `OtpSettings` ใช้ใน `RequestOtpHandler` |
| `RateLimits:GuestHoldsPerIpPerHour` (30), `RateLimits:GuestVerifiesPerIpPerHour` (60), `RateLimits:DisplayClaimsPerIpPerHour` (30) | อ่าน | `RateLimitingExtensions` policy `guest-hold` และ `guest-verify` (ส่วนขยาย § 27) และ `display-claim` (ส่วนขยาย § 30) |
| `Cors:AllowedOrigins` | อ่าน | `Program.cs` |
| `Clinic:TimeZone`, `Clinic:DefaultCulture` | อ่าน | `ClinicOptions` |
| `Jobs:Enabled`, `Jobs:StartupDelaySeconds`, `Jobs:Housekeeping:*` | อ่าน | `JobsOptions` |

ถ้าจะให้ค่าที่ไม่ได้อ่านมีผล ต้องผูกเข้า options class ก่อน หรือลบออกจากไฟล์เพื่อไม่ให้คนเข้าใจผิด

## ข้อมูลที่ระบบเก็บซึ่งควรระวัง

| ที่เก็บ | มีอะไร | อยู่นานแค่ไหน |
|---|---|---|
| `user_sessions` | IP (ตอนนี้เป็นของเซิร์ฟเวอร์ Next.js) user agent เวลาใช้ล่าสุด | ไม่ถูกลบ แม้เพิกถอนหรือหมดอายุแล้ว |
| `idempotency_records` | SHA-256 ของ body และ **response เต็ม** แบบ `jsonb` ของคำขอสร้างนัด สร้างบัตรคิว และเช็กอิน | `expires_at` 24 ชั่วโมง `HousekeepingJob` ลบแถวที่เลย `expires_at` ไปหนึ่งวัน |
| `audit_entries` | ใครทำอะไร IP user agent และรายละเอียดเป็น JSON | ไม่ลบ ดู [Audit และความเป็นส่วนตัว](audit-and-privacy.md) |
| `phone_verifications` | เบอร์โทรที่ขอรหัส และ hash ของรหัส | ไม่ลบ แถวที่หมดอายุควรถูกลบด้วยงานเบื้องหลังที่ยังไม่มี |
| ไฟล์ใน `Storage:LocalRoot` | โลโก้ ไอคอนบนแท็บ และรูปพนักงานที่อัปโหลด | ไม่ลบ ไม่ได้เข้ารหัสบนดิสก์ |
| log ของ API | ดูหัวข้อ log ใน [Audit และความเป็นส่วนตัว](audit-and-privacy.md#สิ่งที่อยู่ใน-log) | ขึ้นกับที่ติดตั้ง |

`idempotency_records` คือสำเนาข้อมูลนัดและคิวอีกชุด ถ้าปิด `Jobs:Enabled` หรือ `Jobs:Housekeeping:Enabled` แถวจะไม่ถูกลบเลย

## โค้ด

| ส่วน | ไฟล์ |
|---|---|
| hash รหัสผ่าน | `backend/src/HappyPaws.Infrastructure/Identity/IdentityPasswordHasher.cs` |
| TOTP | `backend/src/HappyPaws.Infrastructure/Identity/TotpService.cs` |
| กุญแจและการออก token | `backend/src/HappyPaws.Infrastructure/Identity/JwtOptions.cs`, `JwtAccessTokenIssuer.cs`, `backend/src/HappyPaws.Infrastructure/DependencyInjection.cs` |
| hash ของ token | `backend/src/HappyPaws.Application/Identity/Sessions/RefreshTokens.cs`, `backend/src/HappyPaws.Domain/Queueing/QueueDisplay.cs` |
| คอลัมน์ของบัญชี | `backend/src/HappyPaws.Infrastructure/Persistence/Configurations/Identity/UserAccountConfiguration.cs` |
| ค่าตั้งค่า | `backend/src/HappyPaws.Api/appsettings.json`, `appsettings.Development.json`, `.env.example`, `docker-compose.yml` |
| idempotency | `backend/src/HappyPaws.Infrastructure/Persistence/Idempotency/`, `backend/src/HappyPaws.Infrastructure/Jobs/HousekeepingJob.cs` |
| รหัส OTP และลิงก์รีเซ็ต | `backend/src/HappyPaws.Application/Identity/CustomerSignIn.cs` (`OneTimeSecrets`), `backend/src/HappyPaws.Domain/Identity/PhoneVerification.cs`, `PasswordResetRequest.cs` |
| URL ของไฟล์ | `backend/src/HappyPaws.Infrastructure/Storage/LocalFileStorage.cs` |
