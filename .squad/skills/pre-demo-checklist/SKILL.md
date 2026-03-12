# Pre-Demo Verification Checklist

**Purpose**: Ensure the system is demo-ready by running a comprehensive smoke test that validates all critical paths work end-to-end.

**When to use**: Before any live demo, presentation, or stakeholder review. Run this 24 hours before demo time to allow time for fixes.

**Owner**: Quality Gate (Parker) or any team member running the demo.

---

## Overview

This skill implements a pre-demo smoke test that verifies:
1. All services start successfully via Aspire orchestration
2. Health checks pass for all dependencies
3. The API can accept and process a job
4. The Portal UI is accessible and can communicate with the API
5. Documentation (demo script) matches actual configuration

**Success criteria**: All checks pass in under 60 seconds. If any check fails, the system is NOT demo-ready.

---

## The Smoke Test Script

Create `scripts/smoke-test.sh` in the project root:

```bash
#!/bin/bash
set -euo pipefail

echo "🔥 Pre-Demo Smoke Test"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"

# Color codes for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Failure tracking
FAILURES=0

fail() {
    echo -e "${RED}❌ $1${NC}"
    FAILURES=$((FAILURES + 1))
}

pass() {
    echo -e "${GREEN}✅ $1${NC}"
}

warn() {
    echo -e "${YELLOW}⚠️  $1${NC}"
}

# Step 1: Verify Aspire is running
echo "1️⃣  Checking Aspire dashboard..."
if curl -sf https://localhost:17275 > /dev/null 2>&1; then
    pass "Aspire dashboard running"
else
    fail "Aspire dashboard not reachable at https://localhost:17275"
    warn "Run: dotnet run --project aspire/AppHost"
fi

# Step 2: Extract API port from Aspire config
echo "2️⃣  Extracting API port from Aspire configuration..."
if [ -f "aspire/AppHost/Program.cs" ]; then
    API_PORT=$(grep -A2 'AddProject<Projects.FileOperationsApi>' aspire/AppHost/Program.cs | grep -o 'Port = [0-9]*' | grep -o '[0-9]*' || echo "")
    if [ -z "$API_PORT" ]; then
        fail "Could not extract API port from aspire/AppHost/Program.cs"
    else
        pass "API configured on port ${API_PORT}"
    fi
else
    fail "aspire/AppHost/Program.cs not found"
fi

# Step 3: Verify API health
echo "3️⃣  Checking API health..."
if [ -n "$API_PORT" ]; then
    if curl -sf "https://localhost:${API_PORT}/health" > /dev/null 2>&1; then
        pass "API healthy on port ${API_PORT}"
    else
        fail "API not healthy at https://localhost:${API_PORT}/health"
    fi
fi

# Step 4: Verify Redis connectivity
echo "4️⃣  Checking Redis connectivity..."
if [ -n "$API_PORT" ]; then
    REDIS_RESPONSE=$(curl -sf "https://localhost:${API_PORT}/health/redis" || echo "")
    if echo "$REDIS_RESPONSE" | grep -q '"status":"healthy"'; then
        pass "Redis connected"
    else
        fail "Redis health check failed"
        echo "Response: $REDIS_RESPONSE"
    fi
fi

# Step 5: Extract Portal port from Aspire config
echo "5️⃣  Extracting Portal port from Aspire configuration..."
if [ -f "aspire/AppHost/Program.cs" ]; then
    PORTAL_PORT=$(grep -A2 'AddViteApp' aspire/AppHost/Program.cs | grep -o 'Port = [0-9]*' | grep -o '[0-9]*' || echo "")
    if [ -z "$PORTAL_PORT" ]; then
        fail "Could not extract Portal port from aspire/AppHost/Program.cs"
    else
        pass "Portal configured on port ${PORTAL_PORT}"
    fi
fi

# Step 6: Verify Portal is running
echo "6️⃣  Checking Portal..."
if [ -n "$PORTAL_PORT" ]; then
    if curl -sf "http://localhost:${PORTAL_PORT}" > /dev/null 2>&1; then
        pass "Portal running on port ${PORTAL_PORT}"
    else
        fail "Portal not running at http://localhost:${PORTAL_PORT}"
    fi
fi

# Step 7: Verify job creation (happy path)
echo "7️⃣  Testing job creation..."
if [ -n "$API_PORT" ]; then
    RESPONSE=$(curl -sf -X POST "https://localhost:${API_PORT}/api/files/create" \
        -H "Content-Type: application/json" \
        -d '{"path": "/smoke-test.txt", "content": "test"}' || echo "")
    
    if echo "$RESPONSE" | grep -q '"status":"Pending"'; then
        JOB_ID=$(echo "$RESPONSE" | grep -o '"jobId":"[^"]*"' | cut -d'"' -f4)
        pass "Job created: ${JOB_ID}"
        
        # Step 8: Verify job status retrieval
        echo "8️⃣  Testing job status retrieval..."
        if curl -sf "https://localhost:${API_PORT}/api/jobs/${JOB_ID}/status" | grep -q '"jobId"'; then
            pass "Job status retrieval works"
        else
            fail "Job status retrieval failed for job ${JOB_ID}"
        fi
    else
        fail "Job creation failed"
        echo "Response: $RESPONSE"
    fi
fi

# Step 9: Verify demo script accuracy
echo "9️⃣  Validating demo script documentation..."
if [ -f "docs/demo-script.md" ]; then
    # Check for wrong port references
    if [ -n "$API_PORT" ] && grep -q "localhost:5079" docs/demo-script.md && [ "$API_PORT" != "5079" ]; then
        fail "Demo script references wrong API port (5079 instead of ${API_PORT})"
    else
        pass "Demo script port references are accurate"
    fi
    
    # Check test count claims
    CLAIMED_COUNT=$(grep -o '[0-9]* \.NET tests' docs/demo-script.md | head -1 | grep -o '[0-9]*' || echo "0")
    if [ "$CLAIMED_COUNT" != "0" ]; then
        warn "Demo script claims ${CLAIMED_COUNT} .NET tests — verify this manually with 'dotnet test --list-tests'"
    fi
else
    warn "docs/demo-script.md not found — skipping documentation validation"
fi

# Step 10: Check for production code issues
echo "🔟  Checking for production code anti-patterns..."

# Check for NotImplementedException
if grep -r "NotImplementedException" backend/ shared/ --include="*.cs" --exclude-dir=bin --exclude-dir=obj 2>/dev/null | grep -v "^Binary"; then
    fail "NotImplementedException found in production code"
else
    pass "No NotImplementedException in production code"
fi

# Check for Mock types outside tests
if grep -r "class.*Mock\|interface.*Mock" backend/ shared/ --include="*.cs" --exclude-dir=bin --exclude-dir=obj 2>/dev/null | grep -v "^Binary"; then
    fail "Mock types found in production code (backend/ or shared/)"
else
    pass "No Mock types in production code"
fi

# Summary
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
if [ $FAILURES -eq 0 ]; then
    echo -e "${GREEN}🎉 All smoke tests passed! System is demo-ready.${NC}"
    exit 0
else
    echo -e "${RED}💥 $FAILURES check(s) failed. System is NOT demo-ready.${NC}"
    exit 1
fi
```

**Make it executable**:
```bash
chmod +x scripts/smoke-test.sh
```

---

## Usage

### Before Every Demo

1. **Start the system** (if not already running):
   ```bash
   dotnet run --project aspire/AppHost
   ```

2. **Wait for all services to start** (30-60 seconds)

3. **Run the smoke test**:
   ```bash
   ./scripts/smoke-test.sh
   ```

4. **Verify output**: All checks should pass. If any fail, fix before demo.

---

## What Each Check Validates

| Check | Purpose | Catches |
|-------|---------|---------|
| Aspire Dashboard | Orchestration is running | Aspire not started, port conflicts |
| API Port Extraction | Config parsing works | Aspire config syntax errors |
| API Health | API service is up | Startup failures, DI errors |
| Redis Health | Redis connectivity works | TLS config issues, connection string errors |
| Portal Port Extraction | Portal config is correct | Aspire config issues |
| Portal Running | Frontend is accessible | Vite build failures, port conflicts |
| Job Creation | Happy path works end-to-end | Business logic errors, validation failures |
| Job Status | Status endpoint works | Repository errors, query failures |
| Demo Script Validation | Documentation matches reality | Port mismatches, stale docs |
| NotImplementedException | No stubs in production | Incomplete implementations |
| Mock Detection | No test doubles in production | Development scaffolding left behind |

---

## Integration with CI

Add this to `.github/workflows/ci.yml`:

```yaml
smoke-test:
  name: Integration Smoke Test
  runs-on: ubuntu-latest
  needs: [build-and-test, portal-build]
  
  steps:
    - uses: actions/checkout@v4
    
    - name: Setup .NET SDK
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '10.0.x'
    
    - name: Setup Node.js
      uses: actions/setup-node@v4
      with:
        node-version: '22'
    
    - name: Start Aspire AppHost
      run: |
        cd aspire/AppHost
        dotnet run &
        echo "Waiting for services to start..."
        sleep 45
    
    - name: Run smoke tests
      run: ./scripts/smoke-test.sh
      timeout-minutes: 2
```

---

## Pre-Demo Manual Checklist

In addition to the automated smoke test, verify these manually:

- [ ] All Docker images are pulled (`docker pull redis:7.4`, etc.)
- [ ] `dotnet build` completes without warnings
- [ ] All tests pass (`dotnet test --filter "FullyQualifiedName!~Integration"`)
- [ ] Portal tests pass (`cd portal && npm test`)
- [ ] Browser tabs are pre-opened (Dashboard, Portal, Swagger, VS Code)
- [ ] Demo script is open and ready
- [ ] Screen sharing/presentation mode is configured
- [ ] Backup plan if Aspire fails (manual service startup commands ready)

---

## Troubleshooting

### "Aspire dashboard not reachable"
- **Cause**: Aspire not started or still starting
- **Fix**: Run `dotnet run --project aspire/AppHost` and wait 30-60 seconds

### "API not healthy"
- **Cause**: DI container error, missing config, or port conflict
- **Fix**: Check Aspire logs for startup errors, verify connection strings

### "Redis health check failed"
- **Cause**: Redis not started, TLS mismatch, or connection string wrong
- **Fix**: Verify Redis container is running in Aspire, check TLS config

### "Job creation failed"
- **Cause**: Validation error, database schema missing, or business logic bug
- **Fix**: Check API logs, verify SQL schema is initialized

### "Demo script references wrong port"
- **Cause**: Documentation drift — script wasn't updated after code changed
- **Fix**: Update `docs/demo-script.md` to use correct port from Aspire config

### "NotImplementedException in production code"
- **Cause**: Incomplete implementation or scaffolding not removed
- **Fix**: Implement the method or remove the dead code

### "Mock types in production code"
- **Cause**: Development scaffolding left in place
- **Fix**: Remove mock registrations, use real implementations

---

## History

- **2025-03-08**: Initial version created after demo prep failure retrospective
- **Purpose**: Prevent the 7 issues that wasted 95 minutes during demo prep

---

## Success Metrics

- **Before this skill**: 7 demo-blocking issues found minutes before demo
- **After this skill**: Zero demo-blocking issues if smoke test passes
- **Target**: Run this 24 hours before every demo, catch issues early

---

## Related Skills

- **Quality Gate Review**: Parker's core review process
- **CI/CD Pipeline**: Integration with automated testing
- **Documentation Validation**: Ensuring docs match code

---

## Maintenance

**Update this skill when**:
- New services are added to Aspire orchestration
- New health check endpoints are created
- Demo script format changes
- New anti-patterns need detection (add checks to Step 10)

**Owner**: Parker (Quality Gate)
