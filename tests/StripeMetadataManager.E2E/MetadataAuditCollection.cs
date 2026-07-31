using Microsoft.Playwright;

namespace StripeMetadataManager.E2E;

[CollectionDefinition("MetadataAudit")]
public sealed class MetadataAuditCollection : ICollectionFixture<MetadataAuditSessionFixture>;
