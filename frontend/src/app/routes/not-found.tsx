import { Link } from 'react-router';
import { paths } from '@/config/paths';
import { strings } from '@/config/strings';

export function NotFound() {
  return (
    <main>
      <h1>{strings.pageNotFound}</h1>
      <Link to={paths.home}>{strings.goHome}</Link>
    </main>
  );
}
