import {
  makeStyles,
  shorthands,
  Text,
  tokens,
  MessageBar,
  MessageBarBody,
} from '@fluentui/react-components';
import { Breadcrumb } from '../components/Breadcrumb';

const useStyles = makeStyles({
  container: {
    ...shorthands.padding(tokens.spacingHorizontalXXL),
  },
  heading: {
    marginBottom: tokens.spacingVerticalL,
  },
  placeholder: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding('48px'),
    color: tokens.colorNeutralForeground3,
  },
  placeholderSubtext: {
    marginTop: tokens.spacingVerticalS,
  },
});

export function JobHistoryPage() {
  const styles = useStyles();

  return (
    <>
      <Breadcrumb segments={['Job History']} />
      <div className={styles.container}>
        <Text size={600} weight="semibold" block className={styles.heading}>
          Job History
        </Text>
        <MessageBar intent="info">
          <MessageBarBody>
            Job history will display a searchable, sortable data grid of all submitted jobs
            once the SQL persistence layer is connected. For now, use the operation forms
            to submit jobs and track their status in real time.
          </MessageBarBody>
        </MessageBar>
        <div className={styles.placeholder}>
          <Text size={400}>No job history available yet.</Text>
          <Text size={200} className={styles.placeholderSubtext}>
            Submit file operations from the sidebar to see jobs tracked here.
          </Text>
        </div>
      </div>
    </>
  );
}
