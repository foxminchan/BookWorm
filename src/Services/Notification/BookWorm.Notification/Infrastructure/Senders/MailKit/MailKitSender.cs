using BookWorm.Chassis.Logging;
using Microsoft.Extensions.Compliance.Redaction;
using Polly.Registry;

namespace BookWorm.Notification.Infrastructure.Senders.MailKit;

internal sealed class MailKitSender(
    MailKitClientFactory factory,
    ILogger<MailKitSender> logger,
    MailKitSettings settings,
    ResiliencePipelineProvider<string> provider,
    IRedactorProvider? redactorProvider = null
) : ISender
{
    public async Task SendAsync(
        MimeMessage mailMessage,
        CancellationToken cancellationToken = default
    )
    {
        if (mailMessage.From.Count == 0)
        {
            mailMessage.From.Add(new MailboxAddress(settings.Name, settings.From));
        }

        var request = new SmtpSendRequest(mailMessage);
        var pipeline = provider.GetPipeline(nameof(Notification));

        try
        {
            var result = await pipeline.ExecuteAsync(
                async ct =>
                {
                    await using var client = await factory.CreateClientAsync(ct);
                    var sendResult = (SmtpSendResult)await client.SendAsync(request, ct);
                    try
                    {
                        await client.DisconnectAsync(true, CancellationToken.None);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(
                            ex,
                            "Failed to cleanly disconnect SMTP client after email delivery"
                        );
                    }

                    return sendResult;
                },
                cancellationToken
            );

            var redactor = redactorProvider?.GetRedactor(DataTaxonomy.PIIData);
            var recipients = redactor is not null
                ? string.Join(
                    ", ",
                    result.AcceptedRecipients.Select(r => redactor.Redact(r.Address))
                )
                : $"{result.AcceptedRecipients.Count} recipient(s)";

            logger.LogInformation(
                "Email sent to {Recipients} with subject {Subject} (status {StatusCode}: {Response})",
                recipients,
                mailMessage.Subject,
                (int)result.StatusCode,
                result.ResponseText
            );
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new NotificationException(
                $"Failed to send email ({mailMessage.To.Mailboxes.Count()} recipient(s)) "
                    + $"with subject {mailMessage.Subject}",
                ex
            );
        }
    }
}
