using HappyPaws.Application.Common;
using HappyPaws.Domain.Patients;

namespace HappyPaws.Application.Patients.Dtos;

/// <summary>
/// A patient as the registry lists them. Nickname, photo, diet and behaviour are what the owner
/// keeps up to date from the portal; the behaviour note is what the nurse wants before opening the
/// carrier. The last four fields are staff's and not in the API reference: <c>sex</c> is
/// <c>male</c>, <c>female</c> or <c>unknown</c>, <c>neutered</c> is null when nobody knows. See
/// <c>docs/contract-extensions.md § 28</c>.
/// </summary>
public sealed record PetSummaryDto(
    string Id,
    uint Version,
    string HospitalNumber,
    string Name,
    string Species,
    string? Breed,
    string? MicrochipNumber,
    string PrimaryCustomerId,
    bool IsDeceased,
    DateTimeOffset? DeceasedAt,
    string? Nickname = null,
    string? PhotoDocumentId = null,
    string? Diet = null,
    string? Behaviour = null,
    string Sex = "unknown",
    DateOnly? BirthDate = null,
    bool BirthDateEstimated = false,
    bool? Neutered = null)
{
    public static PetSummaryDto From(Pet pet) =>
        new(
            pet.Id,
            pet.Version,
            pet.HospitalNumber,
            pet.Name,
            pet.Species,
            pet.Breed,
            pet.MicrochipNumber,
            pet.PrimaryCustomerId,
            pet.IsDeceased,
            pet.DeceasedAt,
            pet.Nickname,
            pet.PhotoDocumentId,
            pet.Diet,
            pet.Behaviour,
            WireEnum.Of(pet.Sex),
            pet.BirthDate,
            pet.BirthDateEstimated,
            pet.Neutered);
}

/// <summary>
/// One patient in full — <c>GET /staff/pets/{id}</c>,
/// "สายพันธุ์ แพ้ยา ไมโครชิป".
/// <para>
/// The patient, its allergies, and the carer list that decides who may see any of it.
/// </para>
/// </summary>
public sealed record PetDetailDto(
    PetSummaryDto Pet,
    IReadOnlyList<AllergyDto> Allergies,
    IReadOnlyList<CarerDto> Carers);

/// <summary>An allergy as the API returns it — "แสดงเป็นแถบเตือนแดงทุกหน้าที่เกี่ยวข้อง".</summary>
public sealed record AllergyDto(
    string Id,
    string PetId,
    string Substance,
    string Severity,
    string? Reaction,
    DateTimeOffset RecordedAt,
    string RecordedByStaffId)
{
    public static AllergyDto From(PetAllergy allergy) =>
        new(
            allergy.Id,
            allergy.PetId,
            allergy.Substance,
            allergy.Severity.ToString().ToLowerInvariant(),
            allergy.Reaction,
            allergy.RecordedAt,
            allergy.RecordedByStaffId);
}

/// <summary>
/// A carer link — "เพิ่มผู้ดูแลร่วม · กำหนดสิทธิ์ดูประวัติ".
/// <para>
/// Revoked links are returned too, with <c>revoked_at</c> set. "ถอนสิทธิ์เข้าถึง ไม่ลบประวัติ"
/// means the link is closed, not erased, and who could see what until when stays answerable.
/// </para>
/// </summary>
public sealed record CarerDto(
    string Id,
    string CustomerId,
    bool IsPrimary,
    bool MayViewHistory,
    DateTimeOffset? RevokedAt)
{
    public static CarerDto From(PetOwnership ownership) =>
        new(
            ownership.Id,
            ownership.CustomerId,
            ownership.IsPrimary,
            ownership.MayViewHistory,
            ownership.RevokedAt);
}
