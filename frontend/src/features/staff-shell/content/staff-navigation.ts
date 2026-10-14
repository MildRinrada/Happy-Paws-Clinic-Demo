import { Scope } from '@/lib/auth/scopes';
import type { NavBadgeKey, StaffIconName } from '../types/staff-shell.types';

export interface StaffNavItem {
  href: string;
  label: string;
  icon: StaffIconName;
  /** The scopes the screens behind the link are built on; holding any one shows the link. */
  scopes: string[];
  /** The count of waiting work drawn beside the label, when there is one. */
  badge?: NavBadgeKey;
}

export interface StaffNavGroup {
  key: string;
  label: string;
  items: StaffNavItem[];
}

/**
 * The console's menu, grouped the way a day at the clinic runs: what is happening now, then the
 * register of owners and their pets. A group whose entries this session cannot use is not drawn at
 * all.
 */
export const staffNavigation: StaffNavGroup[] = [
  {
    key: 'today',
    label: 'งานวันนี้',
    items: [
      { href: '/queue', label: 'คิววันนี้', icon: 'queue', scopes: [Scope.QueueRead], badge: 'queue' },
      { href: '/appointments', label: 'ปฏิทินนัด', icon: 'calendar', scopes: [Scope.AppointmentRead] },
    ],
  },
  {
    key: 'care',
    label: 'ทะเบียน',
    items: [{ href: '/customers', label: 'ลูกค้าและสัตว์', icon: 'customers', scopes: [Scope.CustomerRead] }],
  },
];
