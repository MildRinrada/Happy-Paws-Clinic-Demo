# การเข้าสู่ระบบและเซสชัน

เอกสารนี้บอกว่าผู้เรียก API พิสูจน์ตัวตนอย่างไร ได้ token อะไร เซสชันอยู่ได้นานแค่ไหน และหน้าเว็บถือ token อย่างไร ส่วนเรื่องว่าเข้ามาแล้วทำอะไรได้บ้างอยู่ใน [สิทธิ์และการให้สิทธิ์](authorization.md) ภาพรวมความปลอดภัยและข้อจำกัดทั้งหมดอยู่ใน [ความปลอดภัย](security/README.md)

## ใครเข้าสู่ระบบได้ตอนนี้

- **พนักงาน** เข้าสู่ระบบด้วยอีเมล รหัสผ่าน และรหัสจากแอปยืนยันตัวตน (TOTP) ที่หน้า `/login`
- **ลูกค้า** ไม่มีการสมัครเอง บัญชีลูกค้าเกิดตอนจองออนไลน์ที่ `/book` เมื่อยืนยันเบอร์ด้วยรหัส OTP เซสชันที่ได้มีไว้จบการจองเท่านั้น ดู [เซสชันจากการจองออนไลน์](#เซสชันจากการจองออนไลน์) `POST /auth/login` ยังรับลูกค้าด้วยเบอร์กับรหัส OTP หรือรหัสผ่าน แต่เดโมนี้ไม่มีหน้าเว็บของลูกค้า ลูกค้าที่เข้าสู่ระบบที่ `/login` จึงถูกพากลับหน้าแรก
- **จอห้องรอ** ไม่ใช่บัญชี ใช้ token ของจอ (`hpdsp_...`) ที่แลกจากรหัสตั้งจอ ดู [token ของจอห้องรอ](authorization.md#token-ของจอห้องรอ)

เดโมนี้ไม่มีตัวส่ง SMS และอีเมล รหัส OTP และลิงก์รีเซ็ตรหัสผ่านถูกเขียนลง log ของ API เมื่อเปิด `Auth:SignIn:LogUndeliveredSecrets` (เปิดไว้แค่ใน `appsettings.Development.json`)

บัญชีหนึ่งเป็นทั้งพนักงานและลูกค้าได้ตาม contract `ICurrentUser` จึงมี `StaffId` และ `CustomerId` แยกกัน ไม่ใช่ประเภทผู้ใช้ตัวเดียว `SessionIssuer` อ่านทั้ง membership ของพนักงานและเรกคอร์ดลูกค้าที่ผูกกับบัญชีทุกครั้งที่ออก token ไม่ว่าจะเข้าสู่ระบบทางไหน

## Endpoint ที่เกี่ยวข้อง

| Endpoint | สถานะ | ทำอะไร |
|---|---|---|
| `POST /auth/staff/login` | ทำแล้ว | ตรวจอีเมลและรหัสผ่าน คืน challenge หรือ token |
| `POST /auth/2fa/verify` | ทำแล้ว | แลก challenge กับรหัส TOTP หรือ recovery code เป็น token จริง |
| `POST /auth/refresh` | ทำแล้ว | หมุน refresh token และออก access token ใหม่ |
| `POST /auth/logout` | ทำแล้ว | ปิดเซสชันนี้ หรือทุกอุปกรณ์ |
| `GET /me`, `GET /me/capabilities` | ทำแล้ว | ข้อมูลบัญชี membership และ scope |
| `POST /me/password` | ทำแล้ว | เปลี่ยนรหัสผ่านและปิดเซสชันอื่น |
| `GET /me/sessions`, `DELETE /me/sessions/{id}` | ทำแล้ว | รายการอุปกรณ์และสั่งออกทีละเครื่อง |
| `POST /auth/otp/request` | ทำแล้ว | ขอรหัส 6 หลักสำหรับ `POST /auth/login` ไม่เกิน 3 ครั้งต่อเบอร์ใน 10 นาที |
| `POST /auth/login` | ทำแล้ว | เบอร์กับรหัส OTP หรืออีเมลหรือเบอร์กับรหัสผ่าน คืน capabilities หน้า `/login` ใช้เส้นนี้ |
| `POST /auth/password/reset` | ทำแล้ว | ขอลิงก์ แล้วตั้งรหัสใหม่ด้วย token ในลิงก์ ปิดทุกเซสชัน หน้าเว็บคือ `/forgot-password` และ `/reset-password` (token อยู่หลัง `#` ของลิงก์) |
| `POST /me/2fa/enroll` | ทำแล้ว | ลงทะเบียน 2FA ด้วยตัวเอง เรียกสองครั้ง ครั้งแรกส่งรหัสผ่านแล้วได้ความลับ ครั้งที่สองส่งรหัสจากแอปแล้วได้ recovery code 8 รหัส ดู [บัญชีของตัวเอง](features/account.md) |
| `POST /booking/guest/verify` | ทำแล้ว | ยืนยันเบอร์ตอนจองออนไลน์ แล้วออกเซสชันลูกค้า ดู [เซสชันจากการจองออนไลน์](#เซสชันจากการจองออนไลน์) |

ทุก path อยู่ใต้ `/v1` (`app.UsePathBase` ใน `Program.cs`)

## เข้าสู่ระบบพนักงาน

```mermaid
sequenceDiagram
    participant B as เบราว์เซอร์
    participant W as Next.js (server action)
    participant A as API
    B->>W: อีเมล + รหัสผ่าน
    W->>A: POST /auth/staff/login
    A-->>W: two_factor_required + challenge
    W-->>B: ฟอร์มขั้นที่สอง (challenge อยู่ใน state ของฟอร์ม)
    B->>W: รหัส 6 หลัก
    W->>A: POST /auth/2fa/verify
    A-->>W: access_token + Set-Cookie hp_refresh
    W-->>B: คุกกี้ hp_at และ hp_rt (httpOnly) แล้ว redirect ไป /queue
```

แผนภาพนี้เป็นการเข้าสู่ระบบของพนักงาน หน้าเว็บจริงเรียก `POST /auth/login` ซึ่งรับทั้งลูกค้าและพนักงาน (เบอร์โทรหรืออีเมล คู่กับรหัสผ่าน) บัญชีที่มี 2FA ได้ challenge แบบเดียวกัน หลังเข้าสู่ระบบ หน้าเว็บดู `capabilities` ที่ได้คืนมา ถ้ามี `staff_id` ไปหน้าคิว (`/queue`) ถ้าไม่มีไปหน้าแรกของเว็บ (`/`)

กติกาใน `StaffLoginHandler`

- อีเมลถูก trim และทำเป็นตัวพิมพ์เล็กก่อนค้น
- บัญชีที่ไม่มีอยู่ ระบบยังคำนวณ hash กับค่าหลอก (`DecoyVerify`) เวลาตอบจึงใกล้เคียงกับกรณีรหัสผิด
- รหัสผิด บัญชีไม่มี หรือไม่มี membership พนักงานที่ active ทุกกรณีตอบ `401 unauthenticated` ข้อความเดียวกันคือ "อีเมลหรือรหัสผ่านไม่ถูกต้อง"
- ถ้า hash ของรหัสผ่านเป็นรูปแบบเก่า ระบบ hash ใหม่ให้ตอนเข้าสู่ระบบสำเร็จ
- ตรวจรูปแบบก่อน อีเมลยาวไม่เกิน 256 รหัสผ่านยาว 8 ถึง 256 ตัวอักษร ผิดรูปแบบตอบ `422 validation_failed` ไม่ใช่ 401
- บัญชีที่ลงทะเบียน TOTP แล้วได้ `challenge` ไม่มี access token และไม่มีคุกกี้
- บัญชีที่ไม่มี TOTP ได้ token ทันทีพร้อม `two_factor_satisfied: false` ในทางปฏิบัติไม่มีบัญชีแบบนี้ที่เข้าสู่ระบบได้ เพราะ `bootstrap` และ `reset-credentials` ลงทะเบียน TOTP ให้เสมอ ส่วนบัญชีจาก `seed-staff` ไม่มีใครรู้รหัสผ่านจนกว่าจะรัน `reset-credentials` ให้

**ไม่มีการล็อกบัญชีเมื่อใส่รหัสผิดซ้ำ** ด่านเดียวคือ rate limit รวม 600 คำขอต่อนาที ดู [การป้องกันระดับคำขอ](security/request-protection.md#การจำกัดคำขอ)

## การยืนยันสองขั้นตอน

ใช้ TOTP ตาม RFC 6238 เขียนเองใน `TotpService` ไม่ได้ใช้ไลบรารีภายนอก

| ค่า | ใช้จริง |
|---|---|
| ความลับ | 20 ไบต์สุ่ม เข้ารหัส base32 |
| อัลกอริทึม | HMAC-SHA1 รหัส 6 หลัก เปลี่ยนทุก 30 วินาที |
| ช่วงที่ยอมรับ | ช่วงปัจจุบันกับช่วงก่อนและหลังอย่างละ 1 ช่วง (ประมาณบวกลบ 30 วินาที) |
| การเทียบ | `CryptographicOperations.FixedTimeEquals` และคำนวณครบทุกช่วงเสมอ |
| อายุ challenge | 5 นาที (`SessionIssuer.TwoFactorChallengeLifetime`) |

- challenge ที่ใช้แล้วใช้ซ้ำไม่ได้ เพราะการยืนยันสำเร็จหมุน refresh token ของเซสชันทันที
- challenge ที่เกิน 5 นาที ถูกเพิกถอนเซสชันเมื่อมีคนพยายามใช้
- รหัสผิดตอบ 401 ข้อความเดียวกับรหัสผ่านผิด หน้าเว็บเปลี่ยนข้อความเป็น "รหัสยืนยันไม่ถูกต้องหรือหมดอายุ" เอง เพราะรู้ว่าผ่านขั้นรหัสผ่านมาแล้ว

ลงทะเบียน TOTP ได้ 3 ทาง

1. คำสั่ง operator `bootstrap` สำหรับเจ้าของคนแรก
2. คำสั่ง operator `reset-credentials` สำหรับคนที่ทำโทรศัพท์หาย และบัญชีพนักงานตัวอย่างจาก `seed-staff`
3. ลงทะเบียนเองด้วย `POST /me/2fa/enroll` ที่หน้า `/account` ดู [บัญชีของตัวเอง](features/account.md)

ใครต้องผ่าน 2FA ตัดสินจาก scope บน token ไม่ใช่จากชื่อ role ดู [สิทธิ์และการให้สิทธิ์](authorization.md#2fa-เป็นเงื่อนไขของสิทธิ์)

**ช่องว่างที่รู้อยู่ในหัวข้อนี้**

- recovery code มีเฉพาะบัญชีที่ลงทะเบียนเองด้วย `POST /me/2fa/enroll` ดู [บัญชีของตัวเอง](features/account.md)
- รหัส TOTP เดียวกันใช้ซ้ำได้ภายในช่วงที่ยอมรับ ระบบไม่จำว่าช่วงไหนถูกใช้ไปแล้ว
- ไม่จำกัดจำนวนครั้งที่ลองรหัสต่อ challenge มีเพียง rate limit รวม

**challenge แลกผ่าน refresh ไม่ได้** challenge คือ refresh token ดิบของเซสชันที่ยังไม่ผ่านขั้นที่สอง เดิม `RefreshSessionHandler` ไม่ได้ตรวจเรื่องนี้ ใครมี challenge ในมือจึงส่งเป็นคุกกี้ `hp_refresh` ไปที่ `POST /auth/refresh` แล้วได้ access token ด้วยรหัสผ่านอย่างเดียว ตอนนี้ refresh ปฏิเสธเซสชันของบัญชีที่ลงทะเบียน TOTP แต่ยังไม่ผ่านขั้นที่สอง ด้วย 401 โดยไม่ปิดเซสชัน เจ้าของตัวจริงจึงยังกรอกรหัสต่อได้ เทสต์ `A_challenge_cannot_be_refreshed_into_a_session_without_the_second_factor` ใน `StaffAuthTests.cs` ครอบกรณีนี้

## Token และเซสชัน

| สิ่งที่ออก | อายุ | เก็บที่ไหน |
|---|---|---|
| Access token (JWT) | 15 นาที (`Auth:Jwt:AccessTokenLifetimeMinutes` ตั้งได้ 1 ถึง 60) ยอมเวลาคลาดเคลื่อน 30 วินาที | คุกกี้ `hp_at` บนโดเมนหน้าเว็บ |
| Refresh token | 30 วันแบบเลื่อน (`UserSession.Lifetime`) หมุนทุกครั้งที่ใช้ | ค่าจริงอยู่ในคุกกี้ `hp_rt` บนหน้าเว็บ ฐานข้อมูลเก็บเพียง SHA-256 |

Access token ลงนามด้วย HS256 ด้วยกุญแจของคลินิกเอง (`JwtAccessTokenIssuer`) ฝั่งตรวจล็อกอัลกอริทึมไว้ที่ HS256 อย่างเดียว ตรวจ issuer audience และอายุ ค่า claim ที่ใส่คือ

- `sub` รหัสบัญชี และ `sid` รหัสเซสชัน
- `jti` สุ่มใหม่ทุก token ใช้แยก token ที่ออกในวินาทีเดียวกัน
- `stf` รหัสพนักงาน `brn` สาขาที่ประจำ (ซ้ำได้หลายค่า) และ `scope` ทุก scope ที่ role ให้ (ซ้ำได้หลายค่า)
- `amr_2fa` มีค่า `"1"` ใส่เฉพาะเมื่อเซสชันผ่านขั้นที่สองแล้ว
- `cus` รหัสลูกค้า ใส่เมื่อบัญชีผูกกับเรกคอร์ดลูกค้า และได้ scope `portal` มาด้วย

ชื่อ claim อยู่ที่ `ClinicClaimTypes` และ `AuthenticationExtensions` ปิดการแปลงชื่อ claim อัตโนมัติของ ASP.NET Core เพราะถ้าเปิดไว้ `CurrentUser` จะหา `sub` ไม่เจอและได้ผู้เรียกที่ไม่มีตัวตนโดยไม่มี error ใดเตือน

### เซสชันเป็นแถวในฐานข้อมูล

เซสชันหนึ่งคืออุปกรณ์หนึ่ง (`UserSession`) contract ให้แสดงรายการและเพิกถอนทีละเครื่องได้ จึงต้องเป็นแถว ไม่ใช่ token ลอย ๆ

- เก็บ hash ของ refresh token ปัจจุบัน และ hash ของตัวก่อนหน้าหนึ่งรุ่น
- เก็บ user agent (ตัดที่ 256 ตัวอักษร) IP เวลาใช้ล่าสุด และสถานะ 2FA
- ทุกครั้งที่หมุน อายุเลื่อนออกไปอีก 30 วัน อุปกรณ์ที่ใช้อยู่จึงไม่หลุด ส่วนอุปกรณ์ที่ทิ้งไว้หมดอายุเอง

**ตรวจจับ refresh token ถูกขโมย** ถ้ามีคนส่ง refresh token ที่ถูกหมุนไปแล้ว แปลว่ามีสองฝ่ายถือค่าเดียวกัน ระบบแยกไม่ได้ว่าฝ่ายไหนเป็นเจ้าของ จึงปิดทั้งเซสชัน (`RevokeForTokenReuse`) ทั้งสองฝ่ายต้องเข้าสู่ระบบใหม่ token ที่ไม่ตรงกับทั้งสองรุ่นถือว่าปลอม ตอบ 401 โดยไม่มีอะไรให้เพิกถอน

**refresh ตรวจบัญชีทุกครั้ง** เซสชันที่เกิดก่อน `CredentialsInvalidatedAt` ถูกเพิกถอนตอน refresh และตอบ 401 scope ใหม่จาก role ก็มีผลตอน refresh เพราะ `SessionIssuer` ประกอบ claim ชุดเดียวกันทั้งตอนเข้าสู่ระบบ ยืนยัน 2FA และ refresh

### คุกกี้ refresh ของ API

`RefreshTokenCookie` ตั้งคุกกี้ `hp_refresh` แบบ `HttpOnly; SameSite=Strict` path คือ `/v1/auth` และเป็น `Secure` เมื่อไม่ใช่ environment `Development` `POST /auth/refresh` อ่านค่าจากคุกกี้นี้เท่านั้น ไม่อ่านจาก body และ body ของการเข้าสู่ระบบไม่มี refresh token เลย (มีเทสต์ตรวจ)

### ออกจากระบบและจัดการอุปกรณ์

- `POST /auth/logout` เพิกถอนเซสชันของคุกกี้นั้น ถ้า `all_devices: true` ปิดเซสชันอื่นของบัญชีด้วย ตอบ 204 เสมอแม้เซสชันไม่มีอยู่แล้ว และล้างคุกกี้ทุกครั้ง
- `GET /me/sessions` แสดงเซสชันที่ยังไม่ถูกเพิกถอน พร้อมธงว่าตัวไหนคือเครื่องปัจจุบัน
- `DELETE /me/sessions/{id}` ของคนอื่นตอบ 404 ไม่ใช่ 403 จึงใช้เดาว่ารหัสเซสชันไหนมีอยู่ไม่ได้
- `POST /me/password` ต้องใส่รหัสเดิม รหัสใหม่ยาว 8 ถึง 256 และห้ามซ้ำรหัสเดิม สำเร็จแล้วปิดเซสชันอื่นทั้งหมดใน transaction เดียว

จากการอ่านโค้ด การเปลี่ยนรหัสผ่านตั้ง `CredentialsInvalidatedAt` เป็นเวลาปัจจุบัน ส่วนเซสชันของเครื่องที่เปลี่ยนมี `LastUsedAt` เก่ากว่านั้น เครื่องนี้จึงน่าจะถูกออกจากระบบด้วยตอน refresh ครั้งถัดไป ยังไม่มีเทสต์ของ `POST /me/password`

### การเปลี่ยนแปลงมีผลเมื่อไร

API ไม่ตรวจเซสชันในฐานข้อมูลทุกคำขอ ตรวจเพียงลายเซ็นและอายุของ access token สิ่งที่เปลี่ยนจึงมีผลกับ access token ที่ออกไปแล้วเมื่อมันหมดอายุ

| เหตุการณ์ | refresh ครั้งถัดไป | access token ที่ออกไปแล้ว |
|---|---|---|
| เปลี่ยน scope ของ role | ได้ scope ชุดใหม่ | ถือ scope ชุดเดิมจนหมดอายุ ไม่เกิน 15 นาทีกับอีก 30 วินาที |
| เปลี่ยนรหัสผ่าน หรือ `reset-credentials` | ถูกปฏิเสธ | ใช้ได้ต่อจนหมดอายุ |
| สั่งออกเครื่องอื่น | ถูกปฏิเสธ | ใช้ได้ต่อจนหมดอายุ |

ทุก token มี `jti` อยู่แล้ว ถ้าวันหนึ่งต้องการให้มีผลทันที ทำรายการ token ต้องห้ามหรือตรวจ `sid` กับฐานข้อมูลได้โดยไม่ต้องเปลี่ยนรูปแบบ token

## หน้าเว็บเป็น BFF

เบราว์เซอร์ไม่ถือ token เลย ทั้ง access token และ refresh token อยู่ในคุกกี้ httpOnly บนโดเมนของหน้าเว็บ มีเพียงเซิร์ฟเวอร์ Next.js ที่อ่านได้

| คุกกี้ | เก็บอะไร | ตั้งค่า |
|---|---|---|
| `hp_at` | access token | `httpOnly`, `SameSite=Lax`, `path=/`, อายุเท่าที่ token เหลือลบ 30 วินาที |
| `hp_rt` | refresh token (ค่าเดียวกับ `hp_refresh` ของ API) | `httpOnly`, `SameSite=Lax`, `path=/`, อายุ 30 วัน |
| `hp_signed_in` | ค่า `1` เท่านั้น บอกว่าเบราว์เซอร์นี้ล็อกอินอยู่ | **ไม่เป็น** `httpOnly`, `SameSite=Lax`, `path=/`, อายุ 30 วัน เขียนและล้างพร้อมสองตัวบน |

`hp_signed_in` ไม่ใช่ข้อมูลยืนยันตัวตนและไม่ให้สิทธิ์อะไร มีไว้ให้หน้าสาธารณะซึ่งเป็นหน้า static เปลี่ยนปุ่ม "เข้าสู่ระบบ" เป็น "บัญชีของฉัน" ในเบราว์เซอร์ได้ โดยไม่ต้องอ่าน session จริง

ทุกตัวเป็น `Secure` เมื่อ `NODE_ENV=production` ที่เลือก `Lax` แทน `Strict` เพราะลิงก์เข้าคอนโซลจากอีเมลจะไม่พาคุกกี้ไปถ้าเป็น `Strict` การเขียนข้อมูลทำผ่าน server action ซึ่ง Next.js ตรวจ origin ให้เอง

- **เข้าสู่ระบบ** เป็น server action (`features/authentication/actions/sign-in.ts`) เรียก API สองขั้น แล้วเขียนคุกกี้เอง หน้าเว็บได้เพียง redirect ระหว่างสองขั้น `challenge` อยู่ใน state ของ `useActionState` ซึ่งส่งไปถึงเบราว์เซอร์ด้วย
- **ทุกคำขอที่ต้องยืนยันตัวตนทำฝั่งเซิร์ฟเวอร์** `staffApi()` ใน `lib/api/server-client.ts` อ่าน `hp_at` แล้วใส่ `Authorization: Bearer` ไม่มี component ใดเรียก API จากเบราว์เซอร์
- **ต่ออายุใน middleware** (`src/middleware.ts`) เมื่อ `hp_at` หมดแต่ยังมี `hp_rt` จะเรียก `POST /auth/refresh` เขียนคุกกี้ใหม่ และแก้ header `cookie` ของคำขอนั้นให้หน้าที่กำลัง render เห็นค่าใหม่ ไม่มีคุกกี้ทั้งคู่ หน้าเว็บถูกพาไป `/login` ส่วน `/api/*` ได้ 401 ยกเว้น `/login` และ `/book` ที่เปิดได้โดยไม่มีเซสชัน
- **refresh พร้อมกันหลายคำขอทำครั้งเดียว** (`lib/auth/refresh-session.ts`) เพราะการ refresh ซ้ำด้วยค่าเดิมคือสัญญาณขโมยและจะปิดเซสชัน ระบบจับคำขอที่ใช้ refresh token เดียวกันรวมกัน และคืนผลเดิมให้คำขอที่มาตามภายใน 20 วินาที ข้อมูลนี้อยู่ในหน่วยความจำของ process จึงใช้ได้กับเซิร์ฟเวอร์ Next.js ตัวเดียว
- **middleware จับเฉพาะ path ที่ระบุ** คือ `/login`, `/book`, `/queue/:path*`, `/appointments/:path*`, `/customers/:path*`, `/pets/:path*`, `/account/:path*`, `/api/queue/:path*` หน้าพนักงานใหม่ต้องเพิ่มใน `matcher` ไม่อย่างนั้นจะดูเหมือนออกจากระบบเมื่อ `hp_at` หมดอายุ
- **กลับไปหน้าที่ตั้งใจไป** middleware ที่พาคนไม่มี session ไป `/login` จะแนบ `?next=` เป็นหน้าที่เขากำลังจะเปิด หลังล็อกอินจะกลับไปหน้านั้น ถ้า `destinationFor` ตรวจแล้วผ่าน คือต้องเป็น path ในเว็บนี้ (ไม่ใช่ `//host` หรือ URL เต็ม) และเป็นหน้าที่บัญชีใช้ได้ หน้า `/book` ต้องเป็นลูกค้า หน้าอื่นต้องเป็นพนักงาน ถ้าไม่ผ่านจะไปหน้าแรกของบัญชีนั้น
- **คนที่ล็อกอินอยู่แล้วเปิด `/login`** middleware ไม่พาไปไหน หน้า `/login` ถาม `GET /me` เองแล้วพาพนักงานไป `/queue` และลูกค้าไปหน้าแรก (`/`) ถ้าให้ middleware พาไป `/queue` ตายตัว ลูกค้าจะวนกลับมาหน้าเข้าสู่ระบบไม่จบ บัญชีที่ไม่เป็นทั้งสองอย่างจะอยู่ที่หน้า `/login`
- **สตรีมคิว** `EventSource` ส่ง header ไม่ได้ เบราว์เซอร์จึงต่อกับ `app/api/queue/stream/route.ts` บนโดเมนตัวเอง แล้ว route นี้ใส่ bearer token และส่งสตรีมของ API ต่อ token จึงไม่อยู่ใน URL ดู [Realtime](realtime.md)
- **ออกจากระบบ** เรียก `POST /auth/logout` แล้วล้างคุกกี้ทั้งสองไม่ว่า API ตอบอะไร

## เซสชันจากการจองออนไลน์

หน้าจอง `/book` ไม่ต้องสมัครก่อน ([ส่วนขยาย § 27](contract-extensions.md)) `POST /booking/guest/start` จองเวลาไว้และส่งรหัส OTP ไปที่เบอร์ แล้ว `POST /booking/guest/verify` รับรหัสนั้นพร้อมชื่อและการติ๊กรับประกาศความเป็นส่วนตัว

- รหัสถูกแล้วระบบหาบัญชีจากเบอร์ เบอร์ที่ยังไม่มีบัญชีได้บัญชีลูกค้าใหม่ เบอร์ที่ตรงกับเรกคอร์ดลูกค้าที่เคาน์เตอร์มีอยู่แล้วถูกผูกกับเรกคอร์ดนั้น (`CustomerRecordLinker`)
- จากนั้นออกเซสชันแบบเดียวกับการเข้าสู่ระบบ access token อยู่ใน body และ refresh token อยู่ในคุกกี้ `hp_refresh` token มี `cus` และ scope `portal`
- server action (`features/booking/actions/guest-booking-actions.ts`) เขียนคุกกี้ `hp_at`, `hp_rt` และ `hp_signed_in` ชุดเดียวกับหน้าเข้าสู่ระบบ token ไม่ถึงเบราว์เซอร์
- เซสชันนี้มีไว้จบการจองเท่านั้น คือเส้นที่ต้องมี scope `portal` ได้แก่ `POST /booking/holds`, `GET /portal/appointment-types` และ `POST /portal/appointments`
- เบอร์ของพนักงาน และบัญชีที่มี 2FA ถูกปฏิเสธด้วย `409 contact_taken` เพราะรหัส OTP พิสูจน์ได้แค่เบอร์ ไม่ใช่รหัสผ่านหรือแอปยืนยันตัวตน บัญชีเหล่านี้ต้องเข้าสู่ระบบที่ `/login`

## เจ้าของคนแรกและการกู้บัญชี

ไม่มี endpoint ใดสร้างบัญชีพนักงาน เจ้าของคนแรกมาจากคำสั่ง `bootstrap` ที่รันบนเครื่องเซิร์ฟเวอร์ (`Operator/OperatorCommands.cs`) คนที่ทำโทรศัพท์หายใช้ `reset-credentials` พนักงานตัวอย่างจาก `seed-staff` ได้รหัสผ่านสุ่มที่ถูกทิ้งไปและไม่มี 2FA จึงเข้าสู่ระบบไม่ได้จนกว่าจะรัน `reset-credentials` ให้

- ทั้งสองคำสั่งตั้งรหัสผ่าน (สร้างให้ 18 ไบต์สุ่มถ้าไม่ระบุ) และลงทะเบียน TOTP ใหม่ แล้วพิมพ์ค่าบนหน้าจอครั้งเดียว ไม่เขียนลง log
- ส่งรหัสผ่านผ่าน `HAPPYPAWS_OPERATOR_PASSWORD` แทน `--password` ได้ เพื่อไม่ให้อยู่ในประวัติคำสั่ง
- `reset-credentials` เพิกถอนทุกเซสชันของบัญชีนั้น และบันทึก `auth.credentials_reset`
- ไม่มี endpoint ใดทำสองเรื่องนี้ได้ วิธีใช้อยู่ใน [การพัฒนาและคำสั่ง](development.md)

## โค้ด

| ส่วน | ไฟล์ |
|---|---|
| ตรวจ JWT และคำตอบ 401 | `backend/src/HappyPaws.Api/Extensions/AuthenticationExtensions.cs` |
| อ่านผู้เรียกจาก token | `backend/src/HappyPaws.Api/Http/CurrentUser.cs`, `backend/src/HappyPaws.Application/Common/Abstractions/ClinicClaimTypes.cs` |
| คุกกี้ refresh ของ API | `backend/src/HappyPaws.Api/Http/RefreshTokenCookie.cs` |
| endpoint การเข้าสู่ระบบ | `backend/src/HappyPaws.Api/Controllers/Auth/`, `backend/src/HappyPaws.Api/Controllers/Account/` |
| use case | `backend/src/HappyPaws.Application/Identity/` (`StaffLogin`, `VerifyTwoFactor`, `RefreshSession`, `Logout`, `ChangePassword`, `ManageSessions`, `Sessions`, `ResetCredentials`, `RequestOtp`, `Register`, `Login`, `ResetPassword`) |
| เซสชันจากการจองออนไลน์ | `backend/src/HappyPaws.Api/Controllers/Public/GuestBookingController.cs`, `backend/src/HappyPaws.Application/Appointments/GuestBooking/`, `frontend/src/features/booking/actions/guest-booking-actions.ts` |
| ตัวส่งรหัส OTP และลิงก์รีเซ็ต | `backend/src/HappyPaws.Infrastructure/Identity/LoggingCustomerSignInSenders.cs` |
| บัญชีและเซสชัน | `backend/src/HappyPaws.Domain/Identity/UserAccount.cs`, `UserSession.cs` |
| ออก token, TOTP, hash รหัสผ่าน | `backend/src/HappyPaws.Infrastructure/Identity/` |
| คำสั่ง operator | `backend/src/HappyPaws.Api/Operator/OperatorCommands.cs`, `backend/src/HappyPaws.Application/Identity/OperatorCredentials.cs` |
| หน้าเว็บ | `frontend/src/middleware.ts`, `frontend/src/lib/auth/`, `frontend/src/lib/api/auth-transport.ts`, `frontend/src/features/authentication/` |
| เทสต์ | `backend/tests/HappyPaws.IntegrationTests/Api/Identity/`, `AuthChainTests.cs` |
