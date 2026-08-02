using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Infrastructure.Stripe;

public static class StripeObjectTypeRegistry
{
    public static IReadOnlyList<StripeObjectType> SupportedTypes { get; } = Enum.GetValues<StripeObjectType>();

    public static string GetDisplayName(StripeObjectType objectType) =>
        objectType switch
        {
            StripeObjectType.Customer => "Customer",
            StripeObjectType.Subscription => "Subscription",
            StripeObjectType.Product => "Product",
            StripeObjectType.Price => "Price",
            StripeObjectType.Invoice => "Invoice",
            StripeObjectType.PaymentIntent => "Payment Intent",
            StripeObjectType.Charge => "Charge",
            StripeObjectType.Refund => "Refund",
            _ => objectType.ToString()
        };
}
