namespace ZeroCloudTransfer.Core.Models;

public sealed record TransferManifest(
    string TransferId,
    string FileName,
    long TotalSizeBytes, //int overflows at around 2GB
    //using long will lets us transfer 10GB data clearly 
    int ChunkSizeBytes,
    int TotalChunkCount,
    string ExpectedFileSha256 //sent during the handshake before a single file chunk moves
    //this gives us an immutable source of truth
    );