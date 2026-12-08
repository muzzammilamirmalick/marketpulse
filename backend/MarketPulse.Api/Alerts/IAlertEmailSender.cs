namespace MarketPulse.Api.Alerts;

public interface IAlertEmailSender
{
    Task SendAsync(string toAddress, string subject, string body, CancellationToken cancellationToken = default);
}
