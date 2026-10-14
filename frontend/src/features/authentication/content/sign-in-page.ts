/**
 * Everything the sign-in page says, and where its links go. Edit the wording here.
 */
export const signInPage = {
  metaTitle: 'เข้าสู่ระบบ',

  heading: 'ยินดีต้อนรับกลับมา',
  subheading: 'เข้าสู่ระบบสำหรับทีมงานของคลินิก',

  identifierLabel: 'เบอร์โทรศัพท์หรืออีเมล',
  passwordLabel: 'รหัสผ่าน',
  forgotPassword: { label: 'ลืมรหัสผ่าน?', href: '/forgot-password' },
  submit: 'เข้าสู่ระบบ',
  submitting: 'กำลังตรวจสอบ',

  bookPrompt: 'เป็นลูกค้า? จองนัดได้โดยไม่ต้องสมัครสมาชิก',
  book: { label: 'จองนัดหมาย', href: '/book' },

  secondFactor: {
    heading: 'ยืนยันตัวตนขั้นที่สอง',
    intro: 'กรอกรหัสจากแอป authenticator สำหรับ',
    codeLabel: 'รหัสจากแอป authenticator',
    codeHint: 'ตัวเลข 6 หลัก เปลี่ยนทุก 30 วินาที',
    submit: 'ยืนยัน',
    submitting: 'กำลังยืนยัน',
  },

  errors: {
    missing: 'กรุณากรอกเบอร์โทรศัพท์หรืออีเมล และรหัสผ่าน',
    badCode: 'รหัสยืนยันเป็นตัวเลข 6 หลักจากแอป authenticator',
    wrongCode: 'รหัสยืนยันไม่ถูกต้องหรือหมดอายุ ลองรหัสใหม่ หรือเริ่มเข้าสู่ระบบอีกครั้ง',
    tooMany: 'พยายามเข้าสู่ระบบบ่อยเกินไป กรุณารอสักครู่',
    unreachable: 'เชื่อมต่อระบบไม่ได้ กรุณาลองใหม่อีกครั้ง',
  },
};
