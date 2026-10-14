namespace HappyPaws.Domain.Access;

/// <summary>
/// Scopes that read or write clinical and financial records, or change who can do what. A person
/// holding any of them must have passed 2FA in the session they act from
/// (<c>TwoFactorAuthorizationHandler</c>).
/// </summary>
public static class SecondFactorScopes
{
    public static IReadOnlyList<string> All { get; } =
    [
        Scopes.Record.Read,
        Scopes.Record.Write,
        Scopes.Record.Sign,
        Scopes.Consult.Write,
        Scopes.Prescription.Write,
        Scopes.Payment.Refund,
        Scopes.Payment.Payout,
        Scopes.Settings.Danger,
        Scopes.Role.Manage,
    ];
}
