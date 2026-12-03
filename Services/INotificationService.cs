using System.Collections.Generic;

namespace BugTrack.Services;

public interface INotificationService
{
    Task NotifyAsync(string subject, string message, IDictionary<string, string>? context = null, CancellationToken cancellationToken = default);
}
