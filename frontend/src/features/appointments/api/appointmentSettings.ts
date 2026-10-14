import { staffApi } from '@/lib/api/server-client';
import type { AppointmentTypes } from '../types/appointment-settings.types';

/**
 * `GET /staff/appointment-types` (docs/contract-extensions.md § 23) — `appointment:read`, since the
 * booking form picks from it. The answer carries `version`.
 */
export function getAppointmentTypes(): Promise<AppointmentTypes> {
  return staffApi().get<AppointmentTypes>('/staff/appointment-types');
}
