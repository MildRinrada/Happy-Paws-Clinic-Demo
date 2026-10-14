using HappyPaws.Application.Appointments.Availability;
using HappyPaws.Application.Appointments.BookAppointment;
using HappyPaws.Application.Appointments.CancelAppointment;
using HappyPaws.Application.Appointments.CheckInAppointment;
using HappyPaws.Application.Appointments.ConfirmAppointment;
using HappyPaws.Application.Appointments.CreateStaffAppointment;
using HappyPaws.Application.Appointments.GetAppointment;
using HappyPaws.Application.Appointments.GetAppointmentRules;
using HappyPaws.Application.Appointments.GetAvailability;
using HappyPaws.Application.Appointments.GuestBooking;
using HappyPaws.Application.Appointments.HoldSlot;
using HappyPaws.Application.Appointments.ListAppointments;
using HappyPaws.Application.Appointments.RescheduleAppointment;
using HappyPaws.Application.Appointments.UpdateAppointment;
using Microsoft.Extensions.DependencyInjection;

namespace HappyPaws.Application.Appointments;

/// <summary>
/// Registers the Booking and Appointment use cases, plus the services they share.
/// </summary>
public static class AppointmentsModule
{
    public static IServiceCollection AddAppointmentsModule(this IServiceCollection services)
    {
        services.AddScoped<BookingSlotResolver>();
        services.AddScoped<AppointmentAccess>();

        services.AddScoped<GetAvailabilityHandler>();
        services.AddScoped<HoldSlotHandler>();
        services.AddScoped<BookAppointmentHandler>();
        services.AddScoped<CreateStaffAppointmentHandler>();
        services.AddScoped<ListAppointmentsHandler>();
        services.AddScoped<GetAppointmentHandler>();
        services.AddScoped<ConfirmAppointmentHandler>();
        services.AddScoped<CancelAppointmentHandler>();
        services.AddScoped<RescheduleAppointmentHandler>();
        services.AddScoped<CheckInAppointmentHandler>();
        services.AddScoped<UpdateAppointmentHandler>();

        // docs/contract-extensions.md § 23: reading the appointment types back.
        services.AddScoped<GetAppointmentTypesHandler>();
        services.AddScoped<ListOnlineAppointmentTypesHandler>();

        // docs/contract-extensions.md § 27: booking without signing up first.
        services.AddScoped<StartGuestBookingHandler>();
        services.AddScoped<VerifyGuestBookingHandler>();

        return services;
    }
}
