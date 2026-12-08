namespace MarketPulse.Api.Alerts;

public class AlertOptions
{
    public const string SectionName = "Alerts";

    // Leave SmtpHost empty to turn email off. Alerts still show in the app.
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public string SmtpUser { get; set; } = "";
    public string SmtpPassword { get; set; } = "";
    public string FromAddress { get; set; } = "";

    // Only alert on signals this recent, so the first load of a year of data does not send a pile of old alerts.
    public int MaxSignalAgeDays { get; set; } = 3;

    public bool EmailEnabled => !string.IsNullOrWhiteSpace(SmtpHost) && !string.IsNullOrWhiteSpace(FromAddress);
}
