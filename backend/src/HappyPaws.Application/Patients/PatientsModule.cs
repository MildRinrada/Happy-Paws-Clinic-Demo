using HappyPaws.Application.Patients.CreatePet;
using HappyPaws.Application.Patients.GetPet;
using HappyPaws.Application.Patients.ListPets;
using HappyPaws.Application.Patients.ManageCarers;
using HappyPaws.Application.Patients.MarkPetDeceased;
using HappyPaws.Application.Patients.RecordAllergy;
using HappyPaws.Application.Patients.UndoPetDeceased;
using HappyPaws.Application.Patients.UpdatePet;
using Microsoft.Extensions.DependencyInjection;

namespace HappyPaws.Application.Patients;

/// <summary>Registers the patient registry, its carer links, and the Tier-2 clinical additions.</summary>
public static class PatientsModule
{
    public static IServiceCollection AddPatientsModule(this IServiceCollection services)
    {
        services.AddScoped<ListPetsHandler>();
        services.AddScoped<CreatePetHandler>();
        services.AddScoped<GetPetHandler>();
        services.AddScoped<AddCarerHandler>();
        services.AddScoped<RemoveCarerHandler>();

        // Built earlier, with the consultation module: prescriptions have to check allergies
        // against something, and a patient can be deceased with nothing able to say so.
        services.AddScoped<RecordAllergyHandler>();
        services.AddScoped<MarkPetDeceasedHandler>();

        // contract-extensions § 28 and § 29: staff's edit of the identity card, and taking back a
        // death recorded by mistake.
        services.AddScoped<UpdatePetHandler>();
        services.AddScoped<UndoPetDeceasedHandler>();



        // The owner's side: their pets, their edits, and the portal home.

        return services;
    }
}
