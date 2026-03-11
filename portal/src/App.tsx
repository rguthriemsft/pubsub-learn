import { useState } from 'react';
import { makeStyles, tokens } from '@fluentui/react-components';
import { Header } from './components/Header';
import { Sidebar, type NavPage } from './components/Sidebar';
import { Breadcrumb } from './components/Breadcrumb';
import { ErrorBoundary } from './components/ErrorBoundary';
import { HomePage } from './pages/HomePage';
import { OperationPage } from './pages/OperationPage';
import { JobHistoryPage } from './pages/JobHistoryPage';

const useStyles = makeStyles({
  root: {
    display: 'flex',
    flexDirection: 'column',
    height: '100vh',
    overflow: 'hidden',
  },
  body: {
    display: 'flex',
    flexGrow: 1,
    overflow: 'hidden',
  },
  main: {
    flexGrow: 1,
    overflow: 'auto',
    backgroundColor: tokens.colorNeutralBackground2,
  },
});

function App() {
  const styles = useStyles();
  const [activePage, setActivePage] = useState<NavPage>('home');

  const renderPage = () => {
    switch (activePage) {
      case 'home':
        return (
          <>
            <Breadcrumb segments={[]} />
            <HomePage onNavigate={setActivePage} />
          </>
        );
      case 'move':
        return <OperationPage operationType="move" />;
      case 'create':
        return <OperationPage operationType="create" />;
      case 'upload':
        return <OperationPage operationType="upload" />;
      case 'delete':
        return <OperationPage operationType="delete" />;
      case 'jobs':
        return <JobHistoryPage />;
    }
  };

  return (
    <div className={styles.root}>
      <Header />
      <div className={styles.body}>
        <Sidebar activePage={activePage} onNavigate={setActivePage} />
        <main className={styles.main}>
          <ErrorBoundary key={activePage}>{renderPage()}</ErrorBoundary>
        </main>
      </div>
    </div>
  );
}

export default App;
