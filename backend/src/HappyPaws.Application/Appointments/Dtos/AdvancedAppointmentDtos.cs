using HappyPaws.Application.Common;
using HappyPaws.Domain.Appointments;

namespace HappyPaws.Application.Appointments.Dtos;

/// <summary>
/// One type a customer may book themselves — <c>GET /portal/appointment-types</c>
/// (<c>docs/contract-extensions.md § 23</c>). Only the code to send back, the name to show, and the
/// length; the counter's rules (lead time, queue priority) are not the customer's to read.
/// </summary>
public sealed record OnlineAppointmentTypeDto(string Code, string Name, int? DurationMinutes)
{
    public static OnlineAppointmentTypeDto From(AppointmentType type) => new(type.Code, type.Name, type.DurationMinutes);
}

/// <summary>One appointment type and its rules.</summary>
public sealed record AppointmentTypeDto(
    string Code,
    string Name,
    int? DurationMinutes,
    bool OnlineBooking,
    int? LeadTimeMinutes,
    string QueuePriority)
{
    public static AppointmentTypeDto From(AppointmentType type) =>
        new(type.Code, type.Name, type.DurationMinutes, type.OnlineBooking, type.LeadTimeMinutes, WireEnum.Of(type.QueuePriority));
}

/// <summary>
/// <c>GET</c> and <c>PUT /staff/appointment-types</c> answer with the whole set and its version.
/// </summary>
public sealed record AppointmentTypesDto(uint Version, IReadOnlyList<AppointmentTypeDto> Types)
{
    public static AppointmentTypesDto From(AppointmentTypeCatalog catalog) =>
        new(catalog.Version, [.. catalog.Types.Select(AppointmentTypeDto.From)]);
}
