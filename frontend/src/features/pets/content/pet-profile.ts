/** A patient's page in the staff console. */
export const petProfile = {
  metaTitle: 'ข้อมูลสัตว์เลี้ยง · Happy Paws Clinic',
  notFound: 'ไม่พบสัตว์เลี้ยงตัวนี้',
  noAccess: 'บัญชีนี้ไม่มีสิทธิ์ดูทะเบียนสัตว์ (patient:read)',
  deceased: (date: string) => `เสียชีวิตเมื่อ ${date}`,
  facts: {
    microchip: 'ไมโครชิป',
    noMicrochip: 'ไม่มี',
    nickname: 'ชื่อเล่น',
    diet: 'อาหาร',
    behaviour: 'นิสัยที่ควรรู้',
  },
  owners: {
    title: 'เจ้าของและผู้ดูแล',
    primary: 'เจ้าของหลัก',
    carer: 'ผู้ดูแลร่วม',
    noHistory: 'ดูประวัติไม่ได้',
    unnamed: 'เปิดหน้าลูกค้า',
  },
  allergies: {
    title: 'การแพ้ยา',
    none: 'ยังไม่มีประวัติแพ้ยา',
    banner: 'แพ้ยา ตรวจก่อนสั่งยาทุกครั้ง',
    severity: { mild: 'เล็กน้อย', moderate: 'ปานกลาง', severe: 'รุนแรง' } as Record<string, string>,
    add: '+ บันทึกการแพ้',
    form: {
      substance: 'ยาหรือสารที่แพ้',
      substancePlaceholder: 'เช่น Amoxicillin',
      severity: 'ความรุนแรง',
      severityHint: 'การแพ้ทุกระดับแสดงเป็นแถบเตือนสีแดงในหน้าของน้อง ให้ทุกคนเห็นก่อนรักษา',
      reaction: 'อาการที่เกิด (ไม่บังคับ)',
      submit: 'บันทึก',
      cancel: 'ยกเลิก',
      working: 'กำลังบันทึก…',
    },
  },
};
