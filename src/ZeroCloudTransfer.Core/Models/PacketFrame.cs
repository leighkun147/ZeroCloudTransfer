namespace ZeroCloudTransfer.Core.Models;

public sealed record PacketFrame(
    FrameType Type,
    int ChunkIndex,
    byte[] Payload);