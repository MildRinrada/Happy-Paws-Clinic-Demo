using HappyPaws.Domain.ServiceCatalog;

namespace HappyPaws.Application.Demo;

/// <summary>One day of the demo clinic's week.</summary>
public sealed record DemoDay(DayOfWeek Day, TimeOnly Opens, TimeOnly Closes);

/// <summary>A bookable service. The price is whole baht; it is stored in satang.</summary>
public sealed record DemoService(string Code, string Name, string Category, int Minutes, long PriceBaht);

/// <summary>An owner and the animals they bring.</summary>
public sealed record DemoOwner(string Name, string Phone, string? Email, IReadOnlyList<DemoPet> Pets);

public sealed record DemoPet(string Name, string Species, string? Breed);

/// <summary>
/// A visit on the calendar: which pet (by its order among all the sample pets), which vet (by order),
/// how many days from today, the clinic-local time, the service and why they are coming.
/// </summary>
public sealed record DemoVisit(int PetIndex, int VetIndex, int DaysAhead, TimeOnly Time, string ServiceCode, string Reason);

/// <summary>
/// The sample data <c>seed-demo</c> writes. Every name, phone number and address is made up; the
/// email addresses use the reserved <c>.test</c> domain, so nothing can ever reach anyone. Edit here.
/// </summary>
public static class DemoData
{
    public static readonly IReadOnlyList<DemoDay> Week =
    [
        new(DayOfWeek.Monday, new(9, 0), new(19, 0)),
        new(DayOfWeek.Tuesday, new(9, 0), new(19, 0)),
        new(DayOfWeek.Wednesday, new(9, 0), new(19, 0)),
        new(DayOfWeek.Thursday, new(9, 0), new(19, 0)),
        new(DayOfWeek.Friday, new(9, 0), new(19, 0)),
        new(DayOfWeek.Saturday, new(9, 0), new(17, 0)),
        new(DayOfWeek.Sunday, new(10, 0), new(16, 0)),
    ];

    public static readonly IReadOnlyList<DemoService> Services =
    [
        new("checkup", "ตรวจสุขภาพทั่วไป", ServiceCategories.Checkup, 30, 500),
        new("vaccine-annual", "ฉีดวัคซีนประจำปี", ServiceCategories.Vaccine, 30, 650),
        new("blood-test", "ตรวจเลือดประจำปี", ServiceCategories.Lab, 30, 1_200),
        new("dental-scaling", "ขูดหินปูน", ServiceCategories.Dental, 60, 2_500),
        new("grooming", "อาบน้ำตัดขน", ServiceCategories.Grooming, 60, 600),
    ];

    public static readonly IReadOnlyList<DemoOwner> Owners =
    [
        new("คุณสมใจ รักสัตว์", "0810000001", "somjai@example.test", [new("ลูน่า", "สุนัข", "โกลเด้นรีทรีฟเวอร์"), new("มะขาม", "แมว", "ไทย")]),
        new("คุณวีระ ใจดี", "0810000002", null, [new("ถั่วเหลือง", "สุนัข", "ชิบะ อินุ")]),
        new("คุณนภา แสงทอง", "0810000003", "napa@example.test", [new("โมจิ", "แมว", "สก็อตติช โฟลด์")]),
        new("คุณกานต์ มีสุข", "0810000004", null, [new("ปุยฝ้าย", "กระต่าย", "ฮอลแลนด์ลอป"), new("บราวนี่", "สุนัข", "พุดเดิ้ล")]),
        new("คุณอรุณ ศรีสว่าง", "0810000005", "arun@example.test", [new("ข้าวตู", "แมว", "เปอร์เซีย")]),
    ];

    /// <summary>
    /// Spread over today and the next two days. One already past, or outside that day's opening
    /// hours, is skipped rather than written.
    /// </summary>
    public static readonly IReadOnlyList<DemoVisit> Visits =
    [
        new(0, 0, 0, new(14, 0), "vaccine-annual", "ฉีดวัคซีนรวมประจำปี"),
        new(2, 1, 0, new(15, 0), "checkup", "ซึม กินน้อยลง 2 วัน"),
        new(5, 2, 0, new(16, 0), "dental-scaling", "มีกลิ่นปาก"),
        new(1, 0, 1, new(10, 0), "checkup", "ตรวจสุขภาพก่อนทำหมัน"),
        new(3, 1, 1, new(11, 0), "blood-test", "ตรวจเลือดประจำปี"),
        new(4, 2, 1, new(13, 0), "checkup", "ขาหลังเดินกะเผลก"),
        new(6, 0, 2, new(10, 0), "grooming", "อาบน้ำตัดขน"),
        new(0, 1, 2, new(14, 0), "checkup", "ติดตามอาการหลังฉีดวัคซีน"),
    ];

    /// <summary>The service a walk-in is issued for.</summary>
    public const string WalkInServiceCode = "checkup";

    /// <summary>Pets (by order) already waiting on today's queue.</summary>
    public static readonly IReadOnlyList<int> WalkInPets = [1, 4];
}
