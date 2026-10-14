/**
 * The public site's header links. Edit the menu here, not in the header components.
 *
 * A menu link goes either to a page of its own or to a section of the home page (the `id` on that
 * section). The call to action goes to booking, which needs no account.
 */
export interface SiteLink {
  label: string;
  href: string;
}

export const mainNavLinks: SiteLink[] = [
  { label: 'บริการ', href: '/services' },
  { label: 'ทีมของเรา', href: '/team' },
  { label: 'เกี่ยวกับคลินิก', href: '/about' },
  { label: 'บทความ', href: '/articles' },
  { label: 'ติดต่อ', href: '/contact' },
];

export const signInLink: SiteLink = { label: 'เข้าสู่ระบบ', href: '/login' };

export const bookLink: SiteLink = { label: 'จองนัดหมาย', href: '/book' };

/**
 * Shown instead of sign-in to someone already signed in. It goes to the sign-in page on purpose:
 * that page sends a member of staff to the console.
 */
export const accountLink: SiteLink = { label: 'บัญชีของฉัน', href: '/login' };

/**
 * The emergency page, at the header's right edge beside sign-in rather than in the menu row, which
 * is full at desktop width. A phone icon with the word from a small tablet up, the icon alone on a
 * phone; `ariaLabel` is what a screen reader says for both.
 */
export const emergencyLink: SiteLink & { ariaLabel: string } = {
  label: 'ฉุกเฉิน',
  href: '/emergency',
  ariaLabel: 'ฉุกเฉิน สัตว์เลี้ยงป่วยด่วน',
};
