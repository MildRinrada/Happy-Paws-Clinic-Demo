import type { Metadata } from 'next';
import { Alert } from '@/components/ui/alert';
import { Badge } from '@/components/ui/badge';
import { PageHeader } from '@/components/ui/page-header';
import { loadStaffContext } from '@/features/account/lib/staff-context';
import { AllergiesCard } from '@/features/pets/components/profile/allergies-card';
import { EditPetCard } from '@/features/pets/components/profile/edit-pet-card';
import { OwnersCard } from '@/features/pets/components/profile/owners-card';
import { PetFacts } from '@/features/pets/components/profile/pet-facts';
import { RecordDeathCard } from '@/features/pets/components/profile/record-death-card';
import { UndoDeathCard } from '@/features/pets/components/profile/undo-death-card';
import { petProfile } from '@/features/pets/content/pet-profile';
import { recordDeath } from '@/features/pets/content/record-death';
import { loadPetProfile, type PetProfile } from '@/features/pets/lib/load-pet-profile';
import { ApiError } from '@/lib/api/api-error';
import { Scope } from '@/lib/auth/scopes';
import { authed } from '@/lib/auth/session';
import { formatLongDate } from '@/lib/format/datetime';

export const metadata: Metadata = { title: petProfile.metaTitle };

/**
 * One patient, as the vet and the counter look them up: who they are, what they must not be
 * given, and who brings them in.
 */
export default async function PetPage({ params }: { params: Promise<{ id: string }> }) {
  const [context, { id }] = await Promise.all([loadStaffContext(), params]);
  const text = petProfile;

  if (!context?.can(Scope.PatientRead)) {
    return <Alert tone="info">{text.noAccess}</Alert>;
  }

  let profile: PetProfile;
  try {
    profile = await authed(() => loadPetProfile(id));
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) return <Alert>{text.notFound}</Alert>;
    if (error instanceof ApiError && error.status === 403) return <Alert>{error.message}</Alert>;
    throw error;
  }

  const { pet, allergies } = profile.detail;

  // A closed record takes no new allergy or carer: those forms are hidden, as nothing they record
  // can matter any more.
  const alive = !pet.is_deceased;
  const canRecord = context.can(Scope.RecordWrite);
  const canWritePatient = context.can(Scope.PatientWrite);

  return (
    <div className="space-y-6">
      <PageHeader
        title={
          <span className="flex flex-wrap items-center gap-2">
            {pet.name}
            <span className="rounded-md bg-ink-100 px-2 py-0.5 font-mono text-sm font-normal text-ink-700">{pet.hospital_number}</span>
            {pet.is_deceased && pet.deceased_at && <Badge>{text.deceased(formatLongDate(pet.deceased_at))}</Badge>}
          </span>
        }
        subtitle={[pet.species, pet.breed].filter(Boolean).join(' / ')}
      />

      {pet.is_deceased && <Alert tone="info">{recordDeath.closedNote}</Alert>}

      <div className="grid gap-6 lg:grid-cols-[1fr_22rem]">
        <div className="min-w-0 space-y-6">
          <AllergiesCard petId={pet.id} allergies={allergies} canRecord={alive && canRecord} />
          <OwnersCard petId={pet.id} owners={profile.owners} canManage={alive && canWritePatient} />
        </div>

        <div className="space-y-6">
          <PetFacts pet={pet} />
          {canWritePatient && <EditPetCard pet={pet} />}
          {canWritePatient && <RecordDeathCard petId={pet.id} deceased={pet.is_deceased} />}
          {canWritePatient && <UndoDeathCard petId={pet.id} deceased={pet.is_deceased} />}
        </div>
      </div>
    </div>
  );
}
