import { useEffect, useState } from 'react';
import { strings } from '@/config/strings';

const HINT_DELAY_MS = 3_000;

/** The API scales to zero, so the first request after idle time is slow (AVL-1). The hint says why. */
export function Loading() {
  const [isSlow, setIsSlow] = useState(false);

  useEffect(() => {
    const timer = setTimeout(() => setIsSlow(true), HINT_DELAY_MS);
    return () => clearTimeout(timer);
  }, []);

  return <p>{isSlow ? strings.wakingUp : strings.loading}</p>;
}
