import Link from 'next/link';
import { Alert } from '@/components/ui/alert';
import { guestBookingPage } from '../../content/guest-booking-page';
import { StepCard } from '../frame/step-card';
import { PickedTimeSummary, type PickedSummary } from './picked-time-summary';

/** The end of `/book`: the visit is booked. What was booked, and where to go next. */
export function GuestDoneStep({ summary, petName }: { summary: PickedSummary; petName?: string }) {
  const text = guestBookingPage.done;

  return (
    <StepCard title={text.title} lead={text.lead}>
      <div className="space-y-5">
        <Alert tone="success">{petName ? `${text.title} · ${petName}` : text.title}</Alert>

        <PickedTimeSummary summary={summary} />

        <div className="flex flex-wrap gap-3">
          <Link
            href="/"
            className="inline-flex min-h-11 items-center rounded-full bg-site-teal px-6 text-sm font-semibold text-white hover:bg-site-forest"
          >
            {text.home}
          </Link>
          <Link
            href="/book"
            className="inline-flex min-h-11 items-center rounded-full border border-site-teal px-6 text-sm font-semibold text-site-forest hover:bg-site-soft"
          >
            {text.again}
          </Link>
        </div>
      </div>
    </StepCard>
  );
}
