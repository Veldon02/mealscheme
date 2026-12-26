import { Button } from '@/components/ui/button/button';
import { strings } from '@/config/strings';
import { ApiError } from '@/lib/api-error';

type RequestErrorProps = {
  error: unknown;
  onRetry: () => void;
};

export function RequestError({ error, onRetry }: RequestErrorProps) {
  const correlationId = error instanceof ApiError ? error.correlationId : undefined;

  return (
    <>
      <p>{describeError(error)}</p>
      {correlationId && <p>{strings.errors.id(correlationId)}</p>}
      <Button onClick={onRetry}>{strings.tryAgain}</Button>
    </>
  );
}

function describeError(error: unknown) {
  if (!(error instanceof ApiError)) {
    return strings.errors.general;
  }

  if (error.status === undefined) {
    return strings.errors.connection;
  }

  return error.status >= 500 ? strings.errors.server : strings.errors.general;
}
