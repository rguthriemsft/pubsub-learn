import { describe, it, expect, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { FluentProvider, webLightTheme } from '@fluentui/react-components';
import { HomePage } from '../../pages/HomePage';

function renderWithTheme(ui: React.ReactElement) {
  return render(<FluentProvider theme={webLightTheme}>{ui}</FluentProvider>);
}

describe('HomePage', () => {
  it('renders the hero heading', () => {
    renderWithTheme(<HomePage onNavigate={vi.fn()} />);
    expect(screen.getByText('File Operations')).toBeInTheDocument();
  });

  it('renders quick action cards for all operations', () => {
    renderWithTheme(<HomePage onNavigate={vi.fn()} />);
    expect(screen.getByText('Move File')).toBeInTheDocument();
    expect(screen.getByText('Create File')).toBeInTheDocument();
    expect(screen.getByText('Upload File')).toBeInTheDocument();
    expect(screen.getByText('Delete File')).toBeInTheDocument();
  });

  it('renders descriptions for operations', () => {
    renderWithTheme(<HomePage onNavigate={vi.fn()} />);
    expect(screen.getByText(/Move a file from one path/)).toBeInTheDocument();
    expect(screen.getByText(/Permanently delete a file/)).toBeInTheDocument();
  });

  it('renders Quick Actions section header', () => {
    renderWithTheme(<HomePage onNavigate={vi.fn()} />);
    expect(screen.getByText('Quick Actions')).toBeInTheDocument();
  });
});
