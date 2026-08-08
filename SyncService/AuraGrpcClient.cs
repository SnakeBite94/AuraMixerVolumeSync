using System.Net.Http;
using Grpc.Core;
using Grpc.Net.Client;
using Auramixer;
using Auramixer.Actions;

namespace AuraMixerVolumeSync;

/// <summary>
/// gRPC client for communicating with Aura Mixer Open API
/// </summary>
public class AuraGrpcClient : IDisposable
{
    private readonly string _serverAddress;
    private readonly string _bearerToken;
    private GrpcChannel? _channel;
    private ChannelsService.ChannelsServiceClient? _channelsClient;
    private ActionsService.ActionsServiceClient? _actionsClient;
    private bool _disposed;

    public AuraGrpcClient(string bearerToken, string serverAddress = "http://127.0.0.1:51477")
    {
        _serverAddress = serverAddress;
        _bearerToken = bearerToken;

        if (string.IsNullOrWhiteSpace(_bearerToken))
        {
            throw new ArgumentException("Bearer token is required. Get it from Aura Mixer Settings → Integrations.", nameof(bearerToken));
        }
    }

    public async Task ConnectAsync()
    {
        await Task.Run(() =>
        {
            // Create HTTP/2 channel
            _channel = GrpcChannel.ForAddress(_serverAddress, new GrpcChannelOptions
            {
                // Important: Aura Mixer API requires HTTP/2
                HttpHandler = new SocketsHttpHandler
                {
                    EnableMultipleHttp2Connections = true
                }
            });

            // Create clients with bearer token auth
            _channelsClient = new ChannelsService.ChannelsServiceClient(_channel);
            _actionsClient = new ActionsService.ActionsServiceClient(_channel);
        });
    }

    public async Task SetChannelFaderAsync(string channelId, float volumeDb)
    {
        if (_channelsClient == null)
            throw new InvalidOperationException("Client not connected. Call ConnectAsync first.");

        var request = new ChannelDbRequest
        {
            ChannelId = channelId,
            Db = volumeDb
        };

        var headers = new Metadata
        {
            { "Authorization", $"Bearer {_bearerToken}" }
        };

        await _channelsClient.SetFaderAsync(request, headers);
    }

    /// <summary>
    /// Get all channels with their IDs and names from Aura Mixer
    /// </summary>
    public async Task<List<(string Id, string Name)>> GetChannelsAsync()
    {
        if (_actionsClient == null)
            throw new InvalidOperationException("Client not connected. Call ConnectAsync first.");

        var headers = new Metadata
        {
            { "Authorization", $"Bearer {_bearerToken}" }
        };

        var streamCall = _actionsClient.StreamState(new Google.Protobuf.WellKnownTypes.Empty(), headers);

        // Read first snapshot from stream
        if (await streamCall.ResponseStream.MoveNext())
        {
            var snapshot = streamCall.ResponseStream.Current;
            var channels = new List<(string Id, string Name)>();

            foreach (var entity in snapshot.Entities)
            {
                if (entity.Kind == "channel")
                {
                    channels.Add((entity.Id, entity.Name));
                }
            }

            return channels;
        }

        return new List<(string Id, string Name)>();
    }

    /// <summary>
    /// Converts Windows volume (0.0-1.0) to dB for Aura Mixer
    /// Windows uses linear scale, Aura uses dB scale
    /// </summary>
    public static float WindowsVolumeToDb(float windowsVolume)
    {
        if (windowsVolume <= 0.0f)
            return -80.0f; // Minimum dB (essentially muted)

        // Convert linear (0-1) to dB
        // Using 20 * log10(volume) formula
        // Range: -80 dB to +12 dB (Aura Mixer's typical range)
        var db = 20.0f * MathF.Log10(windowsVolume);

        // Clamp to Aura's range
        return Math.Clamp(db, -80.0f, 12.0f);
    }

    public void Dispose()
    {
        if (_disposed) return;

        _channel?.Dispose();
        _disposed = true;
    }
}
