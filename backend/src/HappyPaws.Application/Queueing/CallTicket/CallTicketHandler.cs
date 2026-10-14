using HappyPaws.Application.Common.Abstractions;
using HappyPaws.Application.Common.Concurrency;
using HappyPaws.Application.Queueing.Dtos;
using HappyPaws.Domain.Queueing;

namespace HappyPaws.Application.Queueing.CallTicket;

/// <summary><c>POST /staff/queue/{id}/call</c> — "เรียกคิว".</summary>
public sealed record CallTicketCommand(string TicketId, uint? IfMatchVersion = null);

/// <summary>
/// Calls a patient forward.
/// <para>
/// The ticket is committed first; the SSE event goes out afterwards, outside the transaction, so a
/// slow subscriber can never hold a row lock or roll back a call the receptionist has already
/// announced out loud.
/// </para>
/// </summary>
public sealed class CallTicketHandler(
    QueueAccess access,
    IQueueEventStream events,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<QueueTicketDto> HandleAsync(
        CallTicketCommand command,
        CancellationToken cancellationToken = default)
    {
        var staffId = currentUser.RequireStaffId();
        QueueTicket? called = null;

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var ticket = await access.ForStaffAsync(command.TicketId, token);

            ConcurrencyGuard.Ensure(ticket, command.IfMatchVersion);

            ticket.Call(staffId, clock.UtcNow);
            called = ticket;
        }, cancellationToken);

        events.Publish(new QueueEvent(
            QueueEventTypes.TicketCalled, called!.BranchId, called.Id, called.CustomerId));

        return QueueTicketDto.From(called);
    }
}
