using System.Net;

namespace ZeroCloudTransfer.Core.Models;

public sealed record PeerInfo(
    string PeerId,
    string DeviceName,
    IPAddress Address,
    int TcpPort,
    DateTime LastSeenUtc);