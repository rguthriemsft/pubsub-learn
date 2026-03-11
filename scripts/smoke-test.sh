#!/bin/bash
# Pre-Demo Smoke Test — verifies system is demo-ready

set -euo pipefail

readonly API_BASE="https://localhost:7031"
readonly PORTAL_BASE="http://localhost:5173"
PASSED=0
FAILED=0

if ! command -v jq &> /dev/null; then
    echo "❌ Error: jq is required. Install with: apt install jq"
    exit 1
fi

pass() { echo "✅ $1"; PASSED=$((PASSED + 1)); }
fail() { echo "❌ $1"; FAILED=$((FAILED + 1)); }

check_docker() {
    echo -e "\nChecking Docker..."
    if docker info &> /dev/null; then
        pass "Docker is running"
    else
        fail "Docker is not running"
    fi
}

check_api_health() {
    echo -e "\nChecking API health..."
    local response=$(curl -sk -w "\n%{http_code}" "${API_BASE}/health" 2>/dev/null || echo "")
    local http_code=$(echo "$response" | tail -n1)
    
    if [[ "$http_code" == "200" ]]; then
        local body=$(echo "$response" | sed '$d')
        if echo "$body" | jq -e '.status == "Healthy"' &> /dev/null; then
            pass "API health endpoint returned 200 with Healthy status"
        else
            fail "API health endpoint returned 200 but status is not Healthy"
        fi
    else
        fail "API health endpoint failed (HTTP $http_code)"
    fi
}

check_redis_health() {
    echo -e "\nChecking Redis health..."
    local http_code=$(curl -sk -o /dev/null -w "%{http_code}" "${API_BASE}/health/redis" 2>/dev/null || echo "000")
    [[ "$http_code" == "200" ]] && pass "Redis health endpoint returned 200" || fail "Redis health endpoint failed (HTTP $http_code)"
}

check_portal() {
    echo -e "\nChecking Portal..."
    local http_code=$(curl -s -o /dev/null -w "%{http_code}" "${PORTAL_BASE}" 2>/dev/null || echo "000")
    [[ "$http_code" == "200" ]] && pass "Portal is accessible" || fail "Portal is not accessible (HTTP $http_code)"
}

test_job_creation() {
    echo -e "\nTesting job creation..." >&2
    local response=$(curl -sk -w "\n%{http_code}" -X POST "${API_BASE}/api/files/create" \
        -H "Content-Type: application/json" \
        -d '{"path":"/smoke-test.txt","content":"test"}' 2>/dev/null || echo "")
    local http_code=$(echo "$response" | tail -n1)
    
    if [[ "$http_code" == "202" ]]; then
        local body=$(echo "$response" | sed '$d')
        local job_id=$(echo "$body" | jq -r '.jobId // empty')
        if [[ -n "$job_id" && "$job_id" != "null" ]]; then
            pass "Job created successfully (Job ID: ${job_id:0:8}...)" >&2
            echo "$job_id"
        else
            fail "Job created but no jobId in response" >&2
            echo ""
        fi
    else
        fail "Job creation failed (HTTP $http_code)" >&2
        echo ""
    fi
}

test_job_status_retrieval() {
    local job_id="$1"
    if [[ -z "$job_id" ]]; then
        fail "Job status retrieval skipped (no job ID)"
        return
    fi
    
    echo -e "\nTesting job status retrieval..."
    local http_code=$(curl -sk -o /dev/null -w "%{http_code}" "${API_BASE}/api/jobs/${job_id}/status" 2>/dev/null || echo "000")
    [[ "$http_code" == "200" ]] && pass "Job status retrieved successfully" || fail "Job status retrieval failed (HTTP $http_code)"
}

test_job_listing() {
    echo -e "\nTesting job listing..."
    local http_code=$(curl -sk -o /dev/null -w "%{http_code}" "${API_BASE}/api/jobs" 2>/dev/null || echo "000")
    [[ "$http_code" == "200" ]] && pass "Job listing endpoint returned 200" || fail "Job listing failed (HTTP $http_code)"
}

echo "============================================================================"
echo "Pre-Demo Smoke Test"
echo "============================================================================"

check_docker
check_api_health
check_redis_health
check_portal

job_id=$(test_job_creation)
test_job_status_retrieval "$job_id"
test_job_listing

echo -e "\n============================================================================"
echo "Smoke Test Results"
echo "============================================================================"
echo "✅ Passed: $PASSED"
echo "❌ Failed: $FAILED"
echo "============================================================================"

if [[ $FAILED -gt 0 ]]; then
    echo "❌ Smoke test FAILED — system is NOT demo-ready"
    exit 1
else
    echo "✅ Smoke test PASSED — system is demo-ready"
    exit 0
fi
