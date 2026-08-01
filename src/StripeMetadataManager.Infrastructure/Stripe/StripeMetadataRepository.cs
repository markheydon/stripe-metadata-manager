using System.Runtime.CompilerServices;
using Stripe;
using StripeMetadataManager.Application.Dtos;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Infrastructure.Stripe;

public sealed class StripeMetadataRepository : IStripeMetadataRepository
{
    private readonly StripeClientFactory _clientFactory;
    private readonly ISessionCredentialStore _credentialStore;

    public StripeMetadataRepository(StripeClientFactory clientFactory, ISessionCredentialStore credentialStore)
    {
        _clientFactory = clientFactory;
        _credentialStore = credentialStore;
    }

    public async Task<StripeAccountContext> ValidateCredentialsAsync(CancellationToken cancellationToken = default)
    {
        var client = _clientFactory.CreateClient();
        var accountService = new AccountService(client);
        var apiKey = _credentialStore.GetApiKey() ?? "";

        try
        {
            var account = await accountService.GetSelfAsync(cancellationToken: cancellationToken);
            return new StripeAccountContext
            {
                AccountId = account.Id,
                LiveMode = apiKey.Contains("_live_", StringComparison.Ordinal),
                ConnectedAt = DateTime.UtcNow
            };
        }
        catch (StripeException)
        {
            var customerService = new CustomerService(client);
            var customers = await customerService.ListAsync(
                new CustomerListOptions { Limit = 1 },
                cancellationToken: cancellationToken);
            var sample = customers.Data.FirstOrDefault();

            return new StripeAccountContext
            {
                AccountId = sample?.Id ?? "validated",
                LiveMode = sample?.Livemode ?? false,
                ConnectedAt = DateTime.UtcNow
            };
        }
    }

    public async IAsyncEnumerable<StripeObjectSnapshot> ListObjectsAsync(
        StripeObjectType objectType,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var client = _clientFactory.CreateClient();

        switch (objectType)
        {
            case StripeObjectType.Customer:
                await foreach (var item in ListCustomersAsync(client, cancellationToken))
                    yield return item;
                break;
            case StripeObjectType.Subscription:
                await foreach (var item in ListSubscriptionsAsync(client, cancellationToken))
                    yield return item;
                break;
            case StripeObjectType.Product:
                await foreach (var item in ListProductsAsync(client, cancellationToken))
                    yield return item;
                break;
            case StripeObjectType.Price:
                await foreach (var item in ListPricesAsync(client, cancellationToken))
                    yield return item;
                break;
            case StripeObjectType.Invoice:
                await foreach (var item in ListInvoicesAsync(client, cancellationToken))
                    yield return item;
                break;
            case StripeObjectType.PaymentIntent:
                await foreach (var item in ListPaymentIntentsAsync(client, cancellationToken))
                    yield return item;
                break;
            case StripeObjectType.Charge:
                await foreach (var item in ListChargesAsync(client, cancellationToken))
                    yield return item;
                break;
            case StripeObjectType.Refund:
                await foreach (var item in ListRefundsAsync(client, cancellationToken))
                    yield return item;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(objectType), objectType, "Unsupported object type.");
        }
    }

    public async Task<StripeUpdateResult> UpdateMetadataRemoveKeyAsync(
        StripeObjectType objectType,
        string objectId,
        string metadataKey,
        CancellationToken cancellationToken = default)
    {
        var client = _clientFactory.CreateClient();
        var metadata = new Dictionary<string, string> { { metadataKey, "" } };

        try
        {
            switch (objectType)
            {
                case StripeObjectType.Customer:
                    await new CustomerService(client).UpdateAsync(objectId, new CustomerUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                case StripeObjectType.Subscription:
                    await new SubscriptionService(client).UpdateAsync(objectId, new SubscriptionUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                case StripeObjectType.Product:
                    await new ProductService(client).UpdateAsync(objectId, new ProductUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                case StripeObjectType.Price:
                    await new PriceService(client).UpdateAsync(objectId, new PriceUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                case StripeObjectType.Invoice:
                    await new InvoiceService(client).UpdateAsync(objectId, new InvoiceUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                case StripeObjectType.PaymentIntent:
                    await new PaymentIntentService(client).UpdateAsync(objectId, new PaymentIntentUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                case StripeObjectType.Charge:
                    await new ChargeService(client).UpdateAsync(objectId, new ChargeUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                case StripeObjectType.Refund:
                    await new RefundService(client).UpdateAsync(objectId, new RefundUpdateOptions { Metadata = metadata }, cancellationToken: cancellationToken);
                    break;
                default:
                    return new StripeUpdateResult { Succeeded = false, ErrorMessage = "Unsupported object type." };
            }

            return new StripeUpdateResult { Succeeded = true };
        }
        catch (StripeException ex)
        {
            return new StripeUpdateResult
            {
                Succeeded = false,
                ErrorMessage = SanitizeStripeError(ex.Message)
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListCustomersAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new CustomerService(client);
        await foreach (var customer in service.ListAutoPagingAsync(new CustomerListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Customer,
                ObjectId = customer.Id,
                Metadata = customer.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListSubscriptionsAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new SubscriptionService(client);
        await foreach (var subscription in service.ListAutoPagingAsync(new SubscriptionListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Subscription,
                ObjectId = subscription.Id,
                Metadata = subscription.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListProductsAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new ProductService(client);
        await foreach (var product in service.ListAutoPagingAsync(new ProductListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Product,
                ObjectId = product.Id,
                Metadata = product.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListPricesAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new PriceService(client);
        await foreach (var price in service.ListAutoPagingAsync(new PriceListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Price,
                ObjectId = price.Id,
                Metadata = price.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListInvoicesAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new InvoiceService(client);
        await foreach (var invoice in service.ListAutoPagingAsync(new InvoiceListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Invoice,
                ObjectId = invoice.Id,
                Metadata = invoice.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListPaymentIntentsAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new PaymentIntentService(client);
        await foreach (var paymentIntent in service.ListAutoPagingAsync(new PaymentIntentListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.PaymentIntent,
                ObjectId = paymentIntent.Id,
                Metadata = paymentIntent.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListChargesAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new ChargeService(client);
        await foreach (var charge in service.ListAutoPagingAsync(new ChargeListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Charge,
                ObjectId = charge.Id,
                Metadata = charge.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> ListRefundsAsync(StripeClient client, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var service = new RefundService(client);
        await foreach (var refund in service.ListAutoPagingAsync(new RefundListOptions(), null, cancellationToken))
        {
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Refund,
                ObjectId = refund.Id,
                Metadata = refund.Metadata ?? new Dictionary<string, string>()
            };
        }
    }

    private static string SanitizeStripeError(string message)
    {
        if (message.Contains("rk_", StringComparison.Ordinal) || message.Contains("sk_", StringComparison.Ordinal))
            return "Stripe API request failed.";

        return message;
    }
}
