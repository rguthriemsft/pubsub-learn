import {
  Button,
  makeStyles,
  MessageBar,
  MessageBarBody,
  MessageBarTitle,
  Text,
  tokens,
} from '@fluentui/react-components';

const useStyles = makeStyles({
  container: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    justifyContent: 'center',
    padding: tokens.spacingHorizontalXXL,
    gap: tokens.spacingVerticalL,
    minHeight: '200px',
  },
  details: {
    maxWidth: '600px',
    width: '100%',
  },
});

export function ErrorFallback({
  error,
  onReset,
}: {
  error: Error | null;
  onReset: () => void;
}) {
  const styles = useStyles();

  return (
    <div className={styles.container} role="alert">
      <Text size={600} weight="semibold">
        Something went wrong
      </Text>
      <div className={styles.details}>
        <MessageBar intent="error">
          <MessageBarBody>
            <MessageBarTitle>Application Error</MessageBarTitle>
            {error?.message ?? 'An unexpected error occurred.'}
          </MessageBarBody>
        </MessageBar>
      </div>
      <Button appearance="primary" onClick={onReset}>
        Try again
      </Button>
    </div>
  );
}
