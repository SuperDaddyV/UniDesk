using System.Buffers;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using UniDesk.Hardware.Contracts;

namespace UniDesk.HardwareService;

public sealed class HardwarePipeServer
{
    public const int AcceptLoopCount = 4;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly Lazy<PipeSecurity> DefaultPipeSecurity = new(CreateDefaultPipeSecurity);

    private readonly HardwareServiceRequestHandler _handler;
    private readonly string _pipeName;
    private readonly bool _useDefaultPipeSecurity;

    public HardwarePipeServer(HardwareServiceRequestHandler handler)
        : this(handler, HardwareIpcProtocol.PipeName, useDefaultPipeSecurity: false)
    {
    }

    internal HardwarePipeServer(
        HardwareServiceRequestHandler handler,
        string pipeName)
        : this(handler, pipeName, useDefaultPipeSecurity: true)
    {
    }

    private HardwarePipeServer(
        HardwareServiceRequestHandler handler,
        string pipeName,
        bool useDefaultPipeSecurity)
    {
        _handler = handler;
        _pipeName = pipeName;
        _useDefaultPipeSecurity = useDefaultPipeSecurity;
    }

    public Task RunAsync(CancellationToken cancellationToken) => Task.WhenAll(
        Enumerable.Range(0, AcceptLoopCount)
            .Select(_ => RunAcceptLoopAsync(cancellationToken)));

    private async Task RunAcceptLoopAsync(CancellationToken cancellationToken)
    {
        NamedPipeServerStream? server = null;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    server ??= CreateServer(_pipeName);
                    await server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
                    using var requestTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    requestTimeout.CancelAfter(TimeSpan.FromSeconds(2));
                    await HandleConnectionAsync(server, requestTimeout.Token).ConfigureAwait(false);
                    if (server.IsConnected)
                    {
                        server.Disconnect();
                    }
                }
                catch (InvalidDataException)
                {
                    ResetServer(ref server);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (OperationCanceledException)
                {
                    ResetServer(ref server);
                }
                catch (IOException) when (!cancellationToken.IsCancellationRequested)
                {
                    ResetServer(ref server);
                }
                catch (IOException)
                {
                    return;
                }
            }
        }
        finally
        {
            if (server != null)
            {
                await server.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private static void ResetServer(ref NamedPipeServerStream? server)
    {
        if (server == null)
        {
            return;
        }

        try
        {
            server.Dispose();
        }
        catch
        {
        }

        server = null;
    }

    private async Task HandleConnectionAsync(
        NamedPipeServerStream server,
        CancellationToken cancellationToken)
    {
        var request = await ReadRequestAsync(server, cancellationToken).ConfigureAwait(false);
        if (request == null)
        {
            return;
        }

        var response = _handler.Handle(request);
        var maxByteCount = Utf8NoBom.GetMaxByteCount(response.Length) + 1;
        var payload = ArrayPool<byte>.Shared.Rent(maxByteCount);
        try
        {
            var written = Utf8NoBom.GetBytes(response, 0, response.Length, payload, 0);
            payload[written++] = (byte)'\n';
            await server.WriteAsync(payload.AsMemory(0, written), cancellationToken).ConfigureAwait(false);
            await server.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(payload);
        }

        // Wait until the client reads the complete frame and closes its end of the pipe.
        // Calling Disconnect() before the client drains the kernel pipe buffer drops unread bytes.
        var eofProbe = new byte[1];
        while (server.IsConnected)
        {
            var read = await server.ReadAsync(eofProbe.AsMemory(), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }
        }
    }

    internal static async Task<string?> ReadRequestAsync(
        Stream stream,
        CancellationToken cancellationToken) =>
        await HardwareIpcProtocol.ReadUtf8LineAsync(
            stream,
            HardwareIpcProtocol.MaxRequestBytes,
            cancellationToken).ConfigureAwait(false);

    private NamedPipeServerStream CreateServer(string pipeName)
    {
        if (_useDefaultPipeSecurity)
        {
            return new NamedPipeServerStream(
                pipeName,
                PipeDirection.InOut,
                AcceptLoopCount,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.WriteThrough,
                4096,
                HardwareIpcProtocol.MaxResponseBytes);
        }

        return NamedPipeServerStreamAcl.Create(
            pipeName,
            PipeDirection.InOut,
            AcceptLoopCount,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.WriteThrough,
            4096,
            HardwareIpcProtocol.MaxResponseBytes,
            DefaultPipeSecurity.Value,
            HandleInheritability.None,
            (PipeAccessRights)0);
    }

    private static PipeSecurity CreateDefaultPipeSecurity()
    {
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
            PipeAccessRights.ReadWrite,
            AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));
        return security;
    }
}
