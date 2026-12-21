using PaymentMethodQuery = Soenneker.Stripe.OpenApiClient.V1.Payment_methods.Item.WithPaymentMethodItemRequestBuilder.WithPaymentMethodItemRequestBuilderGetQueryParameters;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions;
using Soenneker.Stripe.Client;
using Soenneker.Stripe.Client.Abstract;
using Soenneker.Stripe.OpenApiClient.Models;
using Soenneker.Stripe.OpenApiClient.V1.Payment_methods;
using Soenneker.Stripe.PaymentMethods.Abstract;

using Soenneker.Stripe.Enums.PaymentMethodTypes;

namespace Soenneker.Stripe.PaymentMethods;

public sealed class StripePaymentMethodsUtil(IStripeClientUtil client) : IStripePaymentMethodsUtil
{
    public async ValueTask<PaymentMethod> Create(PostPaymentMethodsXWwwFormUrlencodedRequest options, StripeRequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_methods.PostAsync(options, GetHeaders(requestOptions), cancellationToken) ?? throw new InvalidOperationException("Stripe returned an empty payment method.");
    }
    public async ValueTask<PaymentMethod> Update(string paymentMethodId, PostPaymentMethodsPaymentMethodXWwwFormUrlencodedRequest options, StripeRequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_methods[paymentMethodId].PostAsync(options, GetHeaders(requestOptions), cancellationToken) ?? throw new InvalidOperationException("Stripe returned an empty payment method.");
    }
    public async ValueTask Attach(string paymentMethodId, PostPaymentMethodsPaymentMethodAttachXWwwFormUrlencodedRequest options, StripeRequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        await api.V1.Payment_methods[paymentMethodId].Attach.PostAsync(options, GetHeaders(requestOptions), cancellationToken);
    }
    public async ValueTask Delete(string paymentMethodId, PostPaymentMethodsPaymentMethodDetachXWwwFormUrlencodedRequest? options = null, StripeRequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        await api.V1.Payment_methods[paymentMethodId].Detach.PostAsync(options ?? new(), GetHeaders(requestOptions), cancellationToken);
    }
    public async ValueTask<PaymentMethod?> Get(string paymentMethodId, PaymentMethodQuery? options = null, StripeRequestOptions? requestOptions = null, CancellationToken cancellationToken = default)
    {
        var api = await client.Get(cancellationToken);
        return await api.V1.Payment_methods[paymentMethodId].GetAsync(options is null && requestOptions is null
            ? null
            : ConfigureGet(options, requestOptions), cancellationToken);
    }

    private static Action<RequestConfiguration<PaymentMethodQuery>> ConfigureGet(PaymentMethodQuery? options, StripeRequestOptions? requestOptions) => config =>
    {
        if (options != null)
            config.QueryParameters = options;
        requestOptions?.Apply(config.Headers);
    };

    private async ValueTask<List<PaymentMethod>> List(string? customer, StripePaymentMethodType? type, CancellationToken cancellationToken,
        List<PaymentMethod>? result = null, bool firstOnly = false, Payment_methodsRequestBuilder? endpoint = null)
    {
        endpoint ??= (await client.Get(cancellationToken)).V1.Payment_methods;
        GetPaymentMethodsTypeParameter? filter = type == null ? null : Microsoft.Kiota.Abstractions.Helpers.EnumHelpers.GetEnumValue<GetPaymentMethodsTypeParameter>(type.Value);
        string? cursor = null;
        Action<RequestConfiguration<Payment_methodsRequestBuilder.Payment_methodsRequestBuilderGetQueryParameters>> configurePage = c =>
        {
            c.QueryParameters.Customer = customer;
            c.QueryParameters.Type = filter;
            c.QueryParameters.Limit = firstOnly ? 1 : 100;
            c.QueryParameters.StartingAfter = cursor;
        };

        do
        {
            var page = await endpoint.GetAsync(configurePage, cancellationToken);
            if (page?.Data is not { Count: > 0 }) break;
            if (result == null) result = page.Data;
            else result.AddRange(page.Data);
            cursor = !firstOnly && page.HasMore == true ? page.Data[^1].Id : null;
        } while (cursor != null);
        return result ?? [];
    }

    public async ValueTask<List<PaymentMethod>?> GetAll(CancellationToken cancellationToken = default) => await List(null, null, cancellationToken);
    public async ValueTask<List<PaymentMethod>?> GetAllByUserIdAndType(string userId, StripePaymentMethodType type, CancellationToken cancellationToken = default) =>
        await List(userId, type, cancellationToken);
    public async ValueTask<List<PaymentMethod>> GetAllByUserIdAndTypes(string userId, List<StripePaymentMethodType> types, CancellationToken cancellationToken = default)
    {
        if (types.Count == 0)
            return [];

        var endpoint = (await client.Get(cancellationToken)).V1.Payment_methods;
        List<PaymentMethod>? result = null;
        foreach (var type in types)
            result = await List(userId, type, cancellationToken, result, endpoint: endpoint);

        return result ?? [];
    }
    public async ValueTask<PaymentMethod?> GetFirstByUserIdAndType(string userId, StripePaymentMethodType type, CancellationToken cancellationToken = default) =>
        (await List(userId, type, cancellationToken, firstOnly: true)) is { Count: > 0 } methods ? methods[0] : null;

    private static Action<RequestConfiguration<DefaultQueryParameters>>? GetHeaders(StripeRequestOptions? options) =>
        options is null || (string.IsNullOrWhiteSpace(options.IdempotencyKey) && string.IsNullOrWhiteSpace(options.StripeAccount))
            ? null
            : ConfigureHeaders(options);

    private static Action<RequestConfiguration<DefaultQueryParameters>> ConfigureHeaders(StripeRequestOptions options) =>
        config => options.Apply(config.Headers);

    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
