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
import type { KeyboardEvent } from 'react';
import type { NavPage } from '../components/Sidebar';

const useStyles = makeStyles({
  container: {
    ...shorthands.padding(tokens.spacingHorizontalXXL),
  },
  grid: {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fill, minmax(280px, 1fr))',
    ...shorthands.gap(tokens.spacingHorizontalL),
    marginTop: tokens.spacingVerticalL,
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
    marginBottom: tokens.spacingVerticalXXL,
  },
  heroDescription: {
    color: tokens.colorNeutralForeground3,
    fontSize: tokens.fontSizeBase200,
    marginTop: tokens.spacingVerticalXS,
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

  const handleCardKeyDown = (e: KeyboardEvent, page: NavPage) => {
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      onNavigate(page);
    }
  };

  return (
    <div className={styles.container}>
      <div className={styles.hero}>
        <Text size={700} weight="semibold" block>
          File Operations
        </Text>
        <Text className={styles.heroDescription} block>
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
            onKeyDown={(e) => handleCardKeyDown(e, op.id)}
            role="button"
            tabIndex={0}
            aria-label={`${op.label}: ${op.description}`}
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
