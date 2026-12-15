using System.Buffers;
using System.Text;
using System.Text.Json;

namespace UniDesk.Hardware.Contracts;

public enum HardwareServiceCommand
{
    GetSnapshot = 1,
    GetStatus = 2
}

public enum HardwareServiceAvailability
{
    Available,
    ServiceNotInstalled,
    ServiceStopped,
    ServiceUnavailable,
    DriverUnavailable,
    ProtocolMismatch,
    TimedOut,
    Error
}

public enum HardwareDeviceType
{
    Cpu,
    Motherboard,
    GpuNvidia,
    GpuAmd,
    GpuIntel,
    Other
}

public sealed record HardwareServiceRequest(
    int ProtocolVersion,
    HardwareServiceCommand Command);

public sealed record PawnIoStatus(bool IsInstalled, string? Version);

public sealed record HardwareProviderStatus(
    bool IsInitialized,
    bool IsElevated,
    string? LastError,
    DateTimeOffset? LastRefreshUtc,
    IReadOnlyList<string> HardwareNames);

public sealed record HardwareSensorDto(
    string DeviceId,
    string DeviceName,
    HardwareDeviceType DeviceType,
    string SensorName,
    string SensorType,
    double? Value);

public sealed record HardwareServiceSnapshotResponse(
    int ProtocolVersion,
    HardwareServiceAvailability Availability,
    string? Error,
    DateTimeOffset CapturedAtUtc,
    PawnIoStatus PawnIo,
    HardwareProviderStatus Provider,
    IReadOnlyList<HardwareSensorDto> Sensors,
    string? ServiceVersion = null);

public static class HardwareIpcProtocol
{
    public const int CurrentVersion = 1;
    public const string PipeName = "UniDesk.HardwareMetrics.v1";
    public const int MaxRequestBytes = 1024;
    public const int MaxResponseBytes = 256 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static string SerializeRequest(HardwareServiceRequest request) =>
        JsonSerializer.Serialize(request, JsonOptions);

    public static HardwareServiceRequest DeserializeRequest(string json)
    {
        ValidateLength(json, MaxRequestBytes, "request");
        HardwareServiceRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<HardwareServiceRequest>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The hardware service request is invalid.", ex);
        }

        if (request == null || !Enum.IsDefined(request.Command))
        {
            throw new InvalidDataException("The hardware service command is not supported.");
        }

        return request;
    }

    public static string SerializeResponse(HardwareServiceSnapshotResponse response)
    {
        var json = JsonSerializer.Serialize(response, JsonOptions);
        ValidateLength(json, MaxResponseBytes, "response");
        return json;
    }

    public static HardwareServiceSnapshotResponse DeserializeResponse(string json)
    {
        ValidateLength(json, MaxResponseBytes, "response");
        try
        {
            return JsonSerializer.Deserialize<HardwareServiceSnapshotResponse>(json, JsonOptions)
                ?? throw new InvalidDataException("The hardware service response is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The hardware service response is invalid.", ex);
        }
    }

    public static async Task<string?> ReadUtf8LineAsync(
        Stream stream,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);

        var chunkSize = Math.Clamp(maximumBytes, 256, 16 * 1024);
        var chunk = ArrayPool<byte>.Shared.Rent(chunkSize);
        var bufferCapacity = Math.Min(maximumBytes, 16 * 1024);
        var buffer = ArrayPool<byte>.Shared.Rent(bufferCapacity);
        var count = 0;

        try
        {
            while (true)
            {
                var readCount = Math.Min(chunk.Length, maximumBytes - count + 1);
                var read = await stream.ReadAsync(chunk.AsMemory(0, readCount), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    return count == 0 ? null : DecodeUtf8(buffer.AsSpan(0, count));
                }

                var span = chunk.AsSpan(0, read);
                var newlineIndex = span.IndexOf((byte)'\n');
                var copyLength = newlineIndex >= 0 ? newlineIndex : read;

                if (count + copyLength > maximumBytes)
                {
                    throw new InvalidDataException("The hardware service frame exceeds the size limit.");
                }

                if (count + copyLength > buffer.Length)
                {
                    var nextCapacity = Math.Min(maximumBytes, Math.Max(buffer.Length * 2, count + copyLength));
                    var nextBuffer = ArrayPool<byte>.Shared.Rent(nextCapacity);
                    buffer.AsSpan(0, count).CopyTo(nextBuffer);
                    ArrayPool<byte>.Shared.Return(buffer);
                    buffer = nextBuffer;
                }

                span[..copyLength].CopyTo(buffer.AsSpan(count));
                count += copyLength;

                if (newlineIndex >= 0)
                {
                    if (count > 0 && buffer[count - 1] == (byte)'\r')
                    {
                        count--;
                    }

                    return DecodeUtf8(buffer.AsSpan(0, count));
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(chunk);
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static string DecodeUtf8(ReadOnlySpan<byte> bytes)
    {
        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException("The hardware service frame is not valid UTF-8.", ex);
        }
    }

    private static void ValidateLength(string value, int maximumBytes, string kind)
    {
        if (Encoding.UTF8.GetByteCount(value) > maximumBytes)
        {
            throw new InvalidDataException($"The hardware service {kind} exceeds the size limit.");
        }
    }
}
