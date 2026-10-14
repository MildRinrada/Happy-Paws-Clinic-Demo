/**
 * Where someone lands once signed in. Staff go to the console. This demo has no customer portal, so
 * a customer (signed in by booking online) goes back to the public site.
 *
 * Plain constants and functions, with no server imports, so the middleware and client code can
 * use them too.
 */

export const STAFF_HOME_PATH = '/queue';

export const CUSTOMER_HOME_PATH = '/';

/** The public booking page, the one page of the site that belongs to customers. */
export const PUBLIC_BOOKING_PATH = '/book';

/** The query parameter that carries the page someone was on their way to when asked to sign in. */
export const NEXT_PARAM = 'next';

export function homePathFor(isStaff: boolean): string {
  return isStaff ? STAFF_HOME_PATH : CUSTOMER_HOME_PATH;
}

/** Which sides of the site an account may use. One account can be both (a vet who owns a pet). */
export interface AccountKinds {
  staff: boolean;
  customer: boolean;
}

/**
 * The page to go to after signing in: where they were heading, if that is a page of this site
 * their account may use, and their home otherwise.
 *
 * `next` comes from the address bar, so it is checked, not trusted. Only a path on this site is
 * accepted (`/x`, never `//host` or `https://...`), which keeps the sign-in page from being used to
 * send someone to another site. `/book` is for customers and any other page needs staff, so nobody
 * lands on a page that would bounce them straight back here.
 */
export function destinationFor(kinds: AccountKinds, next?: string | null): string {
  if (typeof next === 'string' && /^\/(?![/\\])/.test(next) && next !== '/login') {
    const forCustomers = next === PUBLIC_BOOKING_PATH || next.startsWith(`${PUBLIC_BOOKING_PATH}?`);

    if (forCustomers ? kinds.customer : kinds.staff) {
      return next;
    }
  }

  return homePathFor(kinds.staff);
}
