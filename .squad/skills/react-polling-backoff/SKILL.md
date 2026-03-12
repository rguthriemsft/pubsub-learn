---
name: "react-polling-backoff"
description: "React hook pattern for job status polling with exponential backoff and error boundaries"
domain: "frontend"
confidence: "high"
source: "earned"
---

## Context

The portal needs to poll the API for job status updates until jobs complete or fail. Naive polling with fixed intervals wastes resources and can overload the API. This skill documents the production-solid exponential backoff pattern with timeout guards and React error boundaries.

## Patterns

### Exponential Backoff Strategy

Poll intervals increase exponentially (1.5x multiplier) up to a maximum:

- Initial: 1 second (fast feedback for quick jobs)
- Growth: 1s → 1.5s → 2.25s → 3.375s → 5.06s → 7.59s → 10s (max)
- Max interval: 10 seconds (prevents excessive delays)

This balances responsiveness for short jobs with efficiency for long-running jobs.

### Timeout Guards

Two timeout mechanisms prevent infinite polling:

1. **Max attempts**: Default 60 attempts (prevents runaway polling)
2. **Wall clock timeout**: Default 5 minutes (300,000 ms absolute limit)

When either limit is reached, polling stops and error state is set.

```typescript
interface UseJobPollingOptions {
  initialIntervalMs?: number;      // Default: 1000
  maxIntervalMs?: number;           // Default: 10000
  maxAttempts?: number;             // Default: 60
  wallClockTimeoutMs?: number;      // Default: 300000 (5 minutes)
}
```

### Hook State Management

Hook returns comprehensive state for UI rendering:

```typescript
interface PollingState {
  status: JobStatusResponse | null;  // Latest job status
  isPolling: boolean;                // True while actively polling
  error: string | null;              // Error message if polling fails
  attempts: number;                  // Number of poll attempts made
}
```

Plus control functions:
- `startPolling(jobId: string)`: Begin polling
- `stopPolling()`: Cancel polling

### Timer Lifecycle Management

Critical pattern for avoiding memory leaks and race conditions:

```typescript
const timerRef = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);
const jobIdRef = useRef<string | null>(null);
const attemptRef = useRef<number>(0);
const startTimeRef = useRef<number>(0);

// Cleanup on unmount
useEffect(() => {
  return () => {
    if (timerRef.current) clearTimeout(timerRef.current);
  };
}, []);

// Race condition guard
const poll = useCallback(async (jobId: string, interval: number) => {
  if (jobIdRef.current !== jobId) return;  // Abort if job changed
  // ... polling logic
}, [deps]);
```

### Automatic Stop Conditions

Polling stops automatically when:
1. Job state is `Completed` or `Failed`
2. Max attempts reached (default 60)
3. Wall clock timeout exceeded (default 5 minutes)
4. API request fails (network error, 404, etc.)
5. Component unmounts (cleanup in useEffect)
6. User calls `stopPolling()` explicitly

### Error Boundary Integration

Portal wraps each page in an ErrorBoundary that catches React errors:

```typescript
<ErrorBoundary key={activePage}>
  {renderPage()}
</ErrorBoundary>
```

Key insight: `key={activePage}` resets error state when navigating between pages. Errors don't persist across page transitions.

## Examples

### Using the Hook

```typescript
import { useJobPolling } from '../hooks/useJobPolling';

function OperationPage({ operationType }: { operationType: string }) {
  const { status, isPolling, error, attempts, startPolling, stopPolling } 
    = useJobPolling({
      initialIntervalMs: 1000,
      maxIntervalMs: 10000,
      maxAttempts: 60,
      wallClockTimeoutMs: 300000,
    });

  const handleSubmit = async (data: FormData) => {
    const response = await apiClient.createJob(operationType, data);
    startPolling(response.jobId);  // Begin polling after job creation
  };

  return (
    <>
      <OperationForm onSubmit={handleSubmit} />
      {status && (
        <JobStatusCard 
          status={status} 
          isPolling={isPolling} 
          attempts={attempts} 
        />
      )}
      {error && <ErrorMessage>{error}</ErrorMessage>}
    </>
  );
}
```

### Hook Implementation (Simplified)

```typescript
export function useJobPolling(options: UseJobPollingOptions = {}) {
  const { initialIntervalMs = 1000, maxIntervalMs = 10000, 
          maxAttempts = 60, wallClockTimeoutMs = 300000 } = options;

  const [state, setState] = useState<PollingState>({
    status: null, isPolling: false, error: null, attempts: 0,
  });

  const timerRef = useRef<ReturnType<typeof setTimeout>>();
  const jobIdRef = useRef<string | null>(null);
  const attemptRef = useRef<number>(0);
  const startTimeRef = useRef<number>(0);

  const poll = useCallback(async (jobId: string, interval: number) => {
    if (jobIdRef.current !== jobId) return;  // Guard against race

    try {
      const status = await apiClient.getJobStatus(jobId);
      attemptRef.current++;

      setState({
        status,
        isPolling: status.state !== 'Completed' && status.state !== 'Failed',
        error: null,
        attempts: attemptRef.current,
      });

      // Stop if terminal state
      if (status.state === 'Completed' || status.state === 'Failed') {
        jobIdRef.current = null;
        return;
      }

      // Stop if timeout
      if (attemptRef.current >= maxAttempts || 
          Date.now() - startTimeRef.current >= wallClockTimeoutMs) {
        setState(prev => ({ ...prev, isPolling: false, 
          error: 'Polling timed out — maximum attempts reached.' }));
        jobIdRef.current = null;
        return;
      }

      // Schedule next poll with exponential backoff
      const nextInterval = Math.min(interval * 1.5, maxIntervalMs);
      timerRef.current = setTimeout(() => poll(jobId, nextInterval), nextInterval);
    } catch (err) {
      setState(prev => ({ ...prev, isPolling: false, 
        error: err instanceof Error ? err.message : 'Failed to poll job status.' }));
      jobIdRef.current = null;
    }
  }, [maxAttempts, maxIntervalMs, wallClockTimeoutMs]);

  const startPolling = useCallback((jobId: string) => {
    stopPolling();  // Clear any existing poll
    jobIdRef.current = jobId;
    attemptRef.current = 0;
    startTimeRef.current = Date.now();
    setState({ status: null, isPolling: true, error: null, attempts: 0 });
    timerRef.current = setTimeout(() => poll(jobId, initialIntervalMs), initialIntervalMs);
  }, [poll, initialIntervalMs]);

  const stopPolling = useCallback(() => {
    if (timerRef.current) clearTimeout(timerRef.current);
    jobIdRef.current = null;
    attemptRef.current = 0;
    setState(prev => ({ ...prev, isPolling: false }));
  }, []);

  // Cleanup on unmount
  useEffect(() => () => { if (timerRef.current) clearTimeout(timerRef.current); }, []);

  return { ...state, startPolling, stopPolling };
}
```

### Error Boundary Component

```typescript
export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  static getDerivedStateFromError(error: Error): ErrorBoundaryState {
    return { hasError: true, error };
  }

  componentDidCatch(error: Error, errorInfo: ErrorInfo) {
    console.error('ErrorBoundary caught:', error, errorInfo);
  }

  render() {
    if (this.state.hasError) {
      return <ErrorFallback error={this.state.error} onReset={this.handleReset} />;
    }
    return this.props.children;
  }
}
```

## Anti-Patterns

- **Don't use fixed intervals** — Exponential backoff reduces API load for long-running jobs
- **Don't poll indefinitely** — Always have max attempts and wall clock timeouts
- **Don't forget cleanup** — Always clear timers in useEffect cleanup to prevent memory leaks
- **Don't ignore race conditions** — Check jobId hasn't changed before processing poll results
- **Don't poll after unmount** — Guard with jobIdRef to prevent state updates on unmounted components

## Gotchas

- **Race condition**: If user navigates away and back quickly, old polling might continue. Guard with `jobIdRef.current !== jobId` check.
- **Memory leak**: Forgetting to clear timer in useEffect cleanup causes timer to run after unmount
- **Stale closures**: Using state directly in setTimeout callback captures stale values; use refs instead
- **Error boundary reset**: Error state persists until user navigates or clicks reset; `key={activePage}` auto-resets on navigation
- **API rate limiting**: Even with backoff, 60 attempts over 5 minutes could trigger rate limits; adjust maxAttempts if needed

## References

- Hook implementation: `portal/src/hooks/useJobPolling.ts`
- Error boundary: `portal/src/components/ErrorBoundary.tsx`
- Usage example: `portal/src/pages/OperationPage.tsx`
- Demo proof: Polling demonstrated successfully in March 12 demo
- React docs: https://react.dev/learn/reusing-logic-with-custom-hooks
