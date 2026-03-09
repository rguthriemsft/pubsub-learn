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
    ...shorthands.margin('8px', '0'),
  },
  content: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('8px'),
    ...shorthands.padding('12px'),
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
    ...shorthands.padding('8px', '12px'),
    ...shorthands.borderRadius('4px'),
    color: tokens.colorPaletteRedForeground1,
    fontSize: tokens.fontSizeBase200,
  },
  resultDetail: {
    backgroundColor: tokens.colorPaletteGreenBackground1,
    ...shorthands.padding('8px', '12px'),
    ...shorthands.borderRadius('4px'),
    color: tokens.colorPaletteGreenForeground1,
    fontSize: tokens.fontSizeBase200,
  },
  polling: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap('8px'),
  },
});

function StateIcon({ state }: { state: string }) {
  switch (state) {
    case 'Completed':
      return <CheckmarkCircle24Filled style={{ color: '#107c10' }} />;
    case 'Failed':
      return <DismissCircle24Filled style={{ color: '#d13438' }} />;
    case 'Processing':
      return <ArrowSync24Regular style={{ color: '#0078d4' }} />;
    default:
      return <Clock24Regular style={{ color: '#797775' }} />;
  }
}

function stateBadgeColor(state: string) {
  switch (state) {
    case 'Completed':
      return 'success' as const;
    case 'Failed':
      return 'danger' as const;
    case 'Processing':
      return 'informative' as const;
    default:
      return 'warning' as const;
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
      <div className={styles.content}>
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
            <Text>{JSON.stringify(status.error)}</Text>
          </div>
        )}

        {status.result && (
          <div className={styles.resultDetail}>
            <Text weight="semibold">Result: </Text>
            <Text>{JSON.stringify(status.result)}</Text>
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
