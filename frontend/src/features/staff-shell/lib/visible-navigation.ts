import type { StaffContext } from '@/features/account/lib/staff-context';
import { staffNavigation } from '../content/staff-navigation';
import type { VisibleNavGroup } from '../types/staff-shell.types';

/**
 * The menu this session may see: only the screens its scopes can use, and only the groups left
 * with an entry in them.
 *
 * That is `GET /me` used for what the contract says it is for ("บอกว่า UI ต้องเปิดเมนูใดให้บัญชีนี้")
 * and it is a convenience only: typing the address of a hidden screen reaches a page whose data the
 * backend then refuses.
 */
export function visibleNavigation(context: StaffContext): VisibleNavGroup[] {
  return staffNavigation.flatMap((group) => {
    const items = group.items
      .filter((item) => item.scopes.some(context.can))
      .map((item) => ({
        href: item.href,
        section: item.href,
        label: item.label,
        icon: item.icon,
        badge: item.badge,
      }));

    return items.length > 0 ? [{ key: group.key, label: group.label, items }] : [];
  });
}
