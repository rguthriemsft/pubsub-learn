import { describe, it, expect } from 'vitest';
import { render, screen } from '@testing-library/react';
import { FluentProvider, webLightTheme } from '@fluentui/react-components';
import { Header } from '../../components/Header';

function renderWithTheme(ui: React.ReactElement) {
  return render(<FluentProvider theme={webLightTheme}>{ui}</FluentProvider>);
}

describe('Header', () => {
  it('renders the portal title', () => {
    renderWithTheme(<Header />);
    expect(screen.getByText('Portal Job System')).toBeInTheDocument();
  });

  it('renders the subtitle', () => {
    renderWithTheme(<Header />);
    expect(screen.getByText('File Operations Management')).toBeInTheDocument();
  });

  it('renders as a header element', () => {
    renderWithTheme(<Header />);
    expect(document.querySelector('header')).toBeInTheDocument();
  });
});
