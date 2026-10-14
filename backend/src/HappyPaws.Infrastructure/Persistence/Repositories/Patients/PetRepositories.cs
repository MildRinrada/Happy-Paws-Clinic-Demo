using System.Globalization;
using HappyPaws.Application.Common.Abstractions;
using HappyPaws.Application.Common.Pagination;
using HappyPaws.Application.Patients;
using HappyPaws.Application.Patients.Dtos;
using HappyPaws.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace HappyPaws.Infrastructure.Persistence.Repositories.Patients;

/// <summary>EF Core implementation of the patient port.</summary>
internal sealed class PetRepository(HappyPawsDbContext db) : IPetRepository
{
    public void Add(Pet pet) => db.Set<Pet>().Add(pet);

    public Task<Pet?> FindByIdAsync(string petId, CancellationToken cancellationToken = default) =>
        db.Set<Pet>().AsNoTracking().FirstOrDefaultAsync(pet => pet.Id == petId, cancellationToken);

    public Task<Pet?> FindTrackedByIdAsync(string petId, CancellationToken cancellationToken = default) =>
        db.Set<Pet>().FirstOrDefaultAsync(pet => pet.Id == petId, cancellationToken);

    public Task<bool> MicrochipExistsAsync(string microchipNumber, CancellationToken cancellationToken = default) =>
        db.Set<Pet>().AnyAsync(pet => pet.MicrochipNumber == microchipNumber, cancellationToken);

    public async Task<IReadOnlyList<Pet>> ForCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default) =>
        // Through the carer links rather than `primary_customer_id`: a co-owner's patients are
        // theirs too, and the customer record's "สัตว์ทั้งหมด" means every animal they care for.
        await db.Set<PetOwnership>()
            .AsNoTracking()
            .Where(link => link.CustomerId == customerId && link.RevokedAt == null)
            .Join(db.Set<Pet>().AsNoTracking(), link => link.PetId, pet => pet.Id, (_, pet) => pet)
            .OrderBy(pet => pet.Name)
            .ToListAsync(cancellationToken);

    public async Task<CursorPage<Pet>> ListAsync(
        PetListFilter filter,
        CursorPageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = db.Set<Pet>().AsNoTracking().AsQueryable();

        if (!filter.IncludeDeceased)
        {
            query = query.Where(pet => pet.DeceasedAt == null);
        }

        if (filter.CustomerId is { Length: > 0 } customerId)
        {
            query = query.Where(pet => db.Set<PetOwnership>()
                .Any(link => link.PetId == pet.Id && link.CustomerId == customerId && link.RevokedAt == null));
        }

        if (filter.Species is { Length: > 0 } species)
        {
            query = query.Where(pet => pet.Species == species);
        }

        if (filter.Query is { Length: > 0 } text)
        {
            var pattern = $"%{text}%";

            // The three things printed on a collar tag or read off a vaccination book.
            query = query.Where(pet =>
                EF.Functions.ILike(pet.Name, pattern)
                || EF.Functions.ILike(pet.HospitalNumber, pattern)
                || (pet.MicrochipNumber != null && EF.Functions.ILike(pet.MicrochipNumber, pattern)));
        }

        if (page.Cursor is { Length: > 0 } cursor)
        {
            var (sortKey, id) = Cursor.Decode(cursor);

            query = query.Where(pet =>
                pet.CreatedAt < sortKey || (pet.CreatedAt == sortKey && string.Compare(pet.Id, id) < 0));
        }

        var limit = page.SafeLimit;

        var rows = await query
            .OrderByDescending(pet => pet.CreatedAt).ThenByDescending(pet => pet.Id)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > limit;
        var data = hasMore ? rows[..limit] : rows;

        return new CursorPage<Pet>(
            data, hasMore ? Cursor.Encode(data[^1].CreatedAt, data[^1].Id) : null);
    }
}

/// <summary>EF Core implementation of the carer-link port. Every read is tracked: the callers mutate.</summary>
internal sealed class PetOwnershipRepository(HappyPawsDbContext db) : IPetOwnershipRepository
{
    public void Add(PetOwnership ownership) => db.Set<PetOwnership>().Add(ownership);

    public void Remove(PetOwnership ownership) => db.Set<PetOwnership>().Remove(ownership);

    public async Task<IReadOnlyList<PetOwnership>> ForPetAsync(
        string petId,
        CancellationToken cancellationToken = default) =>
        await db.Set<PetOwnership>()
            .Where(link => link.PetId == petId)
            .OrderByDescending(link => link.IsPrimary).ThenBy(link => link.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PetOwnership>> ForCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default) =>
        await db.Set<PetOwnership>()
            .Where(link => link.CustomerId == customerId)
            .ToListAsync(cancellationToken);

    public Task<PetOwnership?> FindActiveAsync(
        string petId,
        string customerId,
        CancellationToken cancellationToken = default) =>
        db.Set<PetOwnership>()
            .FirstOrDefaultAsync(
                link => link.PetId == petId && link.CustomerId == customerId && link.RevokedAt == null,
                cancellationToken);
}

/// <summary>
/// Issues <c>HN-2026-0042</c>.
/// <para>
/// The year comes from the clinic's calendar, not UTC — the same reason invoice numbering uses the
/// clinic month. A patient registered at 1 a.m. on New Year's Day in Bangkok must not carry last
/// year's HN.
/// </para>
/// </summary>
internal sealed class HospitalNumberGenerator(HappyPawsDbContext db, IClock clock) : IHospitalNumberGenerator
{
    public async Task<string> NextAsync(
        DateTimeOffset registeredAt,
        CancellationToken cancellationToken = default)
    {
        var year = TimeZoneInfo.ConvertTime(registeredAt, clock.ClinicTimeZone)
            .ToString("yyyy", CultureInfo.InvariantCulture);

        var prefix = $"HN-{year}-";
        var next = await DocumentSequence.NextAsync(
            db, "pets", "hospital_number", prefix, segment: 3, cancellationToken);

        return $"{prefix}{next:D4}";
    }
}
