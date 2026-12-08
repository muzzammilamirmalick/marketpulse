namespace MarketPulse.Api.Demo;

public class DemoOptions
{
    public const string SectionName = "Demo";

    public bool Enabled { get; set; } = true;

    // The hour (UTC) when old demo visitors are cleared out each night.
    public int ResetHourUtc { get; set; } = 3;

    // Each visitor's watchlist starts with these sample tickers.
    // Set in code, not appsettings, because config binding adds to a list instead of replacing it.
    public static readonly string[] StarterTickers = ["ZPHR", "BLTX", "VXLA", "MRWD", "KRVO"];

    // How many recent alerts a new visitor starts with, so the alerts menu is not empty.
    public const int StarterAlerts = 6;
}
