import { makeStyles, tokens, shorthands, Text } from '@fluentui/react-components';

const useStyles = makeStyles({
  header: {
    height: '48px',
    backgroundColor: tokens.colorBrandBackground,
    display: 'flex',
    alignItems: 'center',
    ...shorthands.padding('0', tokens.spacingHorizontalL),
    ...shorthands.gap(tokens.spacingHorizontalM),
    flexShrink: 0,
  },
  title: {
    color: tokens.colorNeutralForegroundOnBrand,
    fontWeight: tokens.fontWeightSemibold,
    fontSize: tokens.fontSizeBase400,
  },
  subtitle: {
    color: tokens.colorNeutralForeground2BrandSelected,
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
