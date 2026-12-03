using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace BugTrack.Services;

public class NotificationService : INotificationService
{
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    public Task NotifyAsync(string subject, string message, IDictionary<string, string>? context = null, CancellationToken cancellationToken = default)
    {
        var contextText = context == null || context.Count == 0
            ? string.Empty
            : " | " + string.Join(", ", context.Select(kv => $"{kv.Key}={kv.Value}"));

        _logger.LogInformation(
            "NOTIFICATION — {Subject}: {Message}{Context}",
            subject,
            message,
            contextText);

        return Task.CompletedTask;
    }
}
