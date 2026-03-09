# Feature Specification: Portal UI (Feature 5)

**Status**: Implemented  
**Created**: 2025-01-12  
**Last Updated**: 2025-01-12  
**Governing Specs**: `specs/system.md`, `specs/constitution.md`

## §1. Overview

The Portal UI is a single-page application (SPA) providing a web interface for submitting asynchronous file operations and monitoring job progress. It communicates with the File Operations API (Feature 1) and Job Status endpoint (Feature 3) to provide a complete self-service experience.

### §1.1 Scope

**In scope:**
- Operation submission forms for move, create, upload, and delete file operations
- Real-time job status polling with exponential backoff
- Azure Portal–style navigation (dark sidebar, blue header, breadcrumbs)
- Correlation ID propagation from portal → API
- Client-side input validation before submission
- Job accepted confirmation with polling integration

**Out of scope:**
- Authentication and authorization (future feature)
- Job history data grid (placeholder only — requires SQL integration)
- File content preview or editing
- Batch operations
- Real-time push notifications (SignalR — future enhancement)

## §2. Technology

| Component | Technology | Version |
|-----------|-----------|---------|
| Framework | React | 19.2+ |
| Language | TypeScript | 5.9+ |
| Build Tool | Vite | 7.3+ |
| Component Library | Fluent UI React v9 | 9.73+ |
| Icons | @fluentui/react-icons | 2.0+ |
| Test Runner | Vitest | 4.0+ |
| Test Library | @testing-library/react | 16.3+ |
| Routing | Client-side state (useState) | — |

## §3. Architecture

### §3.1 Application Structure

```
portal/
├── src/
│   ├── components/        # Reusable UI components
│   │   ├── Header.tsx     # Blue header bar (#0078d4)
│   │   ├── Sidebar.tsx    # Dark sidebar navigation (#1b1a19)
│   │   ├── Breadcrumb.tsx # Page breadcrumbs
│   │   ├── JobStatusCard.tsx  # Job status display with badges
│   │   └── OperationForm.tsx  # Generic form for all operations
│   ├── hooks/
│   │   └── useJobPolling.ts   # Exponential backoff polling hook
│   ├── pages/
│   │   ├── HomePage.tsx       # Dashboard with quick action cards
│   │   ├── OperationPage.tsx  # Wrapper for operation forms
│   │   └── JobHistoryPage.tsx # Placeholder for future data grid
│   ├── services/
│   │   └── apiClient.ts   # Fetch-based API client with correlation IDs
│   ├── types/
│   │   └── api.ts         # TypeScript interfaces matching API contracts
│   └── test/              # Vitest test files
├── vite.config.ts         # Vite config with API proxy
└── package.json
```

### §3.2 Data Flow

```
User → OperationForm → apiClient (POST /api/files/{op})
                          ↓
                    JobAcceptedResponse { jobId, statusUrl }
                          ↓
                    useJobPolling (GET /api/jobs/{id}/status)
                          ↓ (exponential backoff)
                    JobStatusCard (Submitted → Processing → Completed/Failed)
```

## §4. Component Contracts

### §4.1 Header
- Fixed height: 48px
- Background: Azure Blue (#0078d4)
- Displays: "Portal Job System" title and "File Operations Management" subtitle

### §4.2 Sidebar
- Collapsible dark navigation panel
- Background: #1b1a19 (collapsed: 48px, expanded: 220px)
- Active item: #0078d4 highlight
- Navigation items: Home, Move File, Create File, Upload File, Delete File, Job History
- Hamburger toggle with ARIA labels

### §4.3 OperationForm
- Renders conditional fields based on `operationType` prop
- **Move**: Source Path + Destination Path
- **Create**: File Path + Content (optional textarea)
- **Upload**: Destination Path + Blob Reference
- **Delete**: Source Path only
- Displays validation errors from API (ProblemDetails format)
- Shows "Job Accepted" card with job ID and status URL after submission
- Integrates with `useJobPolling` for automatic status tracking

### §4.4 JobStatusCard
- Displays job state with colored Badge (Submitted=info, Processing=warning, Completed=success, Failed=danger)
- Shows progress bar when polling is active
- Renders result/error details when job is terminal

## §5. API Integration

### §5.1 API Client

All requests include:
- `Content-Type: application/json`
- `X-Correlation-ID: {uuid}` (generated per-request)

### §5.2 Endpoints Consumed

| Method | Path | Purpose |
|--------|------|---------|
| POST | /api/files/move | Submit move operation |
| POST | /api/files/create | Submit create operation |
| POST | /api/files/upload | Submit upload operation |
| POST | /api/files/delete | Submit delete operation |
| GET | /api/jobs/{id}/status | Poll job status |

### §5.3 Error Handling

API errors follow RFC 9457 ProblemDetails format. The portal:
- Displays the `title` field as the error message
- Maps `errors` object to field-level validation messages
- Wraps non-API errors (network failures) in a generic message

## §6. Polling Behavior

### §6.1 Exponential Backoff

| Parameter | Value |
|-----------|-------|
| Initial interval | 1000ms |
| Backoff multiplier | 1.5x |
| Maximum interval | 10000ms |
| Maximum attempts | 60 |

### §6.2 Terminal States

Polling stops when:
- `state === 'Completed'` (success)
- `state === 'Failed'` (error)
- Maximum attempts exceeded (timeout error displayed)
- User navigates away (cleanup via `useEffect` unmount)

## §7. Aspire Integration

The portal is registered in the Aspire AppHost as an npm app:
```csharp
builder.AddNpmApp("portal", "../../portal", "dev")
    .WithReference(api)
    .WaitFor(api)
    .WithHttpEndpoint(port: 5173, env: "PORT")
    .WithExternalHttpEndpoints();
```

The Vite dev server proxies `/api` requests to the API backend, using Aspire service discovery environment variables when available.

## §8. Non-Functional Requirements

### §8.1 Accessibility
- All interactive elements have ARIA labels
- Sidebar toggle has `aria-label` for collapse/expand state
- Active navigation item uses `aria-current="page"`
- Semantic HTML: `<header>`, `<nav>`, `<main>`, `<form>`

### §8.2 Performance
- Production bundle: < 500KB gzipped (current: ~136KB gzipped)
- Lazy polling prevents unnecessary API load
- Timer cleanup prevents memory leaks on unmount

### §8.3 Design Compliance
Per Constitution §6.6:
- All components use Fluent UI v9 from `@fluentui/react-components`
- Styling uses `makeStyles()` and Fluent UI tokens
- Azure Portal aesthetic: dark sidebar, blue header, neutral backgrounds

## §9. Testing

### §9.1 Test Coverage

| Test File | Tests | Category |
|-----------|-------|----------|
| Header.test.tsx | 3 | Component rendering |
| Sidebar.test.tsx | 6 | Navigation, ARIA, collapse |
| HomePage.test.tsx | 4 | Dashboard cards |
| useJobPolling.test.ts | 7 | Polling lifecycle |
| apiClient.test.ts | 5 | API methods, errors |
| **Total** | **25** | |

### §9.2 Test Patterns
- All component tests wrap in `FluentProvider` with `webLightTheme`
- API client tests mock `fetch` globally
- Polling hook tests use real timers with short intervals (50ms)
- No snapshot tests — assertion-based testing per Playwright guidelines

## §10. Cross-References

- `specs/api/file-operations/spec.md` — API endpoint contracts consumed by portal
- `specs/api/jobs-service/spec.md` — Job state machine and status response format
- `specs/constitution.md §6.6` — Frontend standards (Fluent UI, theme tokens)
- `specs/system.md §6.5` — Portal SPA requirements
