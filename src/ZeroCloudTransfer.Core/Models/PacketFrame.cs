namespace ZeroCloudTransfer.Core.Models;
//minimalist class as it should be 
//knows nothing about the files 
public sealed record PacketFrame( //only knows ...
    //what is the frame-type of this file  
    FrameType Type,
    //to which index chunk does it belong to ?
    int ChunkIndex,
    //and the actuall byte of the file (the raw byte)
    byte[] Payload);