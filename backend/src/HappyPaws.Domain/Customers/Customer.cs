using HappyPaws.Domain.Common;

namespace HappyPaws.Domain.Customers;

/// <summary>
/// A pet owner as a clinic record — <c>cus_1180</c>.
/// <para>
/// Deliberately separate from <c>UserAccount</c>. The counter creates customers who have never
/// signed in ("สร้างจากเคาน์เตอร์"), and an invitation later attaches a portal account
/// (<c>POST /staff/customers/{id}/invite</c>). Folding the two together would make a login a
/// precondition for being treated, which is not how a clinic works.
/// </para>
/// <para>
/// Owned by the Customer module. Defined here because an appointment is always for a customer;
/// the module's own endpoints land with that module.
/// </para>
/// </summary>
public sealed class Customer : Entity
{
    private Customer()
    {
    }

    /// <summary>The portal account, once the customer has accepted an invitation. Null until then.</summary>
    public string? UserId { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>Primary contact and the clinic's duplicate check ("ตรวจซ้ำด้วยเบอร์โทร").</summary>
    public string Phone { get; private set; } = string.Empty;

    public string? Email { get; private set; }

    public bool IsActive { get; private set; } = true;

    public static Customer Create(string displayName, string phone, string? email = null, string? userId = null)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("invalid_customer", "ต้องระบุชื่อลูกค้า");
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new DomainException("invalid_customer", "ต้องระบุเบอร์โทรศัพท์");
        }

        return new Customer
        {
            Id = EntityId.New(EntityId.Customer),
            DisplayName = displayName.Trim(),
            Phone = phone.Trim(),
            Email = email?.Trim(),
            UserId = userId,
        };
    }

    /// <summary>Attaches the online account created when the customer proves their number.</summary>
    public void LinkAccount(string userId) => UserId = userId;
}
