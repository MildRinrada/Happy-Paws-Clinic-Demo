import type { PetSummary } from '@/features/pets/types/pet.types';

export interface Customer {
  id: string;
  version: number;
  display_name: string;
  phone: string;
  email?: string;
  has_portal_account: boolean;
  is_active: boolean;
  created_at: string;
}

/** `GET /staff/customers/{id}` — "ข้อมูลติดต่อ สัตว์ทั้งหมด". */
export interface CustomerDetail {
  customer: Customer;
  pets: PetSummary[];
}

/** `POST /staff/customers`. `allow_duplicate_phone` only after a `409 duplicate_customer`. */
export interface NewCustomer {
  display_name: string;
  phone: string;
  email?: string;
  allow_duplicate_phone?: boolean;
}
