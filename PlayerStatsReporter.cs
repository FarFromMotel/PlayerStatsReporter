using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Modules.Timers;

using Microsoft.Extensions.Logging;

using CSTimer = CounterStrikeSharp.API.Modules.Timers.Timer;

namespace PlayerStatsReporter;

[MinimumApiVersion(80)]
public class PlayerStatsReporterPlugin : BasePlugin, IPluginConfig<PlayerStatsReporterConfig>
{
    public override string ModuleName => "PlayerStatsReporter";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "";
    public override string ModuleDescription => "Pushes a fixed JSON payload to backend periodically.";

    public PlayerStatsReporterConfig Config { get; set; } = new();

    private HttpClient? _http;
    private CSTimer? _timer;

    // чтобы не было параллельных пушей
    private readonly SemaphoreSlim _pushLock = new(1, 1);
    private long _lastPushUnixMs;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public void OnConfigParsed(PlayerStatsReporterConfig config)
    {
        Config = config;
    }

    public override void Load(bool hotReload)
    {
        Logger.LogInformation($"[{ModuleName}] EndpointUrl = {Config.EndpointUrl}");

        _http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(Math.Max(2, Config.HttpTimeoutSeconds))
        };

        if (!string.IsNullOrWhiteSpace(Config.ApiKey))
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Config.ApiKey);
        }

        _timer = AddTimer(
            30.0f,
            () => _ = PushFixedJsonAsync(),
            TimerFlags.REPEAT
        );

        _lastPushUnixMs = 0;

        Logger.LogInformation($"[{ModuleName}] Loaded. Push every 30s to {Config.EndpointUrl}");
    }

    public override void Unload(bool hotReload)
    {
        try { _timer?.Kill(); } catch {  }
        _http?.Dispose();
        _http = null;
    }

    private async Task PushFixedJsonAsync()
    {
        if (_http == null) return;
        if (string.IsNullOrWhiteSpace(Config.EndpointUrl)) return;

        if (!await _pushLock.WaitAsync(0)) return;

        try
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var minIntervalMs = Math.Max(1000, Config.MinPushIntervalMs);
            if (now - Interlocked.Read(ref _lastPushUnixMs) < minIntervalMs) return;
            Interlocked.Exchange(ref _lastPushUnixMs, now);

            var payload = new StatsSnapshot
            {
                ServerId = "cs2-1",
                Hostname = "New server by MyArena.ru",
                Map = "de_dust2",
                TimestampUtc = DateTimeOffset.UtcNow,
                Players = new List<PlayerStatsDto>
                {
                    new PlayerStatsDto
                    {
                        SteamId64 = "76561198799170541",
                        Name = "стив футджобс",
                        Kills = 27,
                        Deaths = 7,
                        Assists = 3,
                        KillsByWeapon = new Dictionary<string, int>() 
                    },
                    new PlayerStatsDto
                    {
                        SteamId64 = "76561198348760833",
                        Name = "Дядя Максим",
                        Kills = 1,
                        Deaths = 1,
                        Assists = 0,
                        KillsByWeapon = new Dictionary<string, int>() 
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload, JsonOpts);

            using var req = new HttpRequestMessage(HttpMethod.Post, Config.EndpointUrl)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            var resp = await _http.SendAsync(req);

            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync();
                Logger.LogWarning($"[{ModuleName}] Push failed: {(int)resp.StatusCode} {resp.ReasonPhrase}. Body: {body}");
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, $"[{ModuleName}] PushFixedJson error");
        }
        finally
        {
            _pushLock.Release();
        }
    }

    private class StatsSnapshot
    {
        public string ServerId { get; set; } = "cs2";
        public string Hostname { get; set; } = "";
        public string Map { get; set; } = "";
        public DateTimeOffset TimestampUtc { get; set; }
        public List<PlayerStatsDto> Players { get; set; } = new();
    }

    private class PlayerStatsDto
    {
        public string SteamId64 { get; set; } = "";
        public string Name { get; set; } = "";
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Assists { get; set; }
        public Dictionary<string, int> KillsByWeapon { get; set; } = new();
    }
}
