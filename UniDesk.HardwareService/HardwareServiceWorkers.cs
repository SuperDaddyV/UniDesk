using UniDesk.Hardware.Contracts;

namespace UniDesk.HardwareService;

public sealed class HardwareSensorWorker : BackgroundService
{
    private readonly LibreHardwareSnapshotCollector _collector;
    private readonly HardwareSnapshotState _state;
    private readonly ILogger<HardwareSensorWorker> _logger;
    private readonly object _collectSync = new();

    public HardwareSensorWorker(
        LibreHardwareSnapshotCollector collector,
        HardwareSnapshotState state,
        ILogger<HardwareSensorWorker> logger)
    {
        _collector = collector;
        _state = state;
        _logger = logger;
        _state.RegisterOnDemandCollector(CollectSynchronized);
    }

    private HardwareServiceSnapshotResponse CollectSynchronized()
    {
        lock (_collectSync)
        {
            return _collector.Collect();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (!_state.HasActiveDemand(DateTimeOffset.UtcNow))
            {
                await _state.WaitForDemandAsync(stoppingToken).ConfigureAwait(false);
                continue;
            }

            try
            {
                _state.Update(CollectSynchronized());
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "Hardware sensor refresh failed: {ExceptionType} (0x{HResult:X8}).",
                    ex.GetType().Name,
                    ex.HResult);
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken).ConfigureAwait(false);
        }
    }

    public override void Dispose()
    {
        lock (_collectSync)
        {
            _collector.Dispose();
        }
        base.Dispose();
    }
}

public sealed class HardwarePipeWorker : BackgroundService
{
    private readonly HardwarePipeServer _server;
    private readonly ILogger<HardwarePipeWorker> _logger;

    public HardwarePipeWorker(
        HardwarePipeServer server,
        ILogger<HardwarePipeWorker> logger)
    {
        _server = server;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await _server.RunAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogCritical(
                "Hardware service pipe server stopped unexpectedly: {ExceptionType} (0x{HResult:X8}).",
                ex.GetType().Name,
                ex.HResult);
            throw;
        }
    }
}
