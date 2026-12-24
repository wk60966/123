using System.IO;

namespace NovogodniyRabochiyStol.Helpers;

public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\NovogodniyRabochiyStol.SingleInstance";
    private const string ShowEventName = @"Local\NovogodniyRabochiyStol.ShowWindow";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private RegisteredWaitHandle? _registration;
    private bool _disposed;

    public bool TryAcquire()
    {
        try
        {
            _mutex = new Mutex(true, MutexName, out var createdNew);
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);

            if (!createdNew)
            {
                _showEvent.Set();
                _mutex.Dispose();
                _mutex = null;
                return false;
            }

            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or WaitHandleCannotBeOpenedException)
        {
            return true;
        }
    }

    public void ListenForActivation(Action onActivationRequested)
    {
        ArgumentNullException.ThrowIfNull(onActivationRequested);

        if (_showEvent == null || _registration != null)
        {
            return;
        }

        _registration = ThreadPool.RegisterWaitForSingleObject(
            _showEvent,
            (_, _) => onActivationRequested(),
            null,
            Timeout.Infinite,
            false);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _registration?.Unregister(null);
        _showEvent?.Dispose();

        if (_mutex != null)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }

            _mutex.Dispose();
        }
    }
}
