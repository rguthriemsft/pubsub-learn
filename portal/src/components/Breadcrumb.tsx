import { makeStyles, tokens, shorthands, Text } from '@fluentui/react-components';
import { ChevronRight12Regular } from '@fluentui/react-icons';

const useStyles = makeStyles({
  breadcrumb: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap('6px'),
    ...shorthands.padding('12px', '24px'),
    backgroundColor: tokens.colorNeutralBackground2,
    borderBottom: `1px solid ${tokens.colorNeutralStroke2}`,
  },
  segment: {
    color: tokens.colorNeutralForeground2,
    fontSize: tokens.fontSizeBase200,
  },
  current: {
    color: tokens.colorNeutralForeground1,
    fontWeight: tokens.fontWeightSemibold,
    fontSize: tokens.fontSizeBase200,
  },
  separator: {
    color: tokens.colorNeutralForeground4,
  },
});

interface BreadcrumbProps {
  segments: string[];
}

export function Breadcrumb({ segments }: BreadcrumbProps) {
  const styles = useStyles();

  return (
    <div className={styles.breadcrumb}>
      <Text className={styles.segment}>Home</Text>
      {segments.map((segment, i) => (
        <span key={i} style={{ display: 'flex', alignItems: 'center', gap: '6px' }}>
          <ChevronRight12Regular className={styles.separator} />
          <Text className={i === segments.length - 1 ? styles.current : styles.segment}>
            {segment}
          </Text>
        </span>
      ))}
    </div>
  );
}
