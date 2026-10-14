namespace HappyPaws.Api.Contracts.Scheduling;

/// <summary>
/// <c>POST /staff/schedules/shifts</c>. One shift, or with <c>rrule</c> the same shift repeated,
/// e.g. <c>FREQ=WEEKLY;BYDAY=MO,TU,TH,FR;UNTIL=20261231</c>. A break splits each shift in two.
/// </summary>
public sealed record CreateShiftsRequest(
    string StaffId,
    string BranchId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    ShiftBreakRequest? Break = null,
    string? Rrule = null);

/// <summary>A break inside the first shift; repeated with it.</summary>
public sealed record ShiftBreakRequest(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
