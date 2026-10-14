using HappyPaws.Application.Appointments.Dtos;
using HappyPaws.Application.Appointments.GuestBooking;
using HappyPaws.Application.Identity.Dtos;

namespace HappyPaws.Api.Contracts.Appointments;

/// <summary>
/// Request bodies for the Booking and Appointment endpoints.
/// <para>
/// The API reference specifies these endpoints, their scopes and their behaviour, but does not
/// print their request schemas. The field names here are taken from the vocabulary the document
/// does use — <c>starts_at</c>, <c>service</c>, <c>vet_id</c>, <c>branch</c> — and are recorded in
/// <c>docs/assumptions.md</c> as an inferred contract for the owner to confirm.
/// </para>
/// <para>
/// Property names reach the wire in snake_case through the serializer policy set in
/// <c>Program.cs</c>: <c>ServiceId</c> binds from <c>service_id</c>.
/// </para>
/// <para>
/// <c>HoldId</c> is the ten-minute hold being redeemed, present when the booking came from the web
/// form and absent when it did not. <c>Type</c> is an appointment type code from
/// <c>PUT /staff/appointment-types</c>; omitted, it is <c>regular</c>.
/// </para>
/// <para>
/// <c>NewPet</c> replaces <c>PetId</c> for a pet the clinic has not met yet; it is not in the API
/// reference (<c>docs/contract-extensions.md § 27</c>).
/// </para>
/// </summary>
public sealed record BookAppointmentRequest(
    string? PetId,
    string ServiceId,
    DateTimeOffset StartsAt,
    string? StaffId = null,
    string? BranchId = null,
    string? HoldId = null,
    string? Reason = null,
    string? Type = null,
    NewPetRequest? NewPet = null);

/// <summary><c>new_pet</c> on <c>POST /portal/appointments</c>: a name and a species, e.g. <c>สุนัข</c>.</summary>
public sealed record NewPetRequest(string Name, string Species);

/// <summary>Request body for <c>POST /booking/holds</c>.</summary>
public sealed record HoldSlotRequest(
    string ServiceId,
    DateTimeOffset StartsAt,
    string? StaffId = null,
    string? BranchId = null);

/// <summary>Request body for <c>POST /staff/appointments</c>. <c>Type</c> defaults to <c>regular</c>.</summary>
public sealed record CreateStaffAppointmentRequest(
    string PetId,
    string ServiceId,
    DateTimeOffset StartsAt,
    string? StaffId = null,
    string? BranchId = null,
    string? Reason = null,
    bool WalkIn = false,
    string? Type = null);

/// <summary>Request body for <c>POST /appointments/{id}/reschedule</c>.</summary>
public sealed record RescheduleAppointmentRequest(DateTimeOffset StartsAt, string? StaffId = null);

/// <summary>Request body for <c>POST /appointments/{id}/cancel</c>.</summary>
public sealed record CancelAppointmentRequest(string? Reason = null);

/// <summary>Request body for <c>PATCH /staff/appointments/{id}</c>.</summary>
public sealed record UpdateAppointmentRequest(
    string? ServiceId = null,
    string? StaffId = null,
    string? Reason = null);

/// <summary>
/// <c>POST /booking/guest/start</c> (<c>docs/contract-extensions.md § 27</c>): the time a visitor
/// picked and the phone the code goes to.
/// </summary>
public sealed record StartGuestBookingRequest(
    string Phone,
    string ServiceId,
    DateTimeOffset StartsAt,
    string? StaffId = null,
    string? BranchId = null);

/// <summary>
/// <c>POST /booking/guest/verify</c> (<c>docs/contract-extensions.md § 27</c>). <c>display_name</c>
/// and <c>accept_privacy_notice</c> are required of everyone; they are used only when the number has
/// no customer login yet.
/// </summary>
public sealed record VerifyGuestBookingRequest(
    string HoldId,
    string Phone,
    string Code,
    string DisplayName,
    bool AcceptPrivacyNotice = false);

/// <summary>
/// The answer to <c>POST /booking/guest/verify</c>: the same token fields as sign-in (the refresh
/// token travels in its cookie, as there), plus what the booking form needs next.
/// </summary>
public sealed record GuestBookingVerifiedResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    bool TwoFactorSatisfied,
    SessionCapabilities? Capabilities,
    bool AccountCreated,
    IReadOnlyList<GuestPetDto> Pets,
    SlotHoldDto Hold)
{
    public static GuestBookingVerifiedResponse From(GuestBookingVerifiedResult result) =>
        new(
            result.Tokens.AccessToken,
            "Bearer",
            result.Tokens.AccessTokenExpiresAt,
            result.Tokens.TwoFactorSatisfied,
            result.Tokens.Capabilities,
            result.AccountCreated,
            result.Pets,
            result.Hold);
}
