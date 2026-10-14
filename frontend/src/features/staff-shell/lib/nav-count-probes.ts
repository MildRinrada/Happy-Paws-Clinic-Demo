import { getQueueBoard } from '@/features/queue/api/getQueueBoard';
import type { NavCount } from '../types/staff-shell.types';

/** Tickets in the board's "รอเรียก" column: `waiting` and `skipped`. `null` when nobody is waiting. */
export async function waitingTickets(branchId: string): Promise<NavCount | null> {
  const board = await getQueueBoard(branchId);
  const count = board.tickets.filter((ticket) => ticket.status === 'waiting' || ticket.status === 'skipped').length;

  return count > 0 ? { count, more: false } : null;
}
