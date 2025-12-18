using CounterStrikeSharp.API.Core;

namespace PlayerStatsReporter;

public class PlayerStatsReporterConfig : IBasePluginConfig
{
    public int Version { get; set; } = 1;

    public string EndpointUrl { get; set; } = "http://api-2kwarm.fun/servers";
    public string ServerId { get; set; } = "cs2-1";
    public string ApiKey { get; set; } = "";
    public int PushIntervalSeconds { get; set; } = 5;
    public int MinPushIntervalMs { get; set; } = 1000;
    public int HttpTimeoutSeconds { get; set; } = 5;
}