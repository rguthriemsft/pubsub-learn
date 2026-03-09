import { makeStyles, tokens, shorthands, Text } from '@fluentui/react-components';

const useStyles = makeStyles({
  header: {
    height: '48px',
    backgroundColor: '#0078d4',
    display: 'flex',
    alignItems: 'center',
    ...shorthands.padding('0', '16px'),
    ...shorthands.gap('12px'),
    flexShrink: 0,
  },
  title: {
    color: '#ffffff',
    fontWeight: tokens.fontWeightSemibold,
    fontSize: tokens.fontSizeBase400,
  },
  subtitle: {
    color: 'rgba(255, 255, 255, 0.8)',
    fontSize: tokens.fontSizeBase200,
  },
});

export function Header() {
  const styles = useStyles();

  return (
    <header className={styles.header}>
      <Text className={styles.title}>Portal Job System</Text>
      <Text className={styles.subtitle}>File Operations Management</Text>
    </header>
  );
}
