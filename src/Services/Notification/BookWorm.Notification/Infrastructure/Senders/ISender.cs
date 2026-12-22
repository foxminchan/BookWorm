namespace BookWorm.Notification.Infrastructure.Senders;

public interface ISender
{
    /// <summary>
    ///     Sends the specified MIME email message asynchronously.
    /// </summary>
    /// <param name="mailMessage">The email message to send.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous send operation.</returns>
    Task SendAsync(MimeMessage mailMessage, CancellationToken cancellationToken = default);
}
