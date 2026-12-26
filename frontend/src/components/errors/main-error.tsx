import { Link } from 'react-router';
import { paths } from '@/config/paths';
import { strings } from '@/config/strings';

/** Shown when a page crashes. It never shows the error itself. */
export function MainError() {
  return (
    <main>
      <h1>{strings.errors.general}</h1>
      <Link to={paths.home}>{strings.goHome}</Link>
    </main>
  );
}
