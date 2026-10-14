using HappyPaws.Application.Appointments;
using HappyPaws.Application.Clinics;
using HappyPaws.Application.Common.Abstractions;
using HappyPaws.Application.Common.Errors;
using HappyPaws.Application.Common.Pagination;
using HappyPaws.Application.Customers;
using HappyPaws.Application.Patients;
using HappyPaws.Application.Queueing;
using HappyPaws.Application.Scheduling;
using HappyPaws.Application.ServiceCatalog;
using HappyPaws.Application.Staff;
using HappyPaws.Domain.Appointments;
using HappyPaws.Domain.Clinics;
using HappyPaws.Domain.Customers;
using HappyPaws.Domain.Patients;
using HappyPaws.Domain.Queueing;
using HappyPaws.Domain.Scheduling;
using HappyPaws.Domain.ServiceCatalog;

namespace HappyPaws.Application.Demo;

/// <summary>What <c>seed-demo</c> added. A part that was already there is counted as zero.</summary>
public sealed record SeedDemoResult(
    bool OpeningHoursSet,
    int Services,
    int Shifts,
    int Customers,
    int Pets,
    int Appointments,
    int Tickets);

/// <summary>
/// Fills a freshly bootstrapped clinic with enough to try every screen of the demo: opening hours,
/// bookable services, three weeks of shifts for every vet, a few owners with their pets, visits on
/// the calendar and walk-ins waiting on today's queue. Run by the operator's <c>seed-demo</c>
/// command, never by a request, after <c>bootstrap</c> and <c>seed-staff</c>.
/// <para>
/// Each part is added only when it is missing, so a second run changes nothing: hours only while
/// every day is closed, services only into an empty catalogue, a shift only on a day the vet has
/// none, and the owners (with their visits and tickets) only when none of the sample numbers is
/// on record yet.
/// </para>
/// </summary>
public sealed class SeedDemoHandler(
    IBranchRepository branches,
    IStaffRepository staff,
    IClinicSettingsStore settings,
    IServiceRepository services,
    IScheduleRepository schedules,
    ICustomerRepository customers,
    IPetRepository pets,
    IPetOwnershipRepository ownerships,
    IHospitalNumberGenerator hospitalNumbers,
    IAppointmentRepository appointments,
    IQueueTicketRepository tickets,
    IQueueNumberGenerator queueNumbers,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>How far ahead shifts are laid out, today included.</summary>
    public const int RosterDays = 21;

    public async Task<SeedDemoResult> HandleAsync(CancellationToken cancellationToken = default)
    {
        SeedDemoResult? result = null;

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var branch = (await branches.ListActiveAsync(token)).FirstOrDefault()
                ?? throw NotReady("bootstrap", "ยังไม่มีสาขา รัน bootstrap ก่อน");

            var vets = (await staff.ListAsync(
                    new StaffMemberFilter(StaffType: "veterinarian", IsActive: true),
                    new CursorPageRequest(CursorPaging.MaxLimit),
                    token))
                .Data
                .Select(row => row.Membership.Id)
                .ToList();

            if (vets.Count == 0)
            {
                throw NotReady("seed-staff", "ยังไม่มีสัตวแพทย์ รัน seed-staff ก่อน");
            }

            var hoursSet = await SeedOpeningHoursAsync(token);
            var catalogue = await SeedServicesAsync(token);
            var shifts = await SeedShiftsAsync(branch.Id, vets, token);
            var (customerCount, petCount, visits, walkIns) = await SeedOwnersAsync(branch.Id, vets, catalogue, token);

            await unitOfWork.SaveChangesAsync(token);

            result = new SeedDemoResult(
                hoursSet,
                catalogue.Created,
                shifts,
                customerCount,
                petCount,
                visits,
                walkIns);
        }, cancellationToken);

        return result!;
    }

    private async Task<bool> SeedOpeningHoursAsync(CancellationToken cancellationToken)
    {
        var hours = await settings.OpeningHoursForUpdateAsync(cancellationToken);

        if (hours.Days.Any(day => !day.IsClosed))
        {
            return false;
        }

        hours.ReplaceWeek(DemoData.Week.Select(day => new DayHours(day.Day, day.Opens, day.Closes)));

        return true;
    }

    private async Task<(int Created, IReadOnlyList<ClinicService> All)> SeedServicesAsync(CancellationToken cancellationToken)
    {
        var existing = await services.ListAllAsync(cancellationToken: cancellationToken);

        if (existing.Count > 0)
        {
            return (0, existing);
        }

        var created = DemoData.Services
            .Select(sample => ClinicService.Create(sample.Code, sample.Name, sample.Category, sample.Minutes, sample.PriceBaht * 100))
            .ToList();

        foreach (var service in created)
        {
            services.Add(service);
        }

        return (created.Count, created);
    }

    /// <summary>One shift a day for every vet, inside that day's opening hours, on days they have none.</summary>
    private async Task<int> SeedShiftsAsync(string branchId, IReadOnlyList<string> vets, CancellationToken cancellationToken)
    {
        var today = ClinicToday();
        var added = 0;

        foreach (var vetId in vets)
        {
            for (var offset = 0; offset < RosterDays; offset++)
            {
                var date = today.AddDays(offset);
                var day = DemoData.Week.Single(hours => hours.Day == date.DayOfWeek);
                var startsAt = At(date, day.Opens);
                var endsAt = At(date, day.Closes);

                if ((await schedules.ActiveShiftsForStaffAsync(vetId, startsAt, endsAt, cancellationToken)).Count > 0)
                {
                    continue;
                }

                schedules.AddShift(StaffShift.Create(vetId, branchId, startsAt, endsAt));
                added++;
            }
        }

        return added;
    }

    private async Task<(int Customers, int Pets, int Visits, int WalkIns)> SeedOwnersAsync(
        string branchId,
        IReadOnlyList<string> vets,
        (int Created, IReadOnlyList<ClinicService> All) catalogue,
        CancellationToken cancellationToken)
    {
        foreach (var owner in DemoData.Owners)
        {
            if ((await customers.WithPhoneAsync(owner.Phone, cancellationToken)).Count > 0)
            {
                return (0, 0, 0, 0);
            }
        }

        var now = clock.UtcNow;
        var registered = new List<(Customer Owner, Pet Pet)>();

        foreach (var sample in DemoData.Owners)
        {
            var customer = Customer.Create(sample.Name, sample.Phone, sample.Email);
            customers.Add(customer);

            foreach (var animal in sample.Pets)
            {
                var pet = Pet.Create(
                    await hospitalNumbers.NextAsync(now, cancellationToken),
                    animal.Name,
                    animal.Species,
                    customer.Id,
                    animal.Breed);

                pets.Add(pet);
                ownerships.Add(PetOwnership.Create(pet.Id, customer.Id, isPrimary: true));
                registered.Add((customer, pet));

                // The next hospital number is read from the saved rows, so each pet is saved
                // before the next one is numbered.
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        var byCode = catalogue.All.ToDictionary(service => service.Code, StringComparer.Ordinal);
        var visits = 0;

        // Visits over the next few days, each vet booked at most once an hour so no two overlap.
        foreach (var visit in DemoData.Visits)
        {
            if (!byCode.TryGetValue(visit.ServiceCode, out var service))
            {
                continue;
            }

            var (owner, pet) = registered[visit.PetIndex % registered.Count];
            var date = ClinicToday().AddDays(visit.DaysAhead);
            var startsAt = At(date, visit.Time);
            var hours = DemoData.Week.Single(day => day.Day == date.DayOfWeek);

            if (startsAt <= now
                || visit.Time < hours.Opens
                || visit.Time.AddMinutes(service.DurationMinutes) > hours.Closes)
            {
                continue;
            }

            var appointment = Appointment.Book(
                branchId,
                owner.Id,
                pet.Id,
                service.Id,
                vets[visit.VetIndex % vets.Count],
                startsAt,
                startsAt.AddMinutes(service.DurationMinutes),
                visit.Reason);

            appointments.Add(appointment);
            visits++;
        }

        // Two walk-ins already waiting, so the queue board has something to call.
        var queue = await settings.QueueAsync(cancellationToken);
        var serviceDate = ClinicToday();
        var walkInService = byCode.GetValueOrDefault(DemoData.WalkInServiceCode) ?? catalogue.All[0];
        var walkIns = 0;

        foreach (var petIndex in DemoData.WalkInPets)
        {
            var (owner, pet) = registered[petIndex % registered.Count];
            var sequence = await queueNumbers.NextAsync(branchId, serviceDate, queue.ResetDaily, cancellationToken);

            tickets.Add(QueueTicket.IssueWalkIn(
                branchId,
                pet.Id,
                owner.Id,
                walkInService.Id,
                sequence,
                serviceDate,
                now,
                number: queue.Format(sequence)));

            // Likewise for the queue: the next number is read from the saved tickets.
            await unitOfWork.SaveChangesAsync(cancellationToken);
            walkIns++;
        }

        return (DemoData.Owners.Count, registered.Count, visits, walkIns);
    }

    private DateOnly ClinicToday() => DateOnly.FromDateTime(clock.NowInClinicTime().DateTime);

    /// <summary>A clinic-local wall-clock time on a clinic-local day, as an instant.</summary>
    private DateTimeOffset At(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time);
        return new DateTimeOffset(local, clock.ClinicTimeZone.GetUtcOffset(local));
    }

    private static ValidationFailedException NotReady(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });
}
