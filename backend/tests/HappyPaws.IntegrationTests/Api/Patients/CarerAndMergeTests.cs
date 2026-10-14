using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HappyPaws.Domain.Access;
using HappyPaws.IntegrationTests.Fixtures;

namespace HappyPaws.IntegrationTests.Api.Patients;

/// <summary>
/// Who may reach a patient, and what happens when two customer records turn out to be one person.
/// <para>
/// The carer tests matter more than they look: these two routes are the access-control surface of
/// the entire portal.
/// </para>
/// </summary>
[Collection(nameof(ApiCollection))]
public class CarerAndMergeTests(ApiFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly string[] CounterScopes =
    [
        Scopes.Customer.Read, Scopes.Customer.Write, Scopes.Customer.Merge,
        Scopes.Patient.Read, Scopes.Patient.Write, Scopes.Record.Read,
    ];

    private HttpClient Counter(SeededClinic clinic) =>
        fixture.Authenticated(TestTokens.Staff(
            fixture, clinic.StaffUserId, clinic.StaffId, CounterScopes, [clinic.BranchId]));

    private async Task<string> CustomerAsync(HttpClient counter, string name)
    {
        var response = await counter.PostAsJsonAsync(
            "/staff/customers",
            new { display_name = name, phone = $"08{Random.Shared.Next(10_000_000, 99_999_999)}" },
            Token);

        response.EnsureSuccessStatusCode();

        var customer = await response.Content.ReadFromJsonAsync<JsonElement>(Token);

        return customer.GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task A_co_owner_gains_and_then_loses_access_without_losing_the_record_of_it()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var counter = Counter(clinic);

        var relative = await CustomerAsync(counter, "คุณป้า");

        var added = await counter.PostAsJsonAsync(
            $"/staff/pets/{clinic.PetId}/owners",
            new { customer_id = relative, may_view_history = false },
            Token);

        Assert.Equal(HttpStatusCode.Created, added.StatusCode);

        var carer = await added.Content.ReadFromJsonAsync<JsonElement>(Token);

        // "กำหนดสิทธิ์ดูประวัติ" — a relative can bring the animal in without reading its file.
        Assert.False(carer.GetProperty("may_view_history").GetBoolean());
        Assert.False(carer.GetProperty("is_primary").GetBoolean());

        var removed = await counter.DeleteAsync(
            $"/staff/pets/{clinic.PetId}/owners/{relative}", Token);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        var detail = await counter.GetFromJsonAsync<JsonElement>($"/staff/pets/{clinic.PetId}", Token);
        var closed = detail.GetProperty("carers").EnumerateArray()
            .Single(link => link.GetProperty("customer_id").GetString() == relative);

        // "ถอนสิทธิ์เข้าถึง ไม่ลบประวัติ" — the link is closed, not erased.
        Assert.True(closed.TryGetProperty("revoked_at", out _));
    }

    [Fact]
    public async Task Re_adding_a_carer_updates_their_access_instead_of_failing()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var counter = Counter(clinic);

        var relative = await CustomerAsync(counter, "คุณลุง");

        (await counter.PostAsJsonAsync(
            $"/staff/pets/{clinic.PetId}/owners",
            new { customer_id = relative, may_view_history = false },
            Token)).EnsureSuccessStatusCode();

        var again = await counter.PostAsJsonAsync(
            $"/staff/pets/{clinic.PetId}/owners",
            new { customer_id = relative, may_view_history = true },
            Token);

        again.EnsureSuccessStatusCode();

        var carer = await again.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.True(carer.GetProperty("may_view_history").GetBoolean());
    }

    [Fact]
    public async Task The_primary_carer_cannot_be_removed()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var counter = Counter(clinic);

        var response = await counter.DeleteAsync(
            $"/staff/pets/{clinic.PetId}/owners/{clinic.CustomerId}", Token);

        // Removing the last carer would orphan the record and everything that hangs off the owner.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
