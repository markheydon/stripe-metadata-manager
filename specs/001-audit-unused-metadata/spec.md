# Feature Specification: Account-Wide Metadata Usage Audit

**Feature Branch**: `001-audit-unused-metadata`

**Created**: 2026-07-31

**Status**: Draft

**Input**: User description: "The Stripe Dashboard already allows management of metadata on an object by object basis, but there appears to be a lack of an account wide metadata management feature. This app should be helpful in that. Initial use case will be to look for metadata across all objects in an account and detect where's it's probably not being used. So identify where less than 10% of objects of a specific type (e.g. customer, subscription, product, etc) has consistent use of a specific bit of 'key' metadata. Once identified, use will want the option to delete the existing metadata if it's determined it's not in use (which is probably why there's only some records got the metadata)."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Scan Account for Underused Metadata Keys (Priority: P1)

An account administrator wants to understand which metadata keys across their Stripe account are rarely applied, so they can identify abandoned experiments, legacy integrations, or inconsistent data practices without manually inspecting each object in the Dashboard.

The user connects to their Stripe account and initiates an account-wide metadata scan. The system examines all supported object types, counts how many objects of each type exist, and for each metadata key found on any object of that type, calculates the percentage of objects that carry that key. Keys appearing on fewer than 10% of objects of a given type are flagged as "probably not in use."

**Why this priority**: Discovery is the core value proposition. Without identifying underused metadata, no cleanup or governance action is possible. This story alone delivers actionable insight the Stripe Dashboard does not provide today.

**Independent Test**: Can be fully tested by running a scan against a test account with known metadata distributions and verifying that keys below the 10% threshold are correctly flagged while keys above the threshold are not.

**Acceptance Scenarios**:

1. **Given** a Stripe account with customers where only 5% carry the metadata key `legacy_id`, **When** the user runs an account-wide metadata scan, **Then** the results show `legacy_id` on the customer object type as flagged with 5% usage.
2. **Given** a Stripe account where 80% of products carry the metadata key `category`, **When** the user runs a scan, **Then** `category` on products is not flagged as underused.
3. **Given** a Stripe account with multiple object types (customers, subscriptions, products), **When** the user runs a scan, **Then** results are grouped by object type and metadata key with counts and usage percentages for each combination.
4. **Given** a scan is in progress, **When** the user views scan status, **Then** they see progress indication and can tell whether the scan is running, completed, or failed.

---

### User Story 2 - Review Findings Before Acting (Priority: P2)

After a scan completes, the user wants to review flagged metadata keys with enough detail to decide whether a key is truly abandoned (safe to remove) versus intentionally sparse (e.g., a key only relevant to a small segment of objects).

The user browses the scan results, filters to flagged items, and sees for each flagged key-and-object-type combination: total object count, count of objects with the key, usage percentage, and a sample of object identifiers that carry the key. The user can mark items for further review or proceed to cleanup.

**Why this priority**: Metadata deletion is destructive. Users must be able to validate findings before acting. Review transforms raw scan output into confident decisions.

**Independent Test**: Can be tested by presenting pre-computed scan results and verifying the user can filter, inspect details, and distinguish flagged from non-flagged entries without performing a delete.

**Acceptance Scenarios**:

1. **Given** completed scan results with both flagged and non-flagged keys, **When** the user filters to "underused only," **Then** only keys below the 10% threshold are shown.
2. **Given** a flagged metadata key on subscriptions, **When** the user opens its detail view, **Then** they see total subscription count, count with the key, percentage, and a list or sample of affected object identifiers.
3. **Given** scan results spanning many object types, **When** the user sorts or filters by object type, **Then** results update to show only the selected type.

---

### User Story 3 - Delete Underused Metadata Keys (Priority: P3)

Once the user confirms a metadata key is not in use, they want to remove that key from all objects of the relevant type that currently carry it, cleaning up account data without manually editing each object in the Dashboard.

The user selects one or more flagged key-and-object-type combinations and initiates deletion. The system shows a confirmation summarizing how many objects will be affected. Upon confirmation, the system removes the specified metadata key from each affected object and reports success and failure counts.

**Why this priority**: Cleanup is the natural follow-on to discovery but is intentionally secondary because it is destructive and requires user judgment from the review step.

**Independent Test**: Can be tested by selecting a flagged key, confirming deletion, and verifying the key is removed from all objects that previously carried it while objects without the key remain unchanged.

**Acceptance Scenarios**:

1. **Given** a flagged key `legacy_id` on 50 customers out of 1,000 total customers, **When** the user confirms deletion for that key on customers, **Then** the `legacy_id` key is removed from all 50 affected customers and a summary reports 50 successful removals.
2. **Given** the user initiates deletion, **When** the confirmation step is shown, **Then** the user sees the object type, metadata key, and exact count of objects that will be modified before proceeding.
3. **Given** a deletion operation where some objects fail to update, **When** the operation completes, **Then** the user sees separate success and failure counts with enough detail to retry or investigate failures.
4. **Given** the user has not confirmed deletion, **When** they cancel at the confirmation step, **Then** no metadata is modified.

---

### Edge Cases

- What happens when an account has zero objects of a given type? That object type is omitted from results or shown with zero objects; no keys are flagged for it.
- What happens when a metadata key exists on only one object out of thousands? It is flagged as underused if the percentage falls below 10%.
- How does the system handle a metadata key with an empty value? The key is counted as present on the object (key presence determines usage, not value content).
- What happens when the same key name appears on multiple object types with different usage rates? Each object type is evaluated independently; `notes` at 5% on customers and 90% on subscriptions yields a flag only for customers.
- What happens when a scan or deletion encounters connectivity or authorization errors? The operation reports partial results or failures explicitly; no silent partial success is presented as full success.
- What happens when objects are created or modified while a scan or deletion is running? Results reflect a point-in-time snapshot; the user is informed that concurrent account changes may cause minor discrepancies.
- What happens when an account has a very large number of objects? The scan completes with progress feedback; the user is not left without status for long-running operations.
- What happens when the user lacks permission to modify metadata on some objects? Deletion reports which objects could not be updated and does not claim full success.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST allow a user to connect to a single Stripe account and initiate an account-wide metadata scan.
- **FR-002**: System MUST scan all Stripe object types that support metadata in the connected account (including at minimum: customers, subscriptions, products, prices, invoices, payment intents, charges, and refunds).
- **FR-003**: System MUST calculate, for each metadata key found on any object of a given type, the percentage of objects of that type that carry the key.
- **FR-004**: System MUST flag a metadata key on an object type as "probably not in use" when fewer than 10% of objects of that type carry the key.
- **FR-005**: System MUST present scan results grouped by object type and metadata key, showing total object count, count with key, and usage percentage.
- **FR-006**: System MUST allow users to filter scan results to show only flagged (underused) metadata keys.
- **FR-007**: System MUST show detail for a flagged key including affected object identifiers or a representative sample when the full list is impractical to display.
- **FR-008**: System MUST allow users to select one or more flagged key-and-object-type combinations for metadata deletion.
- **FR-009**: System MUST require explicit user confirmation before deleting metadata, showing object type, key name, and count of objects to be modified.
- **FR-010**: System MUST remove the specified metadata key from all objects of the selected type that currently carry the key, without modifying objects that do not have the key.
- **FR-011**: System MUST report deletion outcomes with success and failure counts; failures MUST include enough information for the user to investigate.
- **FR-012**: System MUST NOT store or display Stripe API credentials or secret keys in logs, error messages, or persistent UI state beyond the active session.
- **FR-013**: System MUST surface scan and deletion errors to the user with actionable messages rather than failing silently.
- **FR-014**: System MUST provide progress or status indication for long-running scan and deletion operations.

### Key Entities

- **Stripe Account**: The connected merchant account whose objects and metadata are scanned and modified. Identified by account context established at connection time.
- **Object Type**: A category of Stripe entity that supports metadata (e.g., customer, subscription, product). Each type has its own population count and metadata key usage statistics.
- **Metadata Key Finding**: A scan result for one key on one object type, including total objects, objects with key, usage percentage, and whether the finding is flagged as underused.
- **Affected Object**: An individual Stripe entity that currently carries a specific metadata key on a given object type; subject to deletion when the user confirms cleanup.
- **Deletion Job**: A user-initiated operation to remove a metadata key from all affected objects of a selected type, with outcome tracking per object.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Users can identify all metadata keys below the 10% usage threshold for a given object type in a single scan operation, without manually opening individual objects in the Stripe Dashboard.
- **SC-002**: Scan results accurately reflect usage percentages within the connected account (verified against a known test dataset with 100% match on flagged vs. non-flagged keys).
- **SC-003**: Users can complete the review-to-decision flow (scan, filter flagged keys, inspect details) in under 5 minutes for accounts with up to 10,000 objects per type.
- **SC-004**: Users can delete a flagged metadata key from all affected objects in one confirmed action, with a completion summary delivered within the same session.
- **SC-005**: 100% of deletion failures are reported to the user with identifiable object references; zero failures are silently ignored.
- **SC-006**: No Stripe secret credentials appear in user-visible output, logs, or error messages during normal operation.

## Assumptions

- Users are Stripe account administrators or operators with credentials sufficient to read all relevant object types and modify metadata on those objects.
- "Probably not in use" is defined by key presence rate, not value consistency; a key counts as used on an object if the key exists on that object's metadata, regardless of value.
- The 10% threshold is the default flagging criterion for the initial release; it applies uniformly across object types.
- Initial release targets a single connected Stripe account per session (not multi-account management).
- Object types included are those that support metadata in Stripe; types without metadata support are excluded automatically.
- Deletion removes the metadata key entirely from affected objects; it does not replace or update values.
- Users perform cleanup manually after review; there is no automatic deletion without explicit confirmation.
- Archived or deleted objects follow Stripe's visibility rules; only objects accessible to the connected credentials are scanned and modified.
