import Link from 'next/link';
import { signInPage } from '../../content/sign-in-page';

/** "เป็นลูกค้า? จองนัดได้เลย", under the form: customers book without an account. */
export function BookPrompt() {
  const { bookPrompt, book } = signInPage;

  return (
    <p className="mt-11 text-[15px] text-site-muted">
      {bookPrompt}{' '}
      <Link href={book.href} className="font-bold text-site-teal hover:underline">
        {book.label}
      </Link>
    </p>
  );
}
