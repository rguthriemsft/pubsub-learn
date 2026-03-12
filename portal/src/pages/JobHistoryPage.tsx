import { useState, useCallback } from 'react';
import {
  Badge,
  Button,
  Dialog,
  DialogActions,
  DialogBody,
  DialogContent,
  DialogSurface,
  DialogTitle,
  DialogTrigger,
  makeStyles,
  MessageBar,
  MessageBarBody,
  MessageBarTitle,
  shorthands,
  Spinner,
  Table,
  TableBody,
  TableCell,
  TableHeader,
  TableHeaderCell,
  TableRow,
  Text,
  ToggleButton,
  tokens,
  Tooltip,
} from '@fluentui/react-components';
import {
  ArrowClockwiseRegular,
  DeleteRegular,
} from '@fluentui/react-icons';
import { Breadcrumb } from '../components/Breadcrumb';
import { useJobHistory, type TimeFilter } from '../hooks/useJobHistory';

// ── Styles ───────────────────────────────────────────────────────────

const useStyles = makeStyles({
  container: {
    ...shorthands.padding(tokens.spacingHorizontalXXL),
  },
  heading: {
    marginBottom: tokens.spacingVerticalL,
  },
  toolbar: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'space-between',
    flexWrap: 'wrap',
    ...shorthands.gap(tokens.spacingHorizontalM),
    marginBottom: tokens.spacingVerticalM,
  },
  toolbarGroup: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap(tokens.spacingHorizontalS),
  },
  summary: {
    marginBottom: tokens.spacingVerticalM,
    color: tokens.colorNeutralForeground3,
  },
  emptyState: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding('48px'),
    color: tokens.colorNeutralForeground3,
  },
  emptySubtext: {
    marginTop: tokens.spacingVerticalS,
  },
  loadingContainer: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding('48px'),
  },
  errorBar: {
    marginBottom: tokens.spacingVerticalM,
  },
  jobIdCell: {
    fontFamily: tokens.fontFamilyMonospace,
  },
  inProgress: {
    fontStyle: 'italic',
    color: tokens.colorNeutralForeground3,
  },
});

// ── Helpers ──────────────────────────────────────────────────────────

function formatRelativeTime(iso: string): string {
  const diff = Date.now() - new Date(iso).getTime();
  const seconds = Math.floor(diff / 1000);
  if (seconds < 60) return `${seconds}s ago`;
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} min ago`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours}h ago`;
  const days = Math.floor(hours / 24);
  return `${days}d ago`;
}

function formatFullTimestamp(iso: string): string {
  return new Date(iso).toLocaleString();
}

function formatDuration(createdAt: string, completedAt?: string, failedAt?: string): string | null {
  const endIso = completedAt ?? failedAt;
  if (!endIso) return null;

  const ms = new Date(endIso).getTime() - new Date(createdAt).getTime();
  if (ms < 1000) return `${ms}ms`;
  const seconds = Math.floor(ms / 1000);
  if (seconds < 60) return `${seconds}s`;
  const minutes = Math.floor(seconds / 60);
  const remainingSec = seconds % 60;
  return `${minutes}m ${remainingSec}s`;
}

type BadgeColor = 'success' | 'danger' | 'informative' | 'important';

function stateColor(state: string): BadgeColor {
  switch (state) {
    case 'Completed':
      return 'success';
    case 'Failed':
      return 'danger';
    case 'Processing':
      return 'informative';
    case 'Submitted':
      return 'informative';
    default:
      return 'important';
  }
}

// ── Time-filter options ──────────────────────────────────────────────

interface FilterOption {
  key: TimeFilter;
  label: string;
}

const TIME_FILTERS: FilterOption[] = [
  { key: '30m', label: 'Last 30 min' },
  { key: '60m', label: 'Last 60 min' },
  { key: 'all', label: 'All' },
];

// ── Component ────────────────────────────────────────────────────────

export function JobHistoryPage() {
  const styles = useStyles();
  const [timeFilter, setTimeFilter] = useState<TimeFilter>('all');
  const [dialogOpen, setDialogOpen] = useState(false);

  const {
    filteredJobs,
    totalCount,
    loading,
    error,
    refresh,
    clearAll,
    isClearing,
  } = useJobHistory(timeFilter);

  const handleClearConfirm = useCallback(async () => {
    await clearAll();
    setDialogOpen(false);
  }, [clearAll]);

  return (
    <>
      <Breadcrumb segments={['Job History']} />
      <div className={styles.container}>
        <Text size={600} weight="semibold" block className={styles.heading}>
          Job History
        </Text>

        {/* ── Toolbar ─────────────────────────────────────────── */}
        <div className={styles.toolbar}>
          <div className={styles.toolbarGroup}>
            {TIME_FILTERS.map((f) => (
              <ToggleButton
                key={f.key}
                size="small"
                appearance={timeFilter === f.key ? 'primary' : 'subtle'}
                checked={timeFilter === f.key}
                onClick={() => setTimeFilter(f.key)}
              >
                {f.label}
              </ToggleButton>
            ))}
          </div>

          <div className={styles.toolbarGroup}>
            <Button
              size="small"
              appearance="subtle"
              icon={<ArrowClockwiseRegular />}
              onClick={refresh}
              disabled={loading}
            >
              Refresh
            </Button>

            <Dialog open={dialogOpen} onOpenChange={(_e, data) => setDialogOpen(data.open)}>
              <DialogTrigger disableButtonEnhancement>
                <Button
                  size="small"
                  appearance="subtle"
                  icon={<DeleteRegular />}
                  disabled={isClearing || filteredJobs.length === 0}
                >
                  Clear All Jobs
                </Button>
              </DialogTrigger>

              <DialogSurface>
                <DialogBody>
                  <DialogTitle>Clear all jobs?</DialogTitle>
                  <DialogContent>
                    This will permanently delete all job records. This action cannot be undone.
                  </DialogContent>
                  <DialogActions>
                    <DialogTrigger disableButtonEnhancement>
                      <Button appearance="secondary">Cancel</Button>
                    </DialogTrigger>
                    <Button
                      appearance="primary"
                      onClick={handleClearConfirm}
                      disabled={isClearing}
                    >
                      {isClearing ? 'Clearing…' : 'Clear All'}
                    </Button>
                  </DialogActions>
                </DialogBody>
              </DialogSurface>
            </Dialog>
          </div>
        </div>

        {/* ── Error ───────────────────────────────────────────── */}
        {error && (
          <MessageBar intent="error" className={styles.errorBar}>
            <MessageBarBody>
              <MessageBarTitle>Error</MessageBarTitle>
              {error}
            </MessageBarBody>
          </MessageBar>
        )}

        {/* ── Loading state ───────────────────────────────────── */}
        {loading ? (
          <div className={styles.loadingContainer}>
            <Spinner size="medium" label="Loading jobs…" />
          </div>
        ) : filteredJobs.length === 0 ? (
          /* ── Empty state ──────────────────────────────────── */
          <div className={styles.emptyState}>
            <Text size={400}>No jobs found.</Text>
            <Text size={200} className={styles.emptySubtext}>
              {totalCount > 0
                ? 'No jobs match the current time filter. Try selecting a wider range.'
                : 'Submit file operations from the sidebar to see jobs tracked here.'}
            </Text>
          </div>
        ) : (
          /* ── Table ────────────────────────────────────────── */
          <>
            <Text size={200} className={styles.summary} block>
              Showing {filteredJobs.length} of {totalCount} jobs
            </Text>

            <Table aria-label="Job history" size="small">
              <TableHeader>
                <TableRow>
                  <TableHeaderCell>Job ID</TableHeaderCell>
                  <TableHeaderCell>Type</TableHeaderCell>
                  <TableHeaderCell>State</TableHeaderCell>
                  <TableHeaderCell>Created</TableHeaderCell>
                  <TableHeaderCell>Duration</TableHeaderCell>
                </TableRow>
              </TableHeader>

              <TableBody>
                {filteredJobs.map((job) => {
                  const duration = formatDuration(job.createdAt, job.completedAt, job.failedAt);

                  return (
                    <TableRow key={job.jobId}>
                      <TableCell>
                        <Tooltip
                          content={job.jobId}
                          relationship="description"
                        >
                          <Text className={styles.jobIdCell} size={200}>
                            {job.jobId.slice(0, 8)}
                          </Text>
                        </Tooltip>
                      </TableCell>

                      <TableCell>{job.jobType}</TableCell>

                      <TableCell>
                        <Badge
                          appearance="filled"
                          color={stateColor(job.state)}
                        >
                          {job.state}
                        </Badge>
                      </TableCell>

                      <TableCell>
                        <Tooltip
                          content={formatFullTimestamp(job.createdAt)}
                          relationship="description"
                        >
                          <Text size={200}>{formatRelativeTime(job.createdAt)}</Text>
                        </Tooltip>
                      </TableCell>

                      <TableCell>
                        {duration ? (
                          <Text size={200}>{duration}</Text>
                        ) : (
                          <Text size={200} className={styles.inProgress}>
                            In progress…
                          </Text>
                        )}
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>
          </>
        )}
      </div>
    </>
  );
}
