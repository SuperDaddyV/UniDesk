using System.Windows;

namespace UniDesk.Services;

public interface IClipboardMonitorService : IDisposable
{
    event Action? ClipboardHistoryChanged;
    void Start(Window window);
    void SetListeningEnabled(bool enabled) { }
    void Stop();
    Task<bool> TrySetTextAsync(string text);
}
