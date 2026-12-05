namespace ZeroCloudTransfer.Core.Models;

public enum FrameType : byte
{
    HandshakeReq = 0x01,
    HandshakeAck = 0x02,
    ResumeBitmap = 0x03,
    ChunkData = 0x04,
    ChunkAck = 0x05,
    Complete = 0x06,
    Abort = 0xFF
}