using HappyPaws.Api.Authorization;
using HappyPaws.Api.Contracts;
using HappyPaws.Api.Contracts.Scheduling;
using HappyPaws.Api.Http;
using HappyPaws.Application.Scheduling.CreateShifts;
using HappyPaws.Application.Scheduling.Dtos;
using HappyPaws.Application.Scheduling.GetAssignmentRules;
using HappyPaws.Application.Scheduling.GetScheduleCalendar;
using HappyPaws.Application.Scheduling.GetStaffAvailability;
using HappyPaws.Domain.Access;
using HappyPaws.Domain.Scheduling;
using Microsoft.AspNetCore.Mvc;

namespace HappyPaws.Api.Controllers.Staff;

/// <summary>
/// The roster — "Schedules และ Shifts". "ตารางเวรเป็นตัวกำหนด slot ที่ /booking/availability คำนวณ":
/// what is written here is what booking can offer.
/// <para>
/// Reading is <c>schedule:read</c>, changing is <c>schedule:write</c>. On top of the scope, a
/// branch-bound caller plans only the people and branches they share.
/// </para>
/// <para>
/// Reading the assignment rules back is not in the API reference
/// (<c>docs/contract-extensions.md § 48</c>).
/// </para>
/// </summary>
[ApiController]
[Route("staff/schedules")]
public sealed class SchedulesController : ControllerBase
{
    /// <summary><c>GET /staff/schedules?from=&amp;to=</c> — "ตารางเวรรวมทุกคนแบบปฏิทิน".</summary>
    /// <param name="handler">Resolved per request.</param>
    /// <param name="from">First clinic day (<c>YYYY-MM-DD</c>); today when omitted.</param>
    /// <param name="to">Last clinic day, inclusive; a week from <paramref name="from"/> when omitted.</param>
    /// <param name="branch">Only shifts at this branch.</param>
    /// <param name="staffId">Only this person.</param>
    /// <param name="cancellationToken">Aborts with the request.</param>
    [HttpGet]
    [RequireScope(Scopes.Schedule.Read)]
    [ProducesResponseType<ScheduleCalendarDto>(StatusCodes.Status200OK)]
    public Task<ScheduleCalendarDto> Calendar(
        [FromServices] GetScheduleCalendarHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? branch,
        [FromQuery(Name = "staff_id")] string? staffId,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new GetScheduleCalendarQuery(from, to, branch, staffId), cancellationToken);

    /// <summary><c>POST /staff/schedules/shifts</c> — "สร้างเวรเดี่ยวหรือทั้งสัปดาห์ด้วย RRULE".</summary>
    /// <param name="request">The first shift, an optional break, and an optional RRULE.</param>
    /// <param name="handler">Resolved per request.</param>
    /// <param name="cancellationToken">Aborts with the request.</param>
    [HttpPost("shifts")]
    [RequireScope(Scopes.Schedule.Write)]
    [ProducesResponseType<ListResponse<ShiftDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateShifts(
        [FromBody] CreateShiftsRequest request,
        [FromServices] CreateShiftsHandler handler,
        CancellationToken cancellationToken)
    {
        var shifts = await handler.HandleAsync(
            new CreateShiftsCommand(
                request.StaffId,
                request.BranchId,
                request.StartsAt,
                request.EndsAt,
                request.Break?.StartsAt,
                request.Break?.EndsAt,
                request.Rrule),
            cancellationToken);

        return Created("/staff/schedules", ListResponse.Of(shifts));
    }

    /// <summary><c>GET /staff/schedules/availability</c> — "ช่องว่างจริงหลังหักนัดและเวลาพัก".</summary>
    /// <param name="handler">Resolved per request.</param>
    /// <param name="date">The clinic day; today when omitted.</param>
    /// <param name="branch">The branch; may be omitted in a one-branch clinic.</param>
    /// <param name="staffId">Only this person.</param>
    /// <param name="cancellationToken">Aborts with the request.</param>
    [HttpGet("availability")]
    [RequireScope(Scopes.Schedule.Read)]
    [ProducesResponseType<ScheduleAvailabilityDto>(StatusCodes.Status200OK)]
    public Task<ScheduleAvailabilityDto> Availability(
        [FromServices] GetStaffAvailabilityHandler handler,
        [FromQuery] DateOnly? date,
        [FromQuery] string? branch,
        [FromQuery(Name = "staff_id")] string? staffId,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new GetStaffAvailabilityQuery(date, branch, staffId), cancellationToken);

    /// <summary>
    /// <c>GET /staff/schedules/assignment-rules</c>: the rules as stored, with <c>version</c> and an
    /// <c>ETag</c> to send back as <c>If-Match</c>. Not in the API reference; see
    /// <c>docs/contract-extensions.md § 48</c>. Read on <c>schedule:read</c>, the read side of the
    /// roster the rules belong to.
    /// </summary>
    /// <param name="handler">Resolved per request.</param>
    /// <param name="cancellationToken">Aborts with the request.</param>
    [HttpGet("assignment-rules")]
    [RequireScope(Scopes.Schedule.Read)]
    [ProducesResponseType<AssignmentRulesDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AssignmentRulesDto>> GetAssignmentRules(
        [FromServices] GetAssignmentRulesHandler handler,
        CancellationToken cancellationToken)
    {
        var rules = await handler.HandleAsync(cancellationToken);

        Response.Headers.ETag = IfMatch.ToETag(rules.Version);

        return Ok(rules);
    }
}
