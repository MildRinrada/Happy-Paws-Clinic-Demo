using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HappyPaws.Domain.Access;
using HappyPaws.IntegrationTests.Fixtures;

namespace HappyPaws.IntegrationTests.Api.Staff;

/// <summary>
/// The staff list, and changing or ending someone's place on it.
/// </summary>
[Collection(nameof(ApiCollection))]
public class StaffMembersTests(ApiFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<JsonElement> BodyAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Token);

    private static IEnumerable<string?> Ids(JsonElement page) =>
        page.GetProperty("data").EnumerateArray().Select(member => member.GetProperty("id").GetString());

    /// <summary>A clinic, a manager at it, a role the manager may hand out, and one accepted member.</summary>
    private async Task<(SeededClinic Clinic, HttpClient Manager, string RoleName, AcceptedMember Member)> ArrangeAsync()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        var manager = fixture.Manager(clinic, Scopes.Queue.Read, Scopes.Patient.Read, Scopes.Appointment.Read);
        var (_, roleName) = await StaffScenario.CreateRoleAsync(manager, [Scopes.Queue.Read], Token);

        var member = await StaffScenario.AddMemberAsync(
            fixture, StaffScenario.NewEmail(), [roleName], [clinic.BranchId], Token);

        return (clinic, manager, roleName, member);
    }

    [Fact]
    public async Task The_list_shows_who_works_at_a_branch_in_the_shape_me_uses()
    {
        var (clinic, manager, roleName, member) = await ArrangeAsync();
        using var _ = manager;

        var page = await manager.GetFromJsonAsync<JsonElement>($"/staff/members?branch={clinic.BranchId}", Token);
        var listed = page.GetProperty("data").EnumerateArray()
            .Single(entry => entry.GetProperty("id").GetString() == member.StaffId);

        Assert.Equal(member.Email, listed.GetProperty("email").GetString());
        Assert.Equal("active", listed.GetProperty("status").GetString());
        Assert.Equal([roleName], listed.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
        Assert.Equal([clinic.BranchId], listed.GetProperty("branches").EnumerateArray().Select(b => b.GetString()));
        Assert.True(listed.GetProperty("two_factor_enabled").GetBoolean());

        // The contract's list envelope, from a page that was returned without a wrapper.
        Assert.True(page.TryGetProperty("page", out var _));
    }

    [Fact]
    public async Task A_branch_bound_reader_does_not_see_another_branchs_staff()
    {
        var (clinic, manager, _, member) = await ArrangeAsync();
        using var _ = manager;

        var elsewhere = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var outsider = fixture.Manager(elsewhere);

        var page = await outsider.GetFromJsonAsync<JsonElement>("/staff/members?limit=100", Token);

        Assert.DoesNotContain(member.StaffId, Ids(page));

        // And asking for that branch outright is refused rather than answered with an empty page.
        var response = await outsider.GetAsync($"/staff/members?branch={clinic.BranchId}", Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_status_is_a_validation_error_not_an_empty_list()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var manager = fixture.Manager(clinic);

        var response = await manager.GetAsync("/staff/members?status=on-holiday", Token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/staff/members", Scopes.Staff.Read)]
    [InlineData("GET", "/staff/staff-types", Scopes.Staff.Read)]
    public async Task Every_staff_route_refuses_a_caller_without_its_scope(string method, string path, string required)
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);

        using var underscoped = fixture.Authenticated(TestTokens.Staff(
            fixture,
            clinic.StaffUserId,
            clinic.StaffId,
            [.. StaffScenario.ManagerScopes.Where(scope => scope != required)],
            [clinic.BranchId]));

        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        if (method != "GET")
        {
            request.Content = JsonContent.Create(new { });
        }

        var response = await underscoped.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
