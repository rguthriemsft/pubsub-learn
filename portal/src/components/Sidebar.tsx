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
    backgroundColor: tokens.colorNeutralBackground6,
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    ...shorthands.padding(tokens.spacingVerticalS, '0'),
    ...shorthands.gap(tokens.spacingVerticalXS),
    flexShrink: 0,
  },
  sidebarExpanded: {
    width: '220px',
    backgroundColor: tokens.colorNeutralBackground6,
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.padding(tokens.spacingVerticalS, '0'),
    ...shorthands.gap(tokens.spacingVerticalXXS),
    flexShrink: 0,
  },
  navItem: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap(tokens.spacingHorizontalM),
    ...shorthands.padding(tokens.spacingVerticalMNudge, tokens.spacingHorizontalL),
    cursor: 'pointer',
    color: tokens.colorNeutralForeground3,
    backgroundColor: 'transparent',
    ...shorthands.border('none'),
    width: '100%',
    textAlign: 'left',
    fontSize: tokens.fontSizeBase300,
    ':hover': {
      backgroundColor: tokens.colorNeutralBackground5Hover,
      color: tokens.colorNeutralForegroundOnBrand,
    },
  },
  navItemActive: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap(tokens.spacingHorizontalM),
    ...shorthands.padding(tokens.spacingVerticalMNudge, tokens.spacingHorizontalL),
    cursor: 'pointer',
    color: tokens.colorNeutralForegroundOnBrand,
    backgroundColor: tokens.colorBrandBackground,
    ...shorthands.border('none'),
    width: '100%',
    textAlign: 'left',
    fontSize: tokens.fontSizeBase300,
    ':hover': {
      backgroundColor: tokens.colorBrandBackgroundHover,
    },
  },
  navItemCollapsed: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding(tokens.spacingVerticalMNudge),
    cursor: 'pointer',
    color: tokens.colorNeutralForeground3,
    backgroundColor: 'transparent',
    ...shorthands.border('none'),
    width: '100%',
    ':hover': {
      backgroundColor: tokens.colorNeutralBackground5Hover,
      color: tokens.colorNeutralForegroundOnBrand,
    },
  },
  navItemCollapsedActive: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding(tokens.spacingVerticalMNudge),
    cursor: 'pointer',
    color: tokens.colorNeutralForegroundOnBrand,
    backgroundColor: tokens.colorBrandBackground,
    ...shorthands.border('none'),
    width: '100%',
    ':hover': {
      backgroundColor: tokens.colorBrandBackgroundHover,
    },
  },
  hamburger: {
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    ...shorthands.padding(tokens.spacingVerticalMNudge),
    cursor: 'pointer',
    color: tokens.colorNeutralForeground3,
    backgroundColor: 'transparent',
    ...shorthands.border('none'),
    width: '100%',
    marginBottom: tokens.spacingVerticalS,
    ':hover': {
      backgroundColor: tokens.colorNeutralBackground5Hover,
      color: tokens.colorNeutralForegroundOnBrand,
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
  const [expanded, setExpanded] = useState(() => {
    const saved = localStorage.getItem('sidebar-expanded');
    return saved === null ? true : saved === 'true';
  });

  const toggleExpanded = () => {
    const next = !expanded;
    setExpanded(next);
    localStorage.setItem('sidebar-expanded', String(next));
  };

  return (
    <nav className={expanded ? styles.sidebarExpanded : styles.sidebar}>
      <button
        className={styles.hamburger}
        onClick={toggleExpanded}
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
