import { describe, it, expect, vi } from 'vitest';
import { render, screen, fireEvent } from '@testing-library/react';
import { FluentProvider, webLightTheme } from '@fluentui/react-components';
import { Sidebar } from '../../components/Sidebar';
import type { NavPage } from '../../components/Sidebar';

function renderWithTheme(ui: React.ReactElement) {
  return render(<FluentProvider theme={webLightTheme}>{ui}</FluentProvider>);
}

describe('Sidebar', () => {
  const defaultProps = {
    activePage: 'home' as NavPage,
    onNavigate: vi.fn(),
  };

  it('renders all navigation items when expanded', () => {
    renderWithTheme(<Sidebar {...defaultProps} />);
    expect(screen.getByText('Home')).toBeInTheDocument();
    expect(screen.getByText('Move File')).toBeInTheDocument();
    expect(screen.getByText('Create File')).toBeInTheDocument();
    expect(screen.getByText('Upload File')).toBeInTheDocument();
    expect(screen.getByText('Delete File')).toBeInTheDocument();
    expect(screen.getByText('Job History')).toBeInTheDocument();
  });

  it('calls onNavigate when a nav item is clicked', () => {
    const onNavigate = vi.fn();
    renderWithTheme(<Sidebar activePage="home" onNavigate={onNavigate} />);
    fireEvent.click(screen.getByText('Move File'));
    expect(onNavigate).toHaveBeenCalledWith('move');
  });

  it('marks the active page with aria-current', () => {
    renderWithTheme(<Sidebar activePage="create" onNavigate={vi.fn()} />);
    const createButton = screen.getByText('Create File').closest('button');
    expect(createButton).toHaveAttribute('aria-current', 'page');
  });

  it('has a collapse/expand toggle button', () => {
    renderWithTheme(<Sidebar {...defaultProps} />);
    const toggle = screen.getByLabelText('Collapse sidebar');
    expect(toggle).toBeInTheDocument();
  });

  it('collapses when toggle is clicked', () => {
    renderWithTheme(<Sidebar {...defaultProps} />);
    fireEvent.click(screen.getByLabelText('Collapse sidebar'));
    expect(screen.getByLabelText('Expand sidebar')).toBeInTheDocument();
  });

  it('renders as nav element', () => {
    renderWithTheme(<Sidebar {...defaultProps} />);
    expect(document.querySelector('nav')).toBeInTheDocument();
  });
});
