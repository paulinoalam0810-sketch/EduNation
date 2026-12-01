# Privacy and data handling

## Scope

Privacy features are institution-scoped. A signed-in user can export the account and records linked to the currently active institution, create privacy requests, review their own request history, and cancel a request while it is pending.

The JSON export currently includes:
- Identity account fields that are safe to disclose (email, phone, confirmation and MFA state).
- Active institution and membership metadata.
- Student, teacher or guardian profile linked by the account email, when one exists.
- Linked enrollment, attendance and grade records for the matched student.
- Guardian relationship metadata and metadata for documents shared with approved linked students; a guardian export does not disclose the linked students' academic or financial records.
- Student charges, adjustments, payments and payment allocations for the matched student.
- Notifications addressed to the account and the account's own audit activity.
- Metadata for documents uploaded by the user or linked to the matched student/teacher/approved guardian relationship.

The export deliberately excludes password hashes, security stamps, refresh tokens, authentication secrets, document file contents, and records belonging to other institutions. Document contents must be obtained through the existing authorized document-download workflow. Users who belong to multiple institutions must switch institutions and export each institution separately.

## Privacy request workflow

Supported request types are `DataAccess` and `Erasure`.

Allowed state transitions:
- Pending -> InReview or Cancelled.
- InReview -> Approved or Rejected.
- Approved -> Fulfilled.

A rejection and fulfillment require a resolution note. Only the requester can cancel their own pending request. One open request per user and institution is allowed at a time.

An approved erasure request is **not** an automatic deletion command. An institution administrator must assess legal obligations, academic-record integrity, financial-record retention, document holds and any other applicable requirements before resolving it.

## Retention policies

Institution administrators can configure optional retention periods for:
- Academic records (1-100 years).
- Financial records (1-100 years).
- Documents (1-100 years).
- Inactive accounts (1-36,500 days).

Blank values mean the institution has not configured that period. EduNation does not run scheduled or automatic deletion from these values. Institutions must determine lawful periods with qualified advice for the jurisdictions in which they operate. Notes can record the policy rationale and legal basis.

## Security controls

- All records include an InstitutionId and are covered by EF Core tenant filters.
- SQL Server Row-Level Security has filter and block predicates on both privacy tables.
- The runtime SQL principal has SELECT/INSERT on privacy requests and UPDATE only on workflow columns; it cannot alter requester identity or request type.
- Retention policy changes are audited and limited to institution administrators.
- Export responses use `Cache-Control: no-store`.
- Sensitive request descriptions, resolution notes, policy notes, and student/teacher/guardian first and last names are redacted from audit snapshots.
- Institution membership stores an immutable account classification (Staff, Student, Teacher, or Guardian) separately from the mutable authorization role. Assigning a custom role cannot elevate a learner/guardian account.
- Granting Admin requires the acting member to be an existing Owner or an authorized SuperAdmin; learner, teacher and guardian account types cannot be promoted to Admin or Owner.
- Login requires MFA for SuperAdmin and for institutional memberships with any effective permission beyond the limited courses.read catalog permission, including custom roles.
- Refresh tokens are bound to the institution in which the session was created; cross-institution refresh is rejected. Legacy unscoped tokens cannot be upgraded into a sensitive membership without a fresh MFA login.

## API routes

| Method | Route | Access |
|---|---|---|
| GET | `/api/privacy/export` | Authenticated active institution member |
| POST | `/api/privacy/requests` | Authenticated active institution member |
| GET | `/api/privacy/requests` | Own requests |
| DELETE | `/api/privacy/requests/{id}` | Requester; pending only |
| GET | `/api/privacy/requests/institution` | Institution Owner/Admin |
| PUT | `/api/privacy/requests/{id}/review` | Institution Owner/Admin |
| GET | `/api/privacy/retention-policy` | Institution Owner/Admin |
| PUT | `/api/privacy/retention-policy` | Institution Owner/Admin |

## Operational limitation

These features provide technical workflows and controls; they do not by themselves certify legal compliance. Before a public launch, the product still needs jurisdiction-specific privacy terms, notices, lawful bases, processor agreements, data-subject procedures, breach response procedures, retention schedules and independent security/legal review.
