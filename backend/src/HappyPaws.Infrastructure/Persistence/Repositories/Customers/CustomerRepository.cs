using HappyPaws.Application.Common.Pagination;
using HappyPaws.Application.Customers;
using HappyPaws.Domain.Appointments;
using HappyPaws.Domain.Customers;
using HappyPaws.Domain.Identity;
using HappyPaws.Domain.Patients;
using HappyPaws.Domain.Queueing;
using Microsoft.EntityFrameworkCore;

namespace HappyPaws.Infrastructure.Persistence.Repositories.Customers;

/// <summary>EF Core implementation of the customer port.</summary>
internal sealed class CustomerRepository(HappyPawsDbContext db) : ICustomerRepository
{
    public void Add(Customer customer) => db.Set<Customer>().Add(customer);

    public Task<Customer?> FindByIdAsync(string customerId, CancellationToken cancellationToken = default) =>
        db.Set<Customer>().AsNoTracking()
            .FirstOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);

    public Task<Customer?> FindTrackedByIdAsync(string customerId, CancellationToken cancellationToken = default) =>
        db.Set<Customer>().FirstOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);

    public async Task<IReadOnlyList<Customer>> WithPhoneAsync(
        string phone,
        CancellationToken cancellationToken = default) =>
        await db.Set<Customer>().AsNoTracking()
            .Where(customer => customer.Phone == phone)
            .OrderBy(customer => customer.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Customer>> UnlinkedWithPhoneDigitsAsync(
        string phoneDigits,
        CancellationToken cancellationToken = default)
    {
        // Narrowed in SQL by the last four digits, which survive any punctuation the counter used,
        // then compared exactly as digits here.
        var tail = $"%{phoneDigits[^Math.Min(4, phoneDigits.Length)..]}";

        var candidates = await db.Set<Customer>()
            .Where(customer => customer.UserId == null
                && EF.Functions.Like(customer.Phone, tail))
            .OrderBy(customer => customer.CreatedAt)
            .ToListAsync(cancellationToken);

        return [.. candidates.Where(customer => UserAccount.NormalisePhone(customer.Phone) == phoneDigits)];
    }

    /// <summary>
    /// "ค้นด้วยชื่อ เบอร์ HN หรือชื่อสัตว์" — one box, four things behind it.
    /// <para>
    /// The two patient columns are reached through the carer links rather than
    /// <c>primary_customer_id</c>, so searching a pet's name finds every person who cares for it,
    /// not only the one it is billed to. A co-owner standing at the counter saying "I'm here with
    /// ลูน่า" is exactly the case that would otherwise return nothing.
    /// </para>
    /// </summary>
    public async Task<CursorPage<Customer>> SearchAsync(
        string? query,
        CursorPageRequest page,
        CancellationToken cancellationToken = default)
    {
        var customers = db.Set<Customer>().AsNoTracking();

        if (query is { Length: > 0 } text)
        {
            var pattern = $"%{text}%";

            customers = customers.Where(customer =>
                EF.Functions.ILike(customer.DisplayName, pattern)
                || EF.Functions.ILike(customer.Phone, pattern)
                || db.Set<PetOwnership>()
                    .Where(link => link.CustomerId == customer.Id && link.RevokedAt == null)
                    .Join(db.Set<Pet>(), link => link.PetId, pet => pet.Id, (_, pet) => pet)
                    .Any(pet =>
                        EF.Functions.ILike(pet.Name, pattern)
                        || EF.Functions.ILike(pet.HospitalNumber, pattern)));
        }

        if (page.Cursor is { Length: > 0 } cursor)
        {
            var (sortKey, id) = Cursor.Decode(cursor);

            customers = customers.Where(customer =>
                customer.CreatedAt < sortKey
                || (customer.CreatedAt == sortKey && string.Compare(customer.Id, id) < 0));
        }

        var limit = page.SafeLimit;

        var rows = await customers
            .OrderByDescending(customer => customer.CreatedAt).ThenByDescending(customer => customer.Id)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > limit;
        var data = hasMore ? rows[..limit] : rows;

        return new CursorPage<Customer>(
            data, hasMore ? Cursor.Encode(data[^1].CreatedAt, data[^1].Id) : null);
    }
}
