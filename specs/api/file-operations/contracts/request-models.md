# Contract: Operation Request Models

**Feature**: File Operations API  
**Spec Reference**: §4.1–§4.4

---

## Move Request

```json
POST /api/files/move
Content-Type: application/json

{
  "sourcePath": "/documents/report.pdf",
  "destinationPath": "/archive/2026/report.pdf"
}
```

| Field | Type | Required | Validation Rules |
|-------|------|----------|------------------|
| `sourcePath` | string | MUST | Non-empty, valid path (§7.1), ≠ `destinationPath` (§7.2) |
| `destinationPath` | string | MUST | Non-empty, valid path (§7.1) |

---

## Create Request

```json
POST /api/files/create
Content-Type: application/json

{
  "path": "/documents/notes.txt",
  "content": "Initial file content"
}
```

| Field | Type | Required | Validation Rules |
|-------|------|----------|------------------|
| `path` | string | MUST | Non-empty, valid path (§7.1) |
| `content` | string | MAY | Defaults to `""` if omitted or null (§7.4) |

---

## Upload Request

```json
POST /api/files/upload
Content-Type: application/json

{
  "destinationPath": "/uploads/image.png",
  "blobReference": "staging/abc123/image.png"
}
```

| Field | Type | Required | Validation Rules |
|-------|------|----------|------------------|
| `destinationPath` | string | MUST | Non-empty, valid path (§7.1) |
| `blobReference` | string | MUST | Non-empty, valid blob ref (§7.3) — no spaces, no `..` |

---

## Delete Request

```json
POST /api/files/delete
Content-Type: application/json

{
  "path": "/documents/old-report.pdf"
}
```

| Field | Type | Required | Validation Rules |
|-------|------|----------|------------------|
| `path` | string | MUST | Non-empty, valid path (§7.1) |

---

## JSON Serialization Rules

- Property names in JSON use **camelCase** (ASP.NET default with System.Text.Json).
- C# model properties use **PascalCase** (C# convention); STJ maps automatically.
- Unknown/extra JSON fields MUST be silently ignored (§5.6).
- Type mismatches (e.g., number where string expected) return 400 Malformed (§5.6).
