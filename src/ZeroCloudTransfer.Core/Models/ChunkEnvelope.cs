namespace ZeroCloudTransfer.Core.Models;

public sealed class ChunkEnvelope
{
    public int ChunkIndex { get; init; }
    public byte[] RawBytes { get; set; } = Array.Empty<byte>();
    public string ChunkHash { get; set; } = string.Empty;
    public bool IsEncrypted { get; set; }
    //
    public bool IsLastChunk { get; init; } // (why init??)the index of a a chunk will never change
}