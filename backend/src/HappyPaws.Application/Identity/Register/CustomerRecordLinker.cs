using HappyPaws.Application.Customers;
using HappyPaws.Domain.Customers;
using HappyPaws.Domain.Identity;

namespace HappyPaws.Application.Identity.Register;

/// <summary>
/// Gives a new customer login its customer record, for booking without signing up first
/// (<c>POST /booking/guest/verify</c>, <c>docs/contract-extensions.md § 27</c>).
/// <para>
/// <b>The record the counter made is reused, not duplicated.</b> A customer registered at the desk
/// last year should see last year's pets, so the login is linked to the unlinked record with the
/// same number. Only when there is none is a new record made.
/// </para>
/// </summary>
public sealed class CustomerRecordLinker(ICustomerRepository customers)
{
    /// <summary>Must run inside the caller's transaction, after the account has been added.</summary>
    public async Task<(Customer Customer, bool LinkedExisting)> LinkAsync(
        UserAccount account,
        string phone,
        CancellationToken cancellationToken = default)
    {
        var existing = (await customers.UnlinkedWithPhoneDigitsAsync(phone, cancellationToken)).FirstOrDefault();

        if (existing is not null)
        {
            existing.LinkAccount(account.Id);

            return (existing, true);
        }

        var created = Customer.Create(account.DisplayName, phone, account.Email, account.Id);
        customers.Add(created);

        return (created, false);
    }
}
