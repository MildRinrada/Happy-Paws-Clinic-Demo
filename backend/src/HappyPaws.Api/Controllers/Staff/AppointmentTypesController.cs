using HappyPaws.Api.Authorization;
using HappyPaws.Api.Http;
using HappyPaws.Application.Appointments.Dtos;
using HappyPaws.Application.Appointments.GetAppointmentRules;
using HappyPaws.Domain.Access;
using Microsoft.AspNetCore.Mvc;

namespace HappyPaws.Api.Controllers.Staff;

/// <summary>
/// The clinic's appointment types, read by the staff booking form
/// (<c>docs/contract-extensions.md § 23</c>). The demo seeds them; there is no screen to edit them.
/// </summary>
[ApiController]
[Route("staff/appointment-types")]
public sealed class AppointmentTypesController : ControllerBase
{
    /// <summary>
    /// <c>GET /staff/appointment-types</c> — every type with its rules and the set's <c>version</c>
    /// (also the <c>ETag</c>). Not in the API reference (§ 23).
    /// <para>
    /// On <c>appointment:read</c>, not <c>settings:read</c>: the people who need the list are the
    /// ones who book, and choosing a type is part of booking. Every starter role that books holds
    /// it (receptionist through <c>appointment:*</c>, admin, owner). The rules in it say how a visit is booked, nothing about
    /// the clinic's configuration that the calendar does not already show.
    /// </para>
    /// </summary>
    /// <param name="handler">Resolved per request.</param>
    /// <param name="cancellationToken">Aborts with the request.</param>
    [HttpGet]
    [RequireScope(Scopes.Appointment.Read)]
    [ProducesResponseType<AppointmentTypesDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentTypesDto>> Get(
        [FromServices] GetAppointmentTypesHandler handler,
        CancellationToken cancellationToken)
    {
        var types = await handler.HandleAsync(cancellationToken);

        Response.Headers.ETag = IfMatch.ToETag(types.Version);

        return Ok(types);
    }
}
