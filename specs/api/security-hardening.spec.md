# Security Hardening Specification

**Version**: 1.0.0
**Status**: Approved
**Constitution**: §6.5, §8.1
**Branch**: `007-security-observability-e2e`

## 1. Purpose

Harden the File Operations API against common web vulnerabilities per OWASP
Top 10 guidelines. The current API has no rate limiting, no security headers,
and no request size enforcement.

## 2. Scope

### In Scope

- Rate limiting middleware (per-IP, configurable)
- Security response headers (CSP, HSTS, X-Content-Type-Options, X-Frame-Options, Referrer-Policy)
- Request body size limits
- PII redaction in structured logging
- CORS origin validation tightening

### Out of Scope

- Authentication/authorization (separate feature)
- Managed Identity migration (deployment phase)
- WAF or Azure Front Door (infrastructure phase)

## 3. Rate Limiting

### 3.1. Strategy

Use ASP.NET Core's built-in `Microsoft.AspNetCore.RateLimiting` middleware
with a fixed-window rate limiter.

### 3.2. Configuration

| Parameter | Default (Dev) | Production |
|-----------|--------------|------------|
| Window | 60 seconds | 60 seconds |
| Permit Limit | 100 requests/window | 60 requests/window |
| Queue Limit | 0 (reject immediately) | 0 |
| Auto Replenishment | true | true |

### 3.3. Behavior

- Rate limit by client IP address (`HttpContext.Connection.RemoteIpAddress`)
- Return `429 Too Many Requests` with `Retry-After` header when exceeded
- Response body: RFC 9457 problem details format
- Health check endpoints (`/health`, `/alive`) are exempt from rate limiting

### 3.4. Configuration Source

Rate limit values come from `appsettings.json` under `RateLimiting` section:

```json
{
  "RateLimiting": {
    "PermitLimit": 100,
    "WindowSeconds": 60,
    "QueueLimit": 0
  }
}
```

## 4. Security Headers

All API responses MUST include the following headers:

| Header | Value | Purpose |
|--------|-------|---------|
| `Content-Security-Policy` | `default-src 'none'; frame-ancestors 'none'` | Prevent XSS and clickjacking on API responses |
| `X-Content-Type-Options` | `nosniff` | Prevent MIME-type sniffing |
| `X-Frame-Options` | `DENY` | Prevent clickjacking |
| `Referrer-Policy` | `strict-origin-when-cross-origin` | Limit referrer leakage |
| `Permissions-Policy` | `camera=(), microphone=(), geolocation=()` | Disable unnecessary browser features |

HSTS is NOT applied at the application level — it is the responsibility of
the reverse proxy / load balancer in production.

### 4.1. Implementation

A single `SecurityHeadersMiddleware` class that appends headers to every
response. Registered early in the middleware pipeline (after CORS, before
routing).

## 5. Request Size Limits

### 5.1. Body Size

Configure Kestrel's `MaxRequestBodySize` to 10 MB. This prevents
oversized payloads from consuming server memory.

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10 MB
});
```

### 5.2. Behavior

Requests exceeding the limit receive `413 Content Too Large` from Kestrel
before reaching the application pipeline.

## 6. PII Redaction

### 6.1. Strategy

Ensure no file paths or user-identifiable data appear in logs at
Information level or below. Paths are logged at Debug level only.

### 6.2. Implementation

- Add a `[LoggerMessage]` source-generated logging pattern to API endpoints
- Use semantic log templates with named parameters
- File paths use `{FilePath:l}` format specifier to allow log filtering

## 7. CORS Hardening

### 7.1. Changes

- Development: Allow `http://localhost:5173` (Vite dev server) only
- Production: Require `AllowedCorsOrigins` configuration; fail-fast if missing
  (already implemented in BUG-001 fix — verify and document)

## 8. Middleware Pipeline Order

After security hardening, the middleware pipeline order MUST be:

1. `UseSecurityHeaders()` (new)
2. `UseCors()`
3. `UseRateLimiter()` (new)
4. Correlation ID middleware
5. Cache-Control error middleware
6. Exception handler
7. FastEndpoints
8. Default endpoints (health checks)

## 9. Acceptance Criteria

- [ ] Rate limiting returns 429 with Retry-After header when exceeded
- [ ] All responses include security headers from §4
- [ ] Oversized requests return 413
- [ ] Health endpoints are exempt from rate limiting
- [ ] Rate limit configuration is loaded from appsettings.json
- [ ] Existing tests continue to pass
- [ ] New contract tests verify rate limiting and security headers
