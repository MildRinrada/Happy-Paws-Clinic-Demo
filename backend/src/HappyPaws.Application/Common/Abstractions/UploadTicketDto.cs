namespace HappyPaws.Application.Common.Abstractions;

/// <summary>Where the client sends the file: <c>PUT</c> the bytes to <c>url</c> with <c>headers</c>.</summary>
public sealed record UploadTicketDto(string Url, string Method, IReadOnlyDictionary<string, string> Headers, DateTimeOffset ExpiresAt)
{
    public static UploadTicketDto From(UploadTicket ticket) => new(ticket.Url, ticket.Method, ticket.Headers, ticket.ExpiresAt);
}
