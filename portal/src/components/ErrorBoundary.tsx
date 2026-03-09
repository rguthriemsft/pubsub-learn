import { Component, type ErrorInfo, type ReactNode } from 'react';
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

interface ErrorBoundaryProps {
  children: ReactNode;
  fallback?: ReactNode;
}

interface ErrorBoundaryState {
  hasError: boolean;
  error: Error | null;
}

// Styles must be applied outside the class component via a wrapper
function ErrorFallback({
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

export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  constructor(props: ErrorBoundaryProps) {
    super(props);
    this.state = { hasError: false, error: null };
  }

  static getDerivedStateFromError(error: Error): ErrorBoundaryState {
    return { hasError: true, error };
  }

  componentDidCatch(error: Error, errorInfo: ErrorInfo) {
    console.error('ErrorBoundary caught:', error, errorInfo);
  }

  handleReset = () => {
    this.setState({ hasError: false, error: null });
  };

  render() {
    if (this.state.hasError) {
      return (
        this.props.fallback ?? (
          <ErrorFallback error={this.state.error} onReset={this.handleReset} />
        )
      );
    }
    return this.props.children;
  }
}
