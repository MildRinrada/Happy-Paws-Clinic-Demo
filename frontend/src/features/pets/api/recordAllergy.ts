import { staffApi } from '@/lib/api/server-client';
import type { AllergySeverity, PetAllergy } from '../types/pet.types';

/** `POST /staff/pets/{id}/allergies` — needs `record:write`. */
export function recordAllergy(
  petId: string,
  allergy: { substance: string; severity: AllergySeverity; reaction?: string },
): Promise<PetAllergy> {
  return staffApi().post<PetAllergy>(`/staff/pets/${encodeURIComponent(petId)}/allergies`, { body: allergy });
}
