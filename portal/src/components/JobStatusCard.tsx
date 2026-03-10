import {
  Badge,
  Card,
  CardHeader,
  makeStyles,
  ProgressBar,
  shorthands,
  Spinner,
  Text,
  tokens,
} from '@fluentui/react-components';
import {
  CheckmarkCircle24Filled,
  DismissCircle24Filled,
  Clock24Regular,
  ArrowSync24Regular,
} from '@fluentui/react-icons';
import type { JobStatusResponse } from '../types/api';

const useStyles = makeStyles({
  card: {
    ...shorthands.margin(tokens.spacingVerticalS, '0'),
  },
  content: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap(tokens.spacingVerticalS),
    ...shorthands.padding(tokens.spacingHorizontalM),
  },
  row: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  label: {
    color: tokens.colorNeutralForeground3,
    fontSize: tokens.fontSizeBase200,
  },
  value: {
    fontFamily: tokens.fontFamilyMonospace,
    fontSize: tokens.fontSizeBase200,
  },
  errorDetail: {
    backgroundColor: tokens.colorPaletteRedBackground1,
    ...shorthands.padding(tokens.spacingVerticalS, tokens.spacingHorizontalM),
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    color: tokens.colorPaletteRedForeground1,
    fontSize: tokens.fontSizeBase200,
  },
  resultDetail: {
    backgroundColor: tokens.colorPaletteGreenBackground1,
    ...shorthands.padding(tokens.spacingVerticalS, tokens.spacingHorizontalM),
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    color: tokens.colorPaletteGreenForeground1,
    fontSize: tokens.fontSizeBase200,
  },
  polling: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap(tokens.spacingHorizontalS),
  },
  iconCompleted: {
    color: tokens.colorPaletteGreenForeground1,
  },
  iconFailed: {
    color: tokens.colorPaletteRedForeground1,
  },
  iconProcessing: {
    color: tokens.colorBrandForeground1,
  },
  iconDefault: {
    color: tokens.colorNeutralForeground3,
  },
});

function StateIcon({ state }: { state: string }) {
  const styles = useStyles();
  switch (state) {
    case 'Completed':
      return <CheckmarkCircle24Filled className={styles.iconCompleted} />;
    case 'Failed':
      return <DismissCircle24Filled className={styles.iconFailed} />;
    case 'Processing':
      return <ArrowSync24Regular className={styles.iconProcessing} />;
    default:
      return <Clock24Regular className={styles.iconDefault} />;
  }
}

function stateBadgeColor(state: string) {
  switch (state) {
    case 'Completed':
      return 'success' as const;
    case 'Failed':
      return 'danger' as const;
    case 'Processing':
      return 'warning' as const;
    default:
      return 'informative' as const;
  }
}

interface JobStatusCardProps {
  status: JobStatusResponse;
  isPolling: boolean;
  attempts: number;
}

export function JobStatusCard({ status, isPolling, attempts }: JobStatusCardProps) {
  const styles = useStyles();

  return (
    <Card className={styles.card}>
      <CardHeader
        image={<StateIcon state={status.state} />}
        header={
          <Text weight="semibold">
            {status.jobType.charAt(0).toUpperCase() + status.jobType.slice(1)} Job
          </Text>
        }
        description={<Badge color={stateBadgeColor(status.state)}>{status.state}</Badge>}
      />
      <div className={styles.content} aria-live="polite">
        {(status.state === 'Submitted' || status.state === 'Processing') && (
          <ProgressBar />
        )}

        <div className={styles.row}>
          <Text className={styles.label}>Job ID</Text>
          <Text className={styles.value}>{status.jobId}</Text>
        </div>
        <div className={styles.row}>
          <Text className={styles.label}>Created</Text>
          <Text className={styles.value}>{new Date(status.createdAt).toLocaleString()}</Text>
        </div>
        <div className={styles.row}>
          <Text className={styles.label}>Updated</Text>
          <Text className={styles.value}>{new Date(status.updatedAt).toLocaleString()}</Text>
        </div>

        {status.completedAt && (
          <div className={styles.row}>
            <Text className={styles.label}>Completed</Text>
            <Text className={styles.value}>
              {new Date(status.completedAt).toLocaleString()}
            </Text>
          </div>
        )}

        {status.error && (
          <div className={styles.errorDetail}>
            <Text weight="semibold">Error: </Text>
            <Text>
              {typeof status.error === 'string'
                ? status.error
                : (status.error as Record<string, unknown>)?.message
                  ? String((status.error as Record<string, unknown>).message)
                  : JSON.stringify(status.error, null, 2)}
            </Text>
          </div>
        )}

        {status.result && (
          <div className={styles.resultDetail}>
            <Text weight="semibold">Result: </Text>
            <Text>
              {typeof status.result === 'string'
                ? status.result
                : (status.result as Record<string, unknown>)?.message
                  ? String((status.result as Record<string, unknown>).message)
                  : JSON.stringify(status.result, null, 2)}
            </Text>
          </div>
        )}

        {isPolling && (
          <div className={styles.polling}>
            <Spinner size="tiny" />
            <Text className={styles.label}>Polling... (attempt {attempts})</Text>
          </div>
        )}
      </div>
    </Card>
  );
}
