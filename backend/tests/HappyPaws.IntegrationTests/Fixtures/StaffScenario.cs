using System.Net.Http.Json;
using System.Text.Json;
using HappyPaws.Application.Identity;
using HappyPaws.Domain.Access;
using HappyPaws.Domain.Identity;
using HappyPaws.Domain.Staff;
using HappyPaws.Infrastructure.Identity;
using HappyPaws.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HappyPaws.IntegrationTests.Fixtures;

/// <summary>A member of staff with what they need to sign in.</summary>
public sealed record AcceptedMember(
    string Email,
    string Password,
    string TotpSecret,
    string StaffId,
    string UserId);

/// <summary>
/// The staff-management helpers the tests share: a manager's client, roles made through the API,
/// and members added with a password and a second factor.
/// </summary>
public static class StaffScenario
{
    public const string Password = "a-long-enough-password";

    /// <summary>What an administrator of staff and roles holds, for the tests that are not about scopes.</summary>
    public static readonly string[] ManagerScopes =
    [
        Scopes.Staff.Read, Scopes.Staff.Manage, Scopes.Role.Read, Scopes.Role.Manage,
    ];

    /// <summary>
    /// A manager's client. <paramref name="scopes"/> are in addition to the four management
    /// scopes, because a manager may only hand out what they hold themselves.
    /// </summary>
    public static HttpClient Manager(this ApiFixture fixture, SeededClinic clinic, params string[] scopes) =>
        fixture.Authenticated(TestTokens.Staff(
            fixture,
            clinic.StaffUserId,
            clinic.StaffId,
            [.. ManagerScopes, .. scopes],
            [clinic.BranchId]));

    public static string NewEmail(string prefix = "staff") => $"{prefix}-{Guid.NewGuid():N}@happypaws.test";

    /// <summary>Creates a role through the API and returns its name.</summary>
    public static async Task<(string Id, string Name)> CreateRoleAsync(
        HttpClient manager,
        IReadOnlyList<string> scopes,
        CancellationToken cancellationToken)
    {
        var name = $"role-{Guid.NewGuid():N}";

        var response = await manager.PostAsJsonAsync("/staff/roles", new { name, scopes }, cancellationToken);
        response.EnsureSuccessStatusCode();

        var role = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

        return (role.GetProperty("id").GetString()!, name);
    }

    /// <summary>
    /// Adds a member of staff holding the named roles, with a password and a second factor, straight
    /// into the database through the production factories and hasher.
    /// </summary>
    public static async Task<AcceptedMember> AddMemberAsync(
        ApiFixture fixture,
        string email,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> branches,
        CancellationToken cancellationToken)
    {
        using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyPawsDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var roleIds = await db.Set<Role>()
            .Where(role => roles.Contains(role.Name))
            .Select(role => role.Id)
            .ToListAsync(cancellationToken);

        var account = UserAccount.CreateStaff("สพ.ญ. ทดสอบ ระบบ", email, hasher.Hash(Password));
        var secret = new TotpService().Enrol(email).Secret;
        account.EnrolTwoFactor(TwoFactorMethod.Totp, secret);

        var membership = StaffMembership.Create(
            account.Id,
            staffType: "veterinarian",
            roleIds: roleIds,
            branchIds: branches,
            licenseNo: "ส.พ. 06120");

        db.Set<UserAccount>().Add(account);
        db.Set<StaffMembership>().Add(membership);
        await db.SaveChangesAsync(cancellationToken);

        return new AcceptedMember(email, Password, secret, membership.Id, account.Id);
    }
}
