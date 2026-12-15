using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using OnlineMarket.Application.Services;

namespace OnlineMarket.Infrastructure.Services;

public class ExpoPushSender : IPushSender
{
    private const string ExpoPushUrl = "https://exp.host/--/api/v2/push/send";

    private readonly HttpClient _http;
    private readonly ILogger<ExpoPushSender> _logger;

    public ExpoPushSender(HttpClient http, ILogger<ExpoPushSender> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken ct = default)
    {
        if (messages.Count == 0) return;

        var payload = messages.Select(m => new ExpoPushMessage
        {
            To = m.Token,
            Title = m.Title,
            Body = m.Body,
            Sound = "default",
            Data = m.Data,
        }).ToArray();

        var response = await _http.PostAsJsonAsync(ExpoPushUrl, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            _logger.LogWarning("Expo push failed: {Status} {Body}", response.StatusCode, text);
        }
    }

    private sealed class ExpoPushMessage
    {
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("sound")]
        public string? Sound { get; set; }

        [JsonPropertyName("data")]
        public Dictionary<string, string>? Data { get; set; }
    }
}

public class NullPushSender : IPushSender
{
    private readonly ILogger<NullPushSender> _logger;
    public NullPushSender(ILogger<NullPushSender> logger) => _logger = logger;

    public Task SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken ct = default)
    {
        foreach (var m in messages)
            _logger.LogInformation("[DEV push] {Token}: {Title} — {Body}", m.Token, m.Title, m.Body);
        return Task.CompletedTask;
    }
}
