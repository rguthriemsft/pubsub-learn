import { useState, useEffect, useCallback, type FormEvent } from 'react';
import {
  Button,
  Card,
  CardHeader,
  Field,
  Input,
  makeStyles,
  MessageBar,
  MessageBarBody,
  MessageBarTitle,
  shorthands,
  Textarea,
  Text,
  tokens,
} from '@fluentui/react-components';
import type { JobAcceptedResponse } from '../types/api';
import { apiClient, ApiError } from '../services/apiClient';
import { useJobPolling } from '../hooks/useJobPolling';
import { JobStatusCard } from './JobStatusCard';

const useStyles = makeStyles({
  form: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap(tokens.spacingVerticalL),
    maxWidth: '600px',
  },
  content: {
    ...shorthands.padding(tokens.spacingHorizontalL),
  },
  actions: {
    display: 'flex',
    ...shorthands.gap(tokens.spacingHorizontalS),
  },
  acceptedCard: {
    backgroundColor: tokens.colorNeutralBackground2,
    ...shorthands.padding(tokens.spacingHorizontalM),
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    ...shorthands.margin(tokens.spacingVerticalS, '0'),
  },
  descriptionText: {
    color: tokens.colorNeutralForeground3,
  },
  jobIdText: {
    display: 'block',
    fontFamily: tokens.fontFamilyMonospace,
  },
  statusUrlText: {
    display: 'block',
    color: tokens.colorNeutralForeground3,
  },
});

interface OperationFormProps {
  operationType: 'move' | 'create' | 'upload' | 'delete';
}

export function OperationForm({ operationType }: OperationFormProps) {
  const styles = useStyles();
  const [sourcePath, setSourcePath] = useState('');
  const [destinationPath, setDestinationPath] = useState('');
  const [content, setContent] = useState('');
  const [blobReference, setBlobReference] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [accepted, setAccepted] = useState<JobAcceptedResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const polling = useJobPolling();

  const { stopPolling } = polling;

  const resetForm = useCallback(() => {
    setSourcePath('');
    setDestinationPath('');
    setContent('');
    setBlobReference('');
    setAccepted(null);
    setError(null);
    setFieldErrors({});
    stopPolling();
  }, [stopPolling]);

  useEffect(() => {
    resetForm();
  }, [operationType, resetForm]);

  useEffect(() => {
    return () => stopPolling();
  }, [stopPolling]);

  const validate = (): boolean => {
    const errors: Record<string, string[]> = {};

    if (operationType === 'move' || operationType === 'delete') {
      if (!sourcePath.trim()) {
        errors['sourcePath'] = ['Source path is required.'];
      }
    }

    if (operationType === 'move' || operationType === 'create' || operationType === 'upload') {
      if (!destinationPath.trim()) {
        errors['destinationPath'] = [
          operationType === 'create' ? 'File path is required.' : 'Destination path is required.',
        ];
      }
    }

    if (operationType === 'upload') {
      if (!blobReference.trim()) {
        errors['blobReference'] = ['Blob reference is required.'];
      }
    }

    if (Object.keys(errors).length > 0) {
      setFieldErrors(errors);
      return false;
    }
    return true;
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setFieldErrors({});
    setAccepted(null);

    if (!validate()) return;

    setSubmitting(true);

    try {
      let result: JobAcceptedResponse;
      switch (operationType) {
        case 'move':
          result = await apiClient.moveFile({ sourcePath, destinationPath });
          break;
        case 'create':
          result = await apiClient.createFile({
            path: destinationPath,
            content: content || undefined,
          });
          break;
        case 'upload':
          result = await apiClient.uploadFile({ destinationPath, blobReference });
          break;
        case 'delete':
          result = await apiClient.deleteFile({ path: sourcePath });
          break;
      }
      setAccepted(result);
      polling.startPolling(result.jobId);
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.details.title);
        if (err.details.errors) setFieldErrors(err.details.errors);
      } else {
        setError(err instanceof Error ? err.message : 'An unexpected error occurred.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  const titles: Record<string, string> = {
    move: 'Move File',
    create: 'Create File',
    upload: 'Upload File',
    delete: 'Delete File',
  };

  return (
    <Card>
      <CardHeader
        header={<Text weight="semibold" size={500}>{titles[operationType]}</Text>}
        description={
          <Text size={200} className={styles.descriptionText}>
            Submit a {operationType} file operation job
          </Text>
        }
      />
      <div className={styles.content}>
        <form onSubmit={handleSubmit} className={styles.form}>
          {(operationType === 'move' || operationType === 'delete') && (
            <Field
              label="Source Path"
              required
              validationMessage={fieldErrors['sourcePath']?.[0]}
              validationState={fieldErrors['sourcePath'] ? 'error' : 'none'}
            >
              <Input
                value={sourcePath}
                onChange={(_, data) => setSourcePath(data.value)}
                placeholder="/documents/report.pdf"
              />
            </Field>
          )}

          {(operationType === 'move' || operationType === 'create' || operationType === 'upload') && (
            <Field
              label={operationType === 'create' ? 'File Path' : 'Destination Path'}
              required
              validationMessage={fieldErrors['destinationPath']?.[0]}
              validationState={fieldErrors['destinationPath'] ? 'error' : 'none'}
            >
              <Input
                value={destinationPath}
                onChange={(_, data) => setDestinationPath(data.value)}
                placeholder="/archive/report.pdf"
              />
            </Field>
          )}

          {operationType === 'create' && (
            <Field label="Content (optional)">
              <Textarea
                value={content}
                onChange={(_, data) => setContent(data.value)}
                placeholder="File content..."
                rows={4}
              />
            </Field>
          )}

          {operationType === 'upload' && (
            <Field
              label="Blob Reference"
              required
              validationMessage={fieldErrors['blobReference']?.[0]}
              validationState={fieldErrors['blobReference'] ? 'error' : 'none'}
            >
              <Input
                value={blobReference}
                onChange={(_, data) => setBlobReference(data.value)}
                placeholder="temp-uploads/abc123"
              />
            </Field>
          )}

          {error && (
            <MessageBar intent="error">
              <MessageBarBody>
                <MessageBarTitle>Error</MessageBarTitle>
                {error}
              </MessageBarBody>
            </MessageBar>
          )}

          <div className={styles.actions}>
            <Button appearance="primary" type="submit" disabled={submitting}>
              {submitting ? 'Submitting...' : `Submit ${titles[operationType]}`}
            </Button>
            <Button appearance="secondary" onClick={resetForm} type="button">
              Reset
            </Button>
          </div>
        </form>

        {accepted && (
          <div className={styles.acceptedCard}>
            <Text weight="semibold">Job Accepted</Text>
            <Text size={200} className={styles.jobIdText}>
              Job ID: {accepted.jobId}
            </Text>
            <Text size={200} className={styles.statusUrlText}>
              Status URL: {accepted.statusUrl}
            </Text>
          </div>
        )}

        <div aria-live="polite">
          {polling.status && (
            <JobStatusCard
              status={polling.status}
              isPolling={polling.isPolling}
              attempts={polling.attempts}
            />
          )}
        </div>

        {polling.error && (
          <MessageBar intent="error">
            <MessageBarBody>
              <MessageBarTitle>Polling Error</MessageBarTitle>
              {polling.error}
            </MessageBarBody>
          </MessageBar>
        )}
      </div>
    </Card>
  );
}
