using HappyPaws.Application.Patients.Dtos;
using HappyPaws.Domain.Customers;

namespace HappyPaws.Application.Customers.Dtos;

/// <summary>A customer as search and the counter's list return them.</summary>
public sealed record CustomerDto(
    string Id,
    uint Version,
    string DisplayName,
    string Phone,
    string? Email,
    bool HasPortalAccount,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    public static CustomerDto From(Customer customer) =>
        new(
            customer.Id,
            customer.Version,
            customer.DisplayName,
            customer.Phone,
            customer.Email,
            customer.UserId is not null,
            customer.IsActive,
            customer.CreatedAt);
}

/// <summary>
/// One customer in full — <c>GET /staff/customers/{id}</c>, "ข้อมูลติดต่อ สัตว์ทั้งหมด".
/// <para>
/// Both in one response, because both are what the counter is looking at while the person stands
/// in front of them.
/// </para>
/// </summary>
public sealed record CustomerDetailDto(
    CustomerDto Customer,
    IReadOnlyList<PetSummaryDto> Pets);
