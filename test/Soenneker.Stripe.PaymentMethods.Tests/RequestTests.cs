using System;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Stripe.PaymentMethods.Tests;

public sealed class RequestTests
{
    [Test]
    public async Task Multiple_types_reuse_one_client(CancellationToken cancellationToken)
    {
        using var client = new RecordingStripeClient();
        using var util = new StripePaymentMethodsUtil(client);
        var types = new System.Collections.Generic.List<Soenneker.Stripe.Enums.PaymentMethodTypes.StripePaymentMethodType>
        {
            Soenneker.Stripe.Enums.PaymentMethodTypes.StripePaymentMethodType.Card,
            Soenneker.Stripe.Enums.PaymentMethodTypes.StripePaymentMethodType.UsBankAccount
        };
        var results = await util.GetAllByUserIdAndTypes("customer", types, cancellationToken);
        if (results.Count != 2 || client.Requests != 2 || client.Lookups != 1)
            throw new InvalidOperationException("Expected both payment types from one client.");
    }
}
