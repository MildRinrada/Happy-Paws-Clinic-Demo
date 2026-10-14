using System.Net;
using System.Net.Http.Json;
using HappyPaws.Domain.Access;
using HappyPaws.IntegrationTests.Fixtures;
using static HappyPaws.IntegrationTests.Fixtures.RosterScenario;

namespace HappyPaws.IntegrationTests.Api.Scheduling;

/// <summary>
/// <c>GET /staff/schedules/assignment-rules</c> (<c>docs/contract-extensions.md § 48</c>): who may
/// read the clinic's case-assignment rules.
/// </summary>
[Collection(nameof(ApiCollection))]
public class AssignmentRulesReadTests(ApiFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reading_the_rules_needs_schedule_read_and_nothing_more()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var reader = fixture.StaffOf(clinic, Scopes.Schedule.Read);
        using var outsider = fixture.StaffOf(clinic, Scopes.Appointment.Read);

        Assert.Equal(HttpStatusCode.OK, (await reader.GetAsync("/staff/schedules/assignment-rules", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync("/staff/schedules/assignment-rules", Token)).StatusCode);
    }
}
