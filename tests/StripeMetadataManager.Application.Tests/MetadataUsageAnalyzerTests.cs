using StripeMetadataManager.Application.Services;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Tests;

public class MetadataUsageAnalyzerTests
{
    private readonly MetadataUsageAnalyzer _analyzer = new();

    [Fact]
    public void Flags_key_below_10_percent_threshold()
    {
        var snapshots = BuildCustomerSnapshots(total: 100, withKey: 5, key: "legacy_id");
        var findings = _analyzer.Analyze(snapshots, 10);

        var finding = findings.Single(f => f.Key == "legacy_id");
        Assert.True(finding.IsUnderused);
        Assert.Equal(5, finding.ObjectsWithKeyCount);
        Assert.Equal(5m, finding.UsagePercent);
    }

    [Fact]
    public void Does_not_flag_key_at_or_above_threshold()
    {
        var snapshots = BuildCustomerSnapshots(total: 100, withKey: 15, key: "category");
        var findings = _analyzer.Analyze(snapshots, 10);

        var finding = findings.Single(f => f.Key == "category");
        Assert.False(finding.IsUnderused);
        Assert.Equal(15m, finding.UsagePercent);
    }

    [Fact]
    public void Empty_metadata_value_counts_as_present()
    {
        var objects = new List<StripeObjectSnapshot>
        {
            new() { ObjectType = StripeObjectType.Customer, ObjectId = "cus_1", Metadata = new Dictionary<string, string> { { "empty_key", "" } } },
            new() { ObjectType = StripeObjectType.Customer, ObjectId = "cus_2", Metadata = new Dictionary<string, string>() }
        };

        var snapshots = new Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>>
        {
            [StripeObjectType.Customer] = objects
        };

        var findings = _analyzer.Analyze(snapshots, 10);
        var finding = findings.Single(f => f.Key == "empty_key");
        Assert.Equal(1, finding.ObjectsWithKeyCount);
    }

    [Fact]
    public void Zero_objects_yields_zero_percent_usage()
    {
        var snapshots = new Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>>
        {
            [StripeObjectType.Product] = []
        };

        var findings = _analyzer.Analyze(snapshots, 10);
        Assert.Empty(findings);
    }

    [Fact]
    public void Hundred_percent_usage_not_flagged()
    {
        var snapshots = BuildCustomerSnapshots(total: 10, withKey: 10, key: "full");
        var findings = _analyzer.Analyze(snapshots, 10);
        Assert.False(findings.Single(f => f.Key == "full").IsUnderused);
        Assert.Equal(100m, findings.Single(f => f.Key == "full").UsagePercent);
    }

    [Fact]
    public void Borderline_10_percent_not_underused()
    {
        var snapshots = BuildCustomerSnapshots(total: 100, withKey: 10, key: "border");
        var findings = _analyzer.Analyze(snapshots, 10);
        Assert.False(findings.Single(f => f.Key == "border").IsUnderused);
    }

    [Fact]
    public void Per_type_independence()
    {
        var customers = BuildCustomerSnapshots(total: 20, withKey: 1, key: "shared");
        var products = BuildProductSnapshots(total: 10, withKey: 9, key: "shared");
        var combined = new Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>>
        {
            [StripeObjectType.Customer] = customers[StripeObjectType.Customer],
            [StripeObjectType.Product] = products[StripeObjectType.Product]
        };

        var findings = _analyzer.Analyze(combined, 10);
        Assert.True(findings.Single(f => f.ObjectType == StripeObjectType.Customer && f.Key == "shared").IsUnderused);
        Assert.False(findings.Single(f => f.ObjectType == StripeObjectType.Product && f.Key == "shared").IsUnderused);
    }

    private static Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>> BuildCustomerSnapshots(int total, int withKey, string key)
    {
        var list = new List<StripeObjectSnapshot>();
        for (var i = 0; i < total; i++)
        {
            var metadata = i < withKey
                ? new Dictionary<string, string> { { key, "v" } }
                : new Dictionary<string, string>();
            list.Add(new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Customer,
                ObjectId = $"cus_{i}",
                Metadata = metadata
            });
        }

        return new Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>>
        {
            [StripeObjectType.Customer] = list
        };
    }

    private static Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>> BuildProductSnapshots(int total, int withKey, string key)
    {
        var list = new List<StripeObjectSnapshot>();
        for (var i = 0; i < total; i++)
        {
            var metadata = i < withKey
                ? new Dictionary<string, string> { { key, "v" } }
                : new Dictionary<string, string>();
            list.Add(new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Product,
                ObjectId = $"prod_{i}",
                Metadata = metadata
            });
        }

        return new Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>>
        {
            [StripeObjectType.Product] = list
        };
    }
}
