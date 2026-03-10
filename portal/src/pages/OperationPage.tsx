import { makeStyles, shorthands, Text, tokens } from '@fluentui/react-components';
import { Breadcrumb } from '../components/Breadcrumb';
import { OperationForm } from '../components/OperationForm';

const useStyles = makeStyles({
  container: {
    ...shorthands.padding(tokens.spacingHorizontalXXL),
  },
  title: {
    marginBottom: tokens.spacingVerticalL,
  },
  subtitle: {
    color: tokens.colorNeutralForeground3,
    marginBottom: tokens.spacingVerticalL,
  },
});

interface OperationPageProps {
  operationType: 'move' | 'create' | 'upload' | 'delete';
}

const titles: Record<string, string> = {
  move: 'Move File',
  create: 'Create File',
  upload: 'Upload File',
  delete: 'Delete File',
};

export function OperationPage({ operationType }: OperationPageProps) {
  const styles = useStyles();

  return (
    <>
      <Breadcrumb segments={['File Operations', titles[operationType]]} />
      <div className={styles.container}>
        <Text size={600} weight="semibold" block className={styles.title}>
          {titles[operationType]}
        </Text>
        <Text size={300} block className={styles.subtitle}>
          Submit a {operationType} operation. The job will be processed asynchronously.
        </Text>
        <OperationForm operationType={operationType} />
      </div>
    </>
  );
}
