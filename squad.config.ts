import type { SquadConfig } from '@bradygaster/squad';

/**
 * Squad Configuration for pubsub-learn
 * 
 */
const config: SquadConfig = {
  version: '1.0.0',
  
  models: {
    defaultModel: 'claude-opus-4.6-1m',
    defaultTier: 'premium',
    fallbackChains: {
      premium: ['claude-opus-4.6-1m', 'claude-opus-4.6', 'claude-opus-4.5', 'claude-sonnet-4.5'],
      standard: ['claude-opus-4.6-1m', 'claude-opus-4.6', 'claude-opus-4.5', 'claude-sonnet-4.5'],
      fast: ['claude-opus-4.6-1m', 'claude-opus-4.6', 'claude-opus-4.5', 'claude-sonnet-4.5']
    },
    preferSameProvider: true,
    respectTierCeiling: false,
    nuclearFallback: {
      enabled: false,
      model: 'claude-sonnet-4.5',
      maxRetriesBeforeNuclear: 3
    }
  },
  
  routing: {
    rules: [
      {
        workType: 'feature-dev',
        agents: ['@scribe'],
        confidence: 'high'
      },
      {
        workType: 'bug-fix',
        agents: ['@scribe'],
        confidence: 'high'
      },
      {
        workType: 'testing',
        agents: ['@scribe'],
        confidence: 'high'
      },
      {
        workType: 'documentation',
        agents: ['@scribe'],
        confidence: 'high'
      }
    ],
    governance: {
      eagerByDefault: true,
      scribeAutoRuns: false,
      allowRecursiveSpawn: false
    }
  },
  
  casting: {
    allowlistUniverses: [
      'The Usual Suspects',
      'Breaking Bad',
      'The Wire',
      'Firefly'
    ],
    overflowStrategy: 'generic',
    universeCapacity: {}
  },
  
  platforms: {
    vscode: {
      disableModelSelection: false,
      scribeMode: 'sync'
    }
  }
};

export default config;
