namespace ZeroCloudTransfer.Core.Models;

public sealed record TransferManifest(
    string TransferId,
    string FileName,
    long TotalSizeBytes,
    int ChunkSizeBytes,
    int TotalChunkCount,
    string ExpectedFileSha256);