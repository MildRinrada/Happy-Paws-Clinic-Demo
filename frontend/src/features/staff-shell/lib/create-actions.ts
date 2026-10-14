import { appointmentPaths } from '@/features/appointments/lib/appointment-paths';
import { customerPaths } from '@/features/customers/lib/customer-paths';
import { Scope } from '@/lib/auth/scopes';
import type { CreateAction, CreateActionKey } from '../types/staff-shell.types';

/**
 * The counter's everyday jobs, each pointing at the screen that already does it. Issuing a walk-in
 * ticket is the dialog on the queue page, which needs the queue on screen as well. Listed the
 * commonest first.
 */
const actions: { key: CreateActionKey; href: string; label: string; scopes: string[] }[] = [
  { key: 'book', href: appointmentPaths.book(), label: 'สร้างนัด', scopes: [Scope.AppointmentWrite] },
  { key: 'issueTicket', href: '/queue', label: 'ออกบัตรคิว', scopes: [Scope.QueueRead, Scope.QueueWrite] },
  { key: 'register', href: customerPaths.register, label: 'ลงทะเบียนลูกค้าใหม่', scopes: [Scope.CustomerWrite] },
];

/**
 * The top bar's "+ สร้าง" menu: each job shown only when the session holds every scope its page
 * needs. Empty when none apply, and the button is then not drawn.
 */
export function createActions(can: (scope: string) => boolean): CreateAction[] {
  return actions.filter((action) => action.scopes.every(can)).map(({ key, href, label }) => ({ key, href, label }));
}
