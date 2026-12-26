import { useGetHello } from '@/api/generated/hello/hello';
import { Loading } from '@/components/request-state/loading';
import { RequestError } from '@/components/request-state/request-error';
import { strings } from '@/config/strings';
import styles from './hello.module.css';

/** Phase 1 only. Deleted in phase 2 together with the endpoint (SEC-1). */
export function Hello() {
  const { data, error, isSuccess, isError, isFetching, refetch } = useGetHello();

  if (isSuccess) {
    return (
      <>
        <h1 className={styles.message}>{data.message}</h1>
        <p className={styles.version}>{strings.apiVersion(data.version)}</p>
      </>
    );
  }

  // A query that has older data keeps its error while it refetches, and Try again has to show the loading text.
  if (isError && !isFetching) {
    return <RequestError error={error} onRetry={() => void refetch()} />;
  }

  return <Loading />;
}
