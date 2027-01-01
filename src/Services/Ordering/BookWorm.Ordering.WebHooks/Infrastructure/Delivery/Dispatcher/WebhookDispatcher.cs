using System.Net.Mime;
using System.Text;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Signer;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;

internal sealed class WebhookDispatcher(
    IHttpClientFactory httpClientFactory,
    IWebhookSigner signer,
    IWebhookUrlValidator urlValidator,
    TimeProvider timeProvider
) : IWebhookDispatcher
{
    public const string HttpClientName = "WebhookDelivery";

    public async Task<WebhookDispatchResult> DispatchAsync(
        WebhookSubscription subscription,
        WebhookDelivery delivery,
        CancellationToken cancellationToken = default
    )
    {
        var urlValidation = await urlValidator.ValidateAsync(
            subscription.TargetUrl.Value,
            cancellationToken
        );

        if (!urlValidation.IsValid)
        {
            return new(false, Error: urlValidation.Error, IsRetryable: urlValidation.IsRetryable);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var timestamp = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
        var secrets = subscription.GetActiveSigningSecrets(utcNow);
        var signature = signer.Sign(
            delivery.EventId,
            timestamp,
            delivery.Payload,
            secrets,
            subscription.Id.ToString()
        );

        using var request = new HttpRequestMessage(HttpMethod.Post, subscription.TargetUrl.Value);
        request.Content = new StringContent(
            delivery.Payload,
            Encoding.UTF8,
            MediaTypeNames.Application.Json
        );
        request.Headers.TryAddWithoutValidation("webhook-id", delivery.EventId);
        request.Headers.TryAddWithoutValidation("webhook-timestamp", timestamp.ToString());
        request.Headers.TryAddWithoutValidation("webhook-signature", signature);
        request.Headers.TryAddWithoutValidation("x-bookworm-event", delivery.EventType);

        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken
            );
            var statusCode = (int)response.StatusCode;

            if (response.IsSuccessStatusCode)
            {
                return new(true, statusCode);
            }

            var isRetryable = WebhookDispatchResult.IsRetryableStatusCode(statusCode);
            var suffix = isRetryable ? string.Empty : " (non-retryable)";

            return new(
                false,
                statusCode,
                $"Partner endpoint returned HTTP {statusCode} ({response.ReasonPhrase}){suffix}.",
                isRetryable
            );
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (WebhookBlockedDestinationException ex)
        {
            return new(false, Error: ex.Message, IsRetryable: false);
        }
        catch (HttpRequestException ex)
            when (ex.InnerException is WebhookBlockedDestinationException blocked)
        {
            return new(false, Error: blocked.Message, IsRetryable: false);
        }
        catch (Exception ex)
        {
            return new(false, Error: ex.Message);
        }
    }
}
