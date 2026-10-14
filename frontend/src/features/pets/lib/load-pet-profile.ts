import { getCustomer } from '@/features/customers/api/getCustomer';
import { optional } from '@/lib/api/api-error';
import { getPet } from '../api/getPet';
import type { PetDetail } from '../types/pet.types';

export interface PetOwner {
  customerId: string;
  name?: string;
  phone?: string;
  isPrimary: boolean;
  mayViewHistory: boolean;
}

export interface PetProfile {
  detail: PetDetail;
  owners: PetOwner[];
}

/**
 * One patient's page. The patient is the read the page cannot do without; the owners' names are
 * each read under their own scope and may be absent.
 */
export async function loadPetProfile(petId: string): Promise<PetProfile> {
  const detail = await getPet(petId);

  // Live links only: a revoked carer no longer brings the pet in.
  const carers = (detail.carers ?? []).filter((carer) => !carer.revoked_at);
  const links = carers.length > 0
    ? carers
    : [{ customer_id: detail.pet.primary_customer_id, is_primary: true, may_view_history: true }];

  const customers = await Promise.all(links.map((link) => optional(getCustomer(link.customer_id))));

  return {
    detail,
    owners: links
      .map((link, index) => ({
        customerId: link.customer_id,
        name: customers[index]?.customer.display_name,
        phone: customers[index]?.customer.phone,
        isPrimary: link.is_primary,
        mayViewHistory: link.may_view_history,
      }))
      .sort((a, b) => Number(b.isPrimary) - Number(a.isPrimary)),
  };
}
