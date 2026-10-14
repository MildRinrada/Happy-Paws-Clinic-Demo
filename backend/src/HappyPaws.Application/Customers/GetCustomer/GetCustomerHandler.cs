using HappyPaws.Application.Common.Errors;
using HappyPaws.Application.Customers.Dtos;
using HappyPaws.Application.Patients;
using HappyPaws.Application.Patients.Dtos;

namespace HappyPaws.Application.Customers.GetCustomer;

/// <summary>
/// <c>GET /staff/customers/{id}</c> — "ข้อมูลติดต่อ สัตว์ทั้งหมด".
/// </summary>
public sealed record GetCustomerQuery(string CustomerId);

/// <summary>
/// One customer, as the counter needs to see them: who this is and which animals are theirs.
/// <para>
/// Not audited, deliberately. A receptionist opens dozens of these an hour, and logging them would
/// drown the rows the access log exists for. See <c>Domain/Auditing/AuditActions.cs</c>.
/// </para>
/// </summary>
public sealed class GetCustomerHandler(
    ICustomerRepository customers,
    IPetRepository pets)
{
    public async Task<CustomerDetailDto> HandleAsync(
        GetCustomerQuery query,
        CancellationToken cancellationToken = default)
    {
        var customer = await customers.FindByIdAsync(query.CustomerId, cancellationToken)
            ?? throw new NotFoundException("customer", query.CustomerId);

        var owned = await pets.ForCustomerAsync(customer.Id, cancellationToken);

        return new CustomerDetailDto(
            CustomerDto.From(customer),
            [.. owned.Select(PetSummaryDto.From)]);
    }
}
