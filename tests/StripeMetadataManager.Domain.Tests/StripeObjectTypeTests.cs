using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Domain.Tests;

public class StripeObjectTypeTests
{
    [Fact]
    public void Registry_includes_eight_metadata_supporting_types()
    {
        var types = Enum.GetValues<StripeObjectType>();
        Assert.Equal(8, types.Length);
        Assert.Contains(StripeObjectType.Customer, types);
        Assert.Contains(StripeObjectType.Refund, types);
    }
}
