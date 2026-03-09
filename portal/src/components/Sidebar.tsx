import { makeStyles, tokens, shorthands } from '@fluentui/react-components';
import {
  FolderArrowRight24Regular,
  DocumentAdd24Regular,
  ArrowUpload24Regular,
  Delete24Regular,
  Home24Regular,
  ClipboardTaskListLtr24Regular,
} from '@fluentui/react-icons';
import { useState } from 'react';

const useStyles = makeStyles({
  sidebar: {
    width: '48px',
    backgroundColor: '#1b1a19',
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    ...shorthands.padding('8px', '0'),
    ...shorthands.gap('4px'),
    flexShrink: 0,
  },
  sidebarExpanded: {
    width: '220px',
    backgroundColor: '#1b1a19',
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.padding('8px', '0'),
    ...shorthands.gap('2px'),
    flexShrink: 0,
  },
  navItem: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap('12px'),
    ...shorthands.padding('10px', '14px'),
    cursor: 'pointer',
    color: '#cccccc',
    backgroundColor: 'transparent',
    ...shorthands.border('none'),
    width: '100%',
    textAlign: 'left',
    fontSize: tokens.fontSizeBase300,
    ':hover': {
      backgroundColor: '#2d2c2b',
      color: '#ffffff',
    },
  },
  navItemActive: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap('12px'),
    ...shorthands.padding('10px', '14px'),
    cursor: 'pointer',
    color: '#ffffff',
    backgroundColor: '#0078d4',
    ...shorthands.border('none'),
    width: '100%',
    textAlign: 'left',
    fontSize: tokens.fontSizeBase300,
    ':hover': {
      backgroundColor: '#106ebe',
    },
  },
  navItemCollapsed: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding('10px'),
    cursor: 'pointer',
    color: '#cccccc',
    backgroundColor: 'transparent',
    ...shorthands.border('none'),
    width: '100%',
    ':hover': {
      backgroundColor: '#2d2c2b',
      color: '#ffffff',
    },
  },
  navItemCollapsedActive: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding('10px'),
    cursor: 'pointer',
    color: '#ffffff',
    backgroundColor: '#0078d4',
    ...shorthands.border('none'),
    width: '100%',
    ':hover': {
      backgroundColor: '#106ebe',
    },
  },
  hamburger: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding('10px'),
    cursor: 'pointer',
    color: '#cccccc',
    backgroundColor: 'transparent',
    ...shorthands.border('none'),
    width: '100%',
    marginBottom: '8px',
    ':hover': {
      backgroundColor: '#2d2c2b',
      color: '#ffffff',
    },
  },
});

export type NavPage = 'home' | 'move' | 'create' | 'upload' | 'delete' | 'jobs';

interface SidebarProps {
  activePage: NavPage;
  onNavigate: (page: NavPage) => void;
}

const navItems: { id: NavPage; label: string; icon: React.ReactNode }[] = [
  { id: 'home', label: 'Home', icon: <Home24Regular /> },
  { id: 'move', label: 'Move File', icon: <FolderArrowRight24Regular /> },
  { id: 'create', label: 'Create File', icon: <DocumentAdd24Regular /> },
  { id: 'upload', label: 'Upload File', icon: <ArrowUpload24Regular /> },
  { id: 'delete', label: 'Delete File', icon: <Delete24Regular /> },
  { id: 'jobs', label: 'Job History', icon: <ClipboardTaskListLtr24Regular /> },
];

export function Sidebar({ activePage, onNavigate }: SidebarProps) {
  const styles = useStyles();
  const [expanded, setExpanded] = useState(true);

  return (
    <nav className={expanded ? styles.sidebarExpanded : styles.sidebar}>
      <button
        className={styles.hamburger}
        onClick={() => setExpanded(!expanded)}
        aria-label={expanded ? 'Collapse sidebar' : 'Expand sidebar'}
      >
        ☰
      </button>
      {navItems.map(item => {
        const isActive = item.id === activePage;
        if (expanded) {
          return (
            <button
              key={item.id}
              className={isActive ? styles.navItemActive : styles.navItem}
              onClick={() => onNavigate(item.id)}
              aria-current={isActive ? 'page' : undefined}
            >
              {item.icon}
              <span>{item.label}</span>
            </button>
          );
        }
        return (
          <button
            key={item.id}
            className={isActive ? styles.navItemCollapsedActive : styles.navItemCollapsed}
            onClick={() => onNavigate(item.id)}
            title={item.label}
            aria-label={item.label}
            aria-current={isActive ? 'page' : undefined}
          >
            {item.icon}
          </button>
        );
      })}
    </nav>
  );
}
