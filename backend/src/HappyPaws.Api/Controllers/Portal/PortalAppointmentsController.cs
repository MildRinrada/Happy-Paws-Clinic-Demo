using HappyPaws.Api.Authorization;
using HappyPaws.Api.Contracts.Appointments;
using HappyPaws.Api.Http;
using HappyPaws.Api.Idempotency;
using HappyPaws.Application.Appointments.BookAppointment;
using HappyPaws.Application.Appointments.Dtos;
using HappyPaws.Domain.Access;
using Microsoft.AspNetCore.Mvc;

namespace HappyPaws.Api.Controllers.Portal;

/// <summary>
/// The customer's booking endpoint — <c>POST /portal/appointments</c>, the last step of booking online.
/// </summary>
[ApiController]
[Route("portal/appointments")]
[RequireScope(Scopes.Portal)]
public sealed class PortalAppointmentsController : ControllerBase
{
    /// <summary>
    /// <c>POST /portal/appointments</c> — "ลูกค้ายืนยันการจอง · ต้องมี Idempotency-Key".
    /// <para>
    /// The header requirement is the contract's, and it is enforced rather than encouraged: a
    /// double-tapped Confirm on a phone is the exact scenario it exists for.
    /// </para>
    /// </summary>
    /// <param name="request">Pet, service, start time and the hold being redeemed.</param>
    /// <param name="handler">Resolved per request.</param>
    /// <param name="cancellationToken">Aborts with the request.</param>
    [HttpPost]
    [Idempotent]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AppointmentDto>> Book(
        [FromBody] BookAppointmentRequest request,
        [FromServices] BookAppointmentHandler handler,
        CancellationToken cancellationToken)
    {
        var appointment = await handler.HandleAsync(
            new BookAppointmentCommand(
                request.PetId,
                request.ServiceId,
                request.StartsAt,
                request.StaffId,
                request.BranchId,
                request.HoldId,
                request.Reason,
                request.Type,
                request.NewPet is null ? null : new NewPetInput(request.NewPet.Name, request.NewPet.Species)),
            cancellationToken);

        Response.Headers.ETag = IfMatch.ToETag(appointment.Version);

        return Created($"/appointments/{appointment.Id}", appointment);
    }
}
