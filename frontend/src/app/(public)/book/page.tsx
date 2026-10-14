import type { Metadata } from 'next';
import { SiteContainer } from '@/components/layout/site-container';
import { GuestBookingWizard } from '@/features/booking/components/guest/guest-booking-wizard';
import { BookingPageHead } from '@/features/booking/components/page/booking-page-head';
import { guestBookingPage } from '@/features/booking/content/guest-booking-page';
import { loadGuestBookingOptions } from '@/features/booking/lib/load-guest-booking-options';
import { preselectVet } from '@/features/booking/lib/preselect-booking';
import { preselectTime } from '@/features/booking/lib/preselect-time';

export const metadata: Metadata = {
  title: `${guestBookingPage.metaTitle} | Happy Paws Clinic`,
  description: guestBookingPage.metaDescription,
};

// The free times are read live at request time, so this is never prerendered.
export const dynamic = 'force-dynamic';

/**
 * Booking without signing up first (docs/contract-extensions.md § 27). Anyone can pick a service,
 * a branch, a day and a time; the phone and its code come last.
 *
 * `?service=` and `?branch=` preselect the form (the services page links here that way), and
 * `?date=` with `?time=` a time on top of them (the home page's "ว่างเร็วสุด" button), checked
 * against the day's free times before the form draws. `?vet=` (the team page's "จองนัดกับหมอท่านนี้")
 * starts the times on that vet's, when it is a vet on the team page; anything else is ignored.
 */
export default async function BookPage({
  searchParams,
}: {
  searchParams: Promise<{ service?: string; branch?: string; date?: string; time?: string; vet?: string }>;
}) {
  const { service, branch, date, time, vet } = await searchParams;

  const { options, initial } = await loadGuestBookingOptions(service, branch);
  const vetId = preselectVet(options, vet);
  const start = await preselectTime(initial, date, time, vetId);

  return (
    <main className="bg-site-soft pb-16 pt-8 lg:pb-20 lg:pt-[30px]">
      <SiteContainer className="space-y-8 lg:space-y-9">
        <BookingPageHead title={guestBookingPage.title} lead={guestBookingPage.intro} />
        <GuestBookingWizard options={options} initial={initial} start={start} vet={vetId} />
      </SiteContainer>
    </main>
  );
}
