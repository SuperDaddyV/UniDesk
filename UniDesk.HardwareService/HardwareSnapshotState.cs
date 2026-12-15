using UniDesk.Hardware.Contracts;

namespace UniDesk.HardwareService;

public sealed class HardwareSnapshotState : IHardwareSnapshotSource
{
    public static readonly TimeSpan IdleSleepThreshold = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan StaleOnWakeThreshold = TimeSpan.FromSeconds(4);

    private readonly object _sync = new();
    private readonly SemaphoreSlim _wakeSignal = new(0, 1);
    private Func<HardwareServiceSnapshotResponse>? _onDemandCollector;
    private DateTimeOffset _lastDemandUtc = DateTimeOffset.UtcNow;
    private bool _isWaitingForDemand;
    private string? _cachedSnapshotJson;
    private string? _cachedStatusJson;

    private HardwareServiceSnapshotResponse _snapshot = new(
        HardwareIpcProtocol.CurrentVersion,
        HardwareServiceAvailability.ServiceUnavailable,
        "Hardware sensor sampling has not started.",
        DateTimeOffset.UtcNow,
        new PawnIoStatus(false, null),
        new HardwareProviderStatus(false, true, "Hardware sensor sampling has not started.", null, []),
        [],
        typeof(HardwareSnapshotState).Assembly.GetName().Version?.ToString(3));

    public void RegisterOnDemandCollector(Func<HardwareServiceSnapshotResponse> collector)
    {
        lock (_sync)
        {
            _onDemandCollector = collector;
        }
    }

    public bool HasActiveDemand(DateTimeOffset nowUtc)
    {
        lock (_sync)
        {
            return nowUtc - _lastDemandUtc <= IdleSleepThreshold;
        }
    }

    public Task WaitForDemandAsync(CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            if (DateTimeOffset.UtcNow - _lastDemandUtc <= IdleSleepThreshold)
            {
                return Task.CompletedTask;
            }

            _isWaitingForDemand = true;
        }

        return WaitForDemandCoreAsync(cancellationToken);
    }

    private async Task WaitForDemandCoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _wakeSignal.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            lock (_sync)
            {
                _isWaitingForDemand = false;
            }
        }
    }

    public HardwareServiceSnapshotResponse GetSnapshot()
    {
        Func<HardwareServiceSnapshotResponse>? collectorToRun = null;
        var nowUtc = DateTimeOffset.UtcNow;

        lock (_sync)
        {
            _lastDemandUtc = nowUtc;
            if (_isWaitingForDemand && _wakeSignal.CurrentCount == 0)
            {
                try { _wakeSignal.Release(); } catch (SemaphoreFullException) { }
            }

            if (_onDemandCollector != null &&
                (nowUtc - _snapshot.CapturedAtUtc > StaleOnWakeThreshold ||
                 _snapshot.Availability == HardwareServiceAvailability.ServiceUnavailable))
            {
                collectorToRun = _onDemandCollector;
            }
            else
            {
                return _snapshot;
            }
        }

        try
        {
            var fresh = collectorToRun();
            Update(fresh);
            return fresh;
        }
        catch
        {
            lock (_sync)
            {
                return _snapshot;
            }
        }
    }

    public string GetSerializedResponse(HardwareServiceCommand command)
    {
        var snapshot = GetSnapshot();
        lock (_sync)
        {
            if (ReferenceEquals(snapshot, _snapshot))
            {
                if (command == HardwareServiceCommand.GetStatus)
                {
                    return _cachedStatusJson ??= HardwareIpcProtocol.SerializeResponse(snapshot with { Sensors = [] });
                }

                return _cachedSnapshotJson ??= HardwareIpcProtocol.SerializeResponse(snapshot);
            }
        }

        return HardwareIpcProtocol.SerializeResponse(
            command == HardwareServiceCommand.GetStatus ? snapshot with { Sensors = [] } : snapshot);
    }

    public void Update(HardwareServiceSnapshotResponse snapshot)
    {
        lock (_sync)
        {
            _snapshot = snapshot;
            _cachedSnapshotJson = null;
            _cachedStatusJson = null;
        }
    }
}
