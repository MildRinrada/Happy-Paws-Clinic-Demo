# Audit และความเป็นส่วนตัว

ส่วนหนึ่งของ [ความปลอดภัย](README.md)

คลินิกถือข้อมูลติดต่อของคนและข้อมูลสุขภาพของสัตว์ ในประเทศไทยจึงอยู่ภายใต้ PDPA เอกสารนี้บอกว่าระบบเก็บหลักฐานอะไรไว้ให้คลินิกพิสูจน์ได้ว่าใครทำอะไร ลูกค้ายินยอมอะไรตอนจอง และอะไรถูกเขียนลง log เหตุผลที่รายการ audit เป็นส่วนขยายของ contract อยู่ใน [ส่วนขยาย contract § 5](../contract-extensions.md)

## Audit log

### แถวหนึ่งเก็บอะไร

ตาราง `audit_entries` (`AuditEntry`) แถวหนึ่งตอบคำถาม "ใคร ทำอะไร กับข้อมูลไหน เมื่อไร จาก IP ใด"

| ช่อง | ที่มา |
|---|---|
| `action`, `resource_type`, `resource_id` | use case บอก ต้องเป็นค่าใน `AuditActions` และ `AuditResources` |
| `actor_user_id`, `actor_staff_id`, `actor_customer_id` | `AuditTrail` อ่านจาก token ของผู้เรียกเอง |
| `branch_id`, `pet_id` | use case บอก `pet_id` แยกเก็บเพื่อให้กรองรายสัตว์ได้ |
| `ip_address`, `user_agent` (ตัดที่ 400), `request_id` | อ่านจากคำขอ |
| `details_json` | รายละเอียดเฉพาะเรื่อง เช่น ค่าก่อนและหลัง เหตุผล |
| `occurred_at` | นาฬิกาของระบบ |

**use case ส่งผู้กระทำเองไม่ได้** `IAuditTrail` รับเพียง `AuditEvent` ซึ่งไม่มีช่องผู้กระทำ ผู้กระทำ IP และ request id ถูกเติมโดย `AuditTrail` จากผู้เรียกปัจจุบัน handler จึงบันทึกผู้กระทำผิดคนไม่ได้

**IP ที่บันทึกตอนนี้เป็นของเซิร์ฟเวอร์ Next.js** เพราะผู้ใช้ทุกคนเรียก API ผ่าน BFF และ API ไม่อ่าน `X-Forwarded-For` คำถาม "จาก IP ใด" จึงยังตอบไม่ได้จริง

### กติกาของตาราง

- **เขียนพร้อมการเปลี่ยนแปลง** `Record` เข้าร่วม transaction ที่เปิดอยู่ ถ้าการเปลี่ยนแปลง rollback แถว audit ก็หายไปด้วย เพราะไม่มีอะไรเกิดขึ้นจริง
- **ชื่อ action ต้องอยู่ในรายการ** `AuditEntry.Write` โยน `unknown_audit_action` ถ้าชื่อไม่อยู่ใน `AuditActions.All` พิมพ์ผิดจึงไม่กลายเป็นหมวดใหม่ที่ไม่มีใครค้น
- **ไม่มี foreign key** ไปยังแถวที่อ้างถึง แถว audit ต้องอยู่รอดแม้ข้อมูลต้นทางถูกลบ cascade จะลบหลักฐาน restrict จะขวางการลบที่ชอบด้วยกฎหมาย
- **เพิ่มได้อย่างเดียวในระดับโค้ด** `AuditEntry` ไม่มีเมธอดแก้ไขเลย แต่ฐานข้อมูลไม่มี trigger หรือสิทธิ์แยกที่กัน `UPDATE` และ `DELETE` บัญชีฐานข้อมูลของแอปแก้แถวได้
- **ไม่ลบ** ไม่มีระยะเวลาเก็บ และไม่มีงานส่งออก

### อะไรต้องถูกบันทึก

contract มี endpoint อ่าน audit แต่ไม่ได้บอกว่าต้องเขียนอะไร รายการจึงอยู่ใน `Domain/Auditing/AuditActions.cs` ไฟล์เดียว เกณฑ์มีสองข้อ คือ **แตะข้อมูลส่วนบุคคลหรือข้อมูลสุขภาพ** หรือ **เปลี่ยนว่าใครทำอะไรได้** บวกงานคลินิกที่มีผลเรื่องเงินหรือหน้าที่ดูแลผู้ป่วย

| หมวด | action |
|---|---|
| การเปลี่ยนข้อมูลสุขภาพ | `pet.allergy_recorded`, `pet.marked_deceased`, `pet.deceased_undone`, `pet.created`, `pet.updated` |
| ข้อมูลส่วนบุคคล | `customer.created` |
| เปลี่ยนว่าใครทำอะไรได้ | `auth.registered` (ลูกค้าได้บัญชีตอนจองโดยไม่ต้องสมัครก่อน), `auth.password_reset` (ตั้งรหัสใหม่จากลิงก์), `auth.credentials_reset`, `pet.access_granted`, `pet.access_revoked`, `clinic.bootstrapped`, `staff.public_profile_updated`, `staff.seeded`, `account.profile_updated`, `auth.two_factor_enrolled`, `auth.recovery_code_used`, `schedule.shifts_created`, `role.created`, `role.permissions_replaced`, `queue.display_created`, `queue.display_claimed`, `queue.display_revoked` (token ของจอห้องรอ ส่วนขยาย § 30) |
| งานที่มีผลเรื่องเงินหรือการดูแล | `appointment.cancelled`, `queue.priority_changed`, `service.pricing_changed`, `branch.updated` (ชื่อ ที่อยู่ หรือห้องตรวจของสาขา ส่วนขยาย § 51) |

สิ่งที่ยังไม่ครบ

| เรื่อง | สถานะ |
|---|---|
| การเข้าสู่ระบบ การเปลี่ยนรหัสผ่าน และการสั่งออกเครื่อง | ยังไม่มีโค้ดเขียน จึงไม่อยู่ใน audit log |
| `appointment.cancelled` | เขียนเฉพาะตอนยกเลิกนัดอัตโนมัติเมื่อสัตว์เสียชีวิต `POST /appointments/{id}/cancel` ไม่เขียน มีเพียง log ระดับ Information |

แถวที่ไม่มีผู้กระทำโดยตั้งใจ คือ `clinic.bootstrapped`, `auth.credentials_reset` และ `staff.seeded` (มาจากคำสั่งบนเซิร์ฟเวอร์) กับ `queue.display_claimed` (ทีวีไม่มีคนเข้าสู่ระบบ) แถวเหล่านี้โยงกลับด้วย `resource_id` และ `details_json` แทน เช่น `clinic.bootstrapped` เก็บรหัสบัญชีและอีเมลของเจ้าของ `queue.display_claimed` เก็บชื่อจอ

สิ่งที่ตั้งใจไม่บันทึก และเขียนเหตุผลไว้ข้างรายการ

- การค้นหาหรือเปิดข้อมูลลูกค้า พนักงานเคาน์เตอร์เปิดหลายสิบคนต่อชั่วโมง ถ้าบันทึกทุกครั้ง แถวที่สำคัญจะจมหาย

### อ่าน audit log

| Endpoint | scope | ตัวกรอง |
|---|---|---|
| `GET /staff/audit-logs` | `audit:read` | `action`, `resource_type`, `resource_id`, `pet_id`, `actor_user_id`, `from`, `to`, `limit`, `cursor` |
| `GET /staff/audit-logs/access` | `audit:read` | เฉพาะ action กลุ่มการเปิดดูข้อมูลสุขภาพ (`AuditActions.AccessActions`) กรองด้วย `pet_id`, `actor_user_id`, `from`, `to` |

- เรียงใหม่สุดก่อน แบ่งหน้าด้วย cursor
- ผู้อ่านที่ผูกสาขาเห็นเฉพาะแถวของสาขาตัวเอง แถวที่ไม่มีสาขา (เช่น การสร้าง role การลงทะเบียน 2FA) ผู้ถือ `audit:read` ทุกคนเห็น
- เดโมนี้ไม่มี endpoint ใดเขียน action กลุ่มการเปิดดู `GET /staff/audit-logs/access` จึงตอบรายการว่าง
- ตาม role ตั้งต้น มีเพียง `clinic_owner` และ `clinic_admin` ที่ถือ `audit:read`

## ความยินยอม

การจองโดยไม่ต้องสมัครก่อนที่ `/book` มีช่องติ๊ก "ฉันยินยอมให้คลินิกเก็บข้อมูลที่กรอกนี้ และติดต่อเรื่องนัดและการดูแลน้อง" ในขั้นกรอกรหัส API บังคับที่ `POST /booking/guest/verify` ถ้า `accept_privacy_notice` ไม่เป็น `true` ตอบ `422 validation_failed` ที่ช่อง `accept_privacy_notice` ข้อความ "กรุณายอมรับประกาศความเป็นส่วนตัวก่อนจอง" ทุกครั้ง แม้เบอร์นั้นมีบัญชีอยู่แล้ว (มีเทสต์)

- การตรวจนี้ทำก่อนใช้รหัส OTP คำขอที่ไม่ติ๊กจึงไม่ทำให้รหัสถูกใช้ไป
- ระบบไม่เก็บการติ๊กเป็นแถวของตัวเอง หลักฐานที่มีคือแถว audit `auth.registered` (`via` เป็น `guest_booking`) ซึ่งเขียนเฉพาะคำขอที่ผ่านการตรวจนี้ และเฉพาะตอนที่บัญชีได้ประวัติลูกค้าครั้งแรก
- เดโมนี้ไม่มีสมุดบันทึกความยินยอมและไม่มีช่องทางยื่นคำขอเรื่องข้อมูลส่วนบุคคล ระยะเวลาเก็บข้อมูลแยกตามประเภทเป็นนโยบายที่ที่ปรึกษากฎหมายของคลินิกต้องกำหนด

## สิ่งที่อยู่ใน log

log ถูกส่งต่อ ทำสำเนา และเก็บด้วยกติกาที่ต่างจากฐานข้อมูล จึงไม่ควรมีข้อมูลสุขภาพ ตอนนี้เป็นแบบนี้

| แหล่ง | เขียนอะไร |
|---|---|
| `RequestContextMiddleware` | scope ของทุกบรรทัด มี `RequestId`, `Method`, `Path` (ไม่มี query string) และช่อง `UserId`, `StaffId` ซึ่งตอนนี้ว่างเสมอ เพราะ middleware นี้ทำงานก่อน `UseAuthentication` |
| `StaffLoginHandler` | อีเมลที่พิมพ์ทุกครั้งที่เข้าสู่ระบบไม่สำเร็จ และรหัสบัญชีเมื่อบัญชีถูกระงับ |
| `VerifyTwoFactorHandler`, `RefreshSessionHandler` | รหัสบัญชีหรือรหัสเซสชันเมื่อยืนยันไม่ผ่านหรือพบ token ถูกใช้ซ้ำ |
| `ApiExceptionHandler` | ชนิด exception, method, path, request id และข้อความของ exception ส่วน 500 เขียน exception เต็ม |
| `LoggingOtpSender`, `LoggingPasswordResetSender` | เลขสี่หลักท้ายของเบอร์และจุดประสงค์ของรหัส หรือรหัสบัญชีที่ขอลิงก์รีเซ็ต เมื่อเปิด `Auth:SignIn:LogUndeliveredSecrets` เขียนเบอร์เต็ม รหัส OTP และลิงก์รีเซ็ตเต็มด้วย |
| EF Core ใน `Development` | คำสั่ง SQL ระดับ Information ไม่มีค่า parameter เพราะไม่ได้เปิด sensitive data logging |

ข้อที่ควรแก้ก่อนใช้งานจริง คือย้ายการตั้ง log scope ไปหลัง authentication หรืออ่านผู้ใช้ตอนเขียน log และพิจารณาบันทึกอีเมลที่เข้าสู่ระบบไม่สำเร็จแบบปิดบังบางส่วน

## โค้ด

| ส่วน | ไฟล์ |
|---|---|
| รายการ action และแถว audit | `backend/src/HappyPaws.Domain/Auditing/AuditActions.cs`, `AuditEntry.cs` |
| การเขียน audit | `backend/src/HappyPaws.Application/Auditing/IAuditTrail.cs`, `backend/src/HappyPaws.Infrastructure/Auditing/AuditTrail.cs` |
| การอ่าน audit | `backend/src/HappyPaws.Api/Controllers/Staff/AuditLogsController.cs`, `backend/src/HappyPaws.Application/Auditing/ListAuditLogs/` |
| ตาราง audit | `backend/src/HappyPaws.Infrastructure/Persistence/Configurations/Auditing/` |
| ความยินยอมตอนจอง | `backend/src/HappyPaws.Application/Appointments/GuestBooking/VerifyGuestBookingHandler.cs` |
| ตัวส่งที่เขียนลง log | `backend/src/HappyPaws.Infrastructure/Identity/LoggingCustomerSignInSenders.cs` |
| เทสต์ | `backend/tests/HappyPaws.UnitTests/Domain/Auditing/AuditActionsTests.cs`, `backend/tests/HappyPaws.IntegrationTests/Api/Appointments/GuestBookingTests.cs` |
