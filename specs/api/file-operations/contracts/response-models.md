# Contract: Response Models

**Feature**: File Operations API  
**Spec Reference**: §5.1–§5.11

---

## 202 Accepted (Success)

All four endpoints return the same success response.

```json
HTTP/1.1 202 Accepted
Content-Type: application/json

{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "jobType": "move",
  "status": "Submitted",
  "statusUrl": "/api/jobs/3fa85f64-5717-4562-b3fc-2c963f66afa6/status"
}
```

| Field | Type | Always Present | Rules |
|-------|------|----------------|-------|
| `jobId` | string | MUST | GUID v4, lowercase dashed, 36 characters |
| `jobType` | string | MUST | `move` \| `create` \| `upload` \| `delete` |
| `status` | string | MUST | Always `"Submitted"` |
| `statusUrl` | string | MUST | `/api/jobs/{jobId}/status` — relative, no encoding needed |

No `Location` header. The `statusUrl` body field serves this purpose (§5.9).

---

## 400 Bad Request — Validation (§5.2)

```json
HTTP/1.1 400 Bad Request
Content-Type: application/json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation Failed",
  "status": 400,
  "errors": {
    "sourcePath": ["sourcePath is required."],
    "destinationPath": ["destinationPath must not equal sourcePath."]
  }
}
```

All failing fields reported simultaneously — not first-failure-only.

---

## 400 Bad Request — Malformed JSON (§5.6)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Malformed Request Body",
  "status": 400,
  "errors": {
    "$": ["The JSON request body could not be parsed."]
  }
}
```

Returned for invalid JSON syntax AND type mismatches. Distinct from
field validation (§5.2).

---

## 400 Bad Request — Empty Body (§5.7)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Request Body Required",
  "status": 400,
  "errors": {
    "$": ["A non-empty JSON request body is required."]
  }
}
```

---

## 405 Method Not Allowed (§5.5)

```json
HTTP/1.1 405 Method Not Allowed
Content-Type: application/json
Allow: POST

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.6",
  "title": "Method Not Allowed",
  "status": 405
}
```

---

## 415 Unsupported Media Type (§5.4)

```json
HTTP/1.1 415 Unsupported Media Type
Content-Type: application/json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.16",
  "title": "Unsupported Media Type",
  "status": 415
}
```

Triggered when `Content-Type` is present and not `application/json`.
Parameters like `charset=utf-8` are ignored.

---

## 500 Internal Server Error (§5.3)

```json
HTTP/1.1 500 Internal Server Error
Content-Type: application/json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Internal Server Error",
  "status": 500
}
```

No error details exposed to caller. Error logged via ILogger (§8.2).

---

## 413 Payload Too Large (§5.11)

Kestrel-generated plain text response. No JSON body. No application
handler invoked. Governed by `MaxRequestBodySize` (30,000,000 bytes).

---

## Response Headers Summary (§5.9)

| Status | Required Headers |
|--------|-----------------|
| 202 | `Content-Type: application/json` |
| 400 | `Content-Type: application/json` |
| 405 | `Content-Type: application/json`, `Allow: POST` |
| 415 | `Content-Type: application/json` |
| 500 | `Content-Type: application/json` |
| 413 | None (Kestrel plain-text) |

SHOULD headers for error responses: `Cache-Control: no-store`.  
MUST NOT emit: `X-Powered-By` or server-identification headers.
