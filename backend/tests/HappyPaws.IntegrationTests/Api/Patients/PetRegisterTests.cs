using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HappyPaws.Domain.Access;
using HappyPaws.IntegrationTests.Fixtures;

namespace HappyPaws.IntegrationTests.Api.Patients;

/// <summary>
/// The patient register: register one, look one up, and read its file.
/// </summary>
[Collection(nameof(ApiCollection))]
public class PetRegisterTests(ApiFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly string[] RegistryScopes =
    [
        Scopes.Patient.Read, Scopes.Patient.Write, Scopes.Record.Read, Scopes.Record.Write, Scopes.Audit.Read,
    ];

    private HttpClient Counter(SeededClinic clinic, params string[] scopes) =>
        fixture.Authenticated(TestTokens.Staff(
            fixture,
            clinic.StaffUserId,
            clinic.StaffId,
            scopes.Length == 0 ? RegistryScopes : scopes,
            [clinic.BranchId]));

    [Fact]
    public async Task Registering_a_patient_issues_an_HN_and_links_the_owner_both_ways()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var counter = Counter(clinic);

        var response = await counter.PostAsJsonAsync(
            "/staff/pets",
            new
            {
                name = "มิโล",
                species = "แมว",
                breed = "วิเชียรมาศ",
                primary_customer_id = clinic.CustomerId,
            },
            Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var pet = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        var petId = pet.GetProperty("id").GetString()!;

        // "ออก HN อัตโนมัติ" — the server issues it; the request never carries one.
        Assert.StartsWith("HN-", pet.GetProperty("hospital_number").GetString(), StringComparison.Ordinal);
        Assert.Equal(clinic.CustomerId, pet.GetProperty("primary_customer_id").GetString());

        // "ผูกเจ้าของหลัก" is written twice, and this is the half that governs access.
        var detail = await counter.GetFromJsonAsync<JsonElement>($"/staff/pets/{petId}", Token);
        var carers = detail.GetProperty("carers");

        Assert.Equal(1, carers.GetArrayLength());
        Assert.True(carers[0].GetProperty("is_primary").GetBoolean());
        Assert.Equal(clinic.CustomerId, carers[0].GetProperty("customer_id").GetString());
    }

    [Fact]
    public async Task Two_patients_registered_together_get_different_hospital_numbers()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var counter = Counter(clinic);

        var numbers = new List<string>();

        foreach (var name in new[] { "มิโล", "ข้าวปุ้น" })
        {
            var created = await counter.PostAsJsonAsync(
                "/staff/pets",
                new { name, species = "แมว", primary_customer_id = clinic.CustomerId },
                Token);

            created.EnsureSuccessStatusCode();

            var pet = await created.Content.ReadFromJsonAsync<JsonElement>(Token);
            numbers.Add(pet.GetProperty("hospital_number").GetString()!);
        }

        // The whole reason HN allocation takes an advisory lock rather than counting rows.
        Assert.Equal(2, numbers.Distinct().Count());
    }

    [Fact]
    public async Task A_microchip_already_on_another_patient_is_refused()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var counter = Counter(clinic);

        var chip = $"900{Random.Shared.Next(100_000_000, 999_999_999)}";
        object Body(string name) => new
        {
            name,
            species = "สุนัข",
            primary_customer_id = clinic.CustomerId,
            microchip_number = chip,
        };

        (await counter.PostAsJsonAsync("/staff/pets", Body("ตัวแรก"), Token)).EnsureSuccessStatusCode();

        var second = await counter.PostAsJsonAsync("/staff/pets", Body("ตัวที่สอง"), Token);

        // A chip identifies exactly one animal in the world; a second patient carrying it is a typo
        // or a patient already registered, and both are worth stopping before a duplicate record
        // exists.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
    }

    [Fact]
    public async Task The_register_hides_closed_records_until_asked_for_them()
    {
        var clinic = await ClinicSeed.ClinicAsync(fixture, cancellationToken: Token);
        using var counter = Counter(clinic);

        (await counter.PostAsJsonAsync(
            $"/staff/pets/{clinic.PetId}/deceased", new { }, Token)).EnsureSuccessStatusCode();

        var live = await counter.GetFromJsonAsync<JsonElement>(
            $"/staff/pets?customer_id={clinic.CustomerId}", Token);
        var all = await counter.GetFromJsonAsync<JsonElement>(
            $"/staff/pets?customer_id={clinic.CustomerId}&include_deceased=true", Token);

        Assert.DoesNotContain(
            live.GetProperty("data").EnumerateArray(),
            pet => pet.GetProperty("id").GetString() == clinic.PetId);

        Assert.Contains(
            all.GetProperty("data").EnumerateArray(),
            pet => pet.GetProperty("id").GetString() == clinic.PetId);
    }
}
