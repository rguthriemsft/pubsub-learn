import {
  Card,
  CardHeader,
  makeStyles,
  shorthands,
  Text,
  tokens,
} from '@fluentui/react-components';
import {
  FolderArrowRight24Regular,
  DocumentAdd24Regular,
  ArrowUpload24Regular,
  Delete24Regular,
} from '@fluentui/react-icons';
import type { NavPage } from '../components/Sidebar';

const useStyles = makeStyles({
  container: {
    ...shorthands.padding('24px'),
  },
  grid: {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fill, minmax(280px, 1fr))',
    ...shorthands.gap('16px'),
    marginTop: '16px',
  },
  card: {
    cursor: 'pointer',
    ':hover': {
      boxShadow: tokens.shadow8,
    },
  },
  description: {
    color: tokens.colorNeutralForeground3,
    fontSize: tokens.fontSizeBase200,
  },
  hero: {
    marginBottom: '24px',
  },
});

interface HomePageProps {
  onNavigate: (page: NavPage) => void;
}

const operations = [
  {
    id: 'move' as NavPage,
    label: 'Move File',
    description: 'Move a file from one path to another within the system.',
    icon: <FolderArrowRight24Regular />,
  },
  {
    id: 'create' as NavPage,
    label: 'Create File',
    description: 'Create a new file at the specified path with optional content.',
    icon: <DocumentAdd24Regular />,
  },
  {
    id: 'upload' as NavPage,
    label: 'Upload File',
    description: 'Upload a file from a temporary blob reference to a destination.',
    icon: <ArrowUpload24Regular />,
  },
  {
    id: 'delete' as NavPage,
    label: 'Delete File',
    description: 'Permanently delete a file at the specified path.',
    icon: <Delete24Regular />,
  },
];

export function HomePage({ onNavigate }: HomePageProps) {
  const styles = useStyles();

  return (
    <div className={styles.container}>
      <div className={styles.hero}>
        <Text size={700} weight="semibold" block>
          File Operations
        </Text>
        <Text className={styles.description} block style={{ marginTop: '4px' }}>
          Submit asynchronous file operations and track their progress in real time.
        </Text>
      </div>

      <Text size={400} weight="semibold" block>
        Quick Actions
      </Text>
      <div className={styles.grid}>
        {operations.map(op => (
          <Card
            key={op.id}
            className={styles.card}
            onClick={() => onNavigate(op.id)}
          >
            <CardHeader
              image={op.icon}
              header={<Text weight="semibold">{op.label}</Text>}
              description={<Text className={styles.description}>{op.description}</Text>}
            />
          </Card>
        ))}
      </div>
    </div>
  );
}
