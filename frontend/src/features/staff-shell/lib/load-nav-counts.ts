import type { StaffContext } from '@/features/account/lib/staff-context';
import { tolerant } from '@/lib/api/tolerant-read';
import { Scope } from '@/lib/auth/scopes';
import type { NavCounts } from '../types/staff-shell.types';
import { waitingTickets } from './nav-count-probes';

/**
 * The menu's badges. The queue's is asked for only with the scope its own page needs, and only for
 * the branch in view. A read that is refused or fails leaves its badge out, and so does a count of
 * zero: the menu never shows a number it could not read.
 */
export async function loadNavCounts(context: StaffContext): Promise<NavCounts> {
  const branchId = context.branch?.id;

  if (!branchId || !context.can(Scope.QueueRead)) {
    return {};
  }

  const queue = await tolerant(() => waitingTickets(branchId));

  return queue ? { queue } : {};
}
