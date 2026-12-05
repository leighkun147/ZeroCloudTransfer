# TICKET-02: Pure Domain Models (`ZeroCloudTransfer.Core/Models`)

## 1. Mission & Architectural Goal
**Mission:** Define the core domain data structures ("vocabulary") of `ZeroCloudTransfer` inside `src/ZeroCloudTransfer.Core/Models/` with **zero external dependencies** (no `System.IO`, no `System.Net.Sockets`, no UI libraries).

### Why We Built Models Before Interfaces, Sockets, or UI
In Clean Architecture and Domain-Driven Design (DDD), your inner ring (`ZeroCloudTransfer.Core`) must be completely independent of hardware, operating systems, and transport protocols:
1. **Shared Vocabulary:** The State Machine (`TransferContext`), the Chain of Responsibility pipeline (`ChunkValidationHandler` $\rightarrow$ `AesEncryptionHandler` $\rightarrow$ `Sha256ChecksumHandler` $\rightarrow$ `NetworkDispatchHandler`), and the Infrastructure channels (`TcpTransportChannel`, `HttpWebBridgeChannel`) all pass these exact objects to one another.
2. **Preventing Infrastructure Leakage:** If you start by writing TCP socket code, raw `byte[]` buffers, `BinaryReader` flags, and `Socket` state leak directly into your business logic. Defining pure C# domain models first forces the outer layers (`Infrastructure` and `Cli`) to translate network bytes into clean domain objects—never the other way around.
3. **100% In-Memory Testability:** Because these models have zero OS dependencies, `ZeroCloudTransfer.Core.Tests` can instantiate manifests, frames, and chunk envelopes in nanoseconds without opening a real Wi-Fi port or touching disk.

---

## 2. Deep Dive: `record` vs. `class` in C# (And Why We Used Both)

One of the most important C# design decisions in Ticket #2 is choosing **when to use `sealed record`** versus **when to use `sealed class`**.

| Feature | `sealed record` (`PeerInfo`, `TransferManifest`, `PacketFrame`) | `sealed class` (`ChunkEnvelope`) |
| :--- | :--- | :--- |
| **Primary Purpose** | Represents an **immutable snapshot of facts/data** (Value Object / DTO). | Represents a **living, mutable carrier object** whose state evolves step-by-step. |
| **Equality (`==` and `.Equals()`)** | **Value-based equality:** Two `PeerInfo` instances with the same `PeerId`, `Address`, and `TcpPort` are considered equal (`peerA == peerB` is `true`), even if they sit at different RAM addresses. | **Reference-based equality:** Two `ChunkEnvelope` instances are only equal if they point to the exact same object reference in memory. |
| **Mutability (`init` vs. `set`)** | **Immutable by default (`init`):** Once constructed, properties cannot be modified. To change one field, you create a new copy (`manifest with { ... }`). | **Selectively mutable (`init` + `set`):** Fixed metadata (`ChunkIndex`) uses `init`, while transformed fields (`RawBytes`, `ChunkHash`) use `set`. |
| **Thread Safety** | Inherently thread-safe—multiple async tasks can read a `TransferManifest` simultaneously without race conditions. | Designed for single-pipeline ownership as a chunk passes sequentially from one handler to the next. |
| **Heap / GC Impact** | Ideal for small/medium metadata snapshots created once per session or frame. | Prevents allocating 3–4 duplicate wrapper objects per 1 MB chunk during a multi-gigabyte file transfer. |

### What Does `sealed` Do?
Putting `sealed` on all of these types tells C#:
1. **Design Intent:** No developer can inherit from `PeerInfo` or `ChunkEnvelope` to sneak hidden state or side effects into a data structure.
2. **Runtime Performance:** The .NET JIT compiler can devirtualize method calls (`Equals`, `ToString`, `GetHashCode`) because it knows no subclass overrides them.

---

## 3. Detailed Breakdown of All 5 Domain Entities

### Entity 1: `FrameType.cs` (Wire Protocol Opcode Vocabulary)
```csharp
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
```
* **System Responsibility:** Acts as the strict protocol message discriminator on the wire. Every binary packet sent over TCP begins with a header containing this exact 1-byte code so the receiver immediately knows how to route the frame inside its State Machine (`HandleFrameAsync`).
* **Why `: byte` instead of default `enum`?**
  * In C#, a plain `enum` defaults to a 32-bit `int` (**4 bytes**).
  * Backing it with `: byte` shrinks it to **1 single byte** (`0–255`), matching byte offset `4` of our binary wire protocol header with zero wasted bandwidth and zero explicit `(byte)` casting bugs.
* **Why each member exists:**
  * `HandshakeReq (0x01)` & `HandshakeAck (0x02)`: Used in `AwaitingApprovalState` to exchange `TransferManifest` metadata and verify the 4-digit security PIN before transferring file bytes.
  * `ResumeBitmap (0x03)`: Carries the `bool[]` array of already-received chunks so an interrupted transfer skips completed chunks.
  * `ChunkData (0x04)` & `ChunkAck (0x05)`: Carries an encrypted 1 MB file chunk (`ChunkData`) and confirms its SHA-256 verification on the receiver (`ChunkAck`) inside `StreamingChunksState`.
  * `Complete (0x06)`: Signals all chunks arrived and triggers whole-file SHA-256 verification (`VerifyingChecksumState` $\rightarrow$ `CompletedState`).
  * `Abort (0xFF)`: Placed at the top of the byte range (`255`) as an unmistakable emergency stop signal (PIN rejected, user cancelled, or checksum mismatch) transitioning to `InterruptedState`.

---

### Entity 2: `PeerInfo.cs` (Discovered LAN Device Identity)
```csharp
using System.Net;

namespace ZeroCloudTransfer.Core.Models;

public sealed record PeerInfo(
    string PeerId,
    string DeviceName,
    IPAddress Address,
    int TcpPort,
    DateTime LastSeenUtc);
```
* **System Responsibility:** Represents a discoverable laptop or phone on the local Wi-Fi network. Produced by `UdpPeerDiscoveryService` and consumed by `DiscoveringPeerState`, `ITransportChannel.ConnectAsync`, and the CLI peer selection menu.
* **Why a `sealed record`?** Your UDP listener receives broadcast beacons from the same peer every ~1 second. Value equality ensures your peer list recognizes repeated beacons from the same device instead of showing duplicate entries.
* **Property-by-Property Justification:**
  * `string PeerId`: A unique session/instance UUID generated when a node starts. If a user runs two terminals on the same laptop or two laptops share the same default hostname, `PeerId` distinguishes them cleanly.
  * `string DeviceName`: Human-readable label (e.g., `leykun-ASUS-EXPERTBOOK` or `iPhone-14-Pro`) rendered in the `Spectre.Console` selection prompt so the user knows which device they are picking.
  * `IPAddress Address`: Uses .NET's strongly typed `System.Net.IPAddress` rather than a raw `string` so invalid IP formats cannot exist in the domain and socket binding requires zero string parsing.
  * `int TcpPort`: The ephemeral or configured TCP port where that peer's listener is waiting for incoming connections (separate from UDP discovery port `9091`).
  * `DateTime LastSeenUtc`: Always stored in **UTC** (never local timezone) so `DiscoveringPeerState` can evict stale peers that stopped broadcasting (e.g., went to sleep or left Wi-Fi) without timezone or daylight-saving bugs.

---

### Entity 3: `TransferManifest.cs` (The Immutable Session Contract)
```csharp
namespace ZeroCloudTransfer.Core.Models;

public sealed record TransferManifest(
    string TransferId,
    string FileName,
    long TotalSizeBytes,
    int ChunkSizeBytes,
    int TotalChunkCount,
    string ExpectedFileSha256);
```
* **System Responsibility:** The single source of truth describing *what* is being transferred. Created by `IPayloadSource.GetMetadata()`, sent during the handshake, persisted alongside `.netdrop.state` resume bitmaps, and passed to `ITransferObserver.OnTransferCompleted`.
* **Why a `sealed record`?** Once a transfer begins, its file size, chunk size, and expected hash must never change mid-stream; immutability guarantees both sender and receiver calculate identical byte offsets.
* **Property-by-Property Justification:**
  * `string TransferId`: Deterministic or unique transfer identifier used by `IChunkStorage` (`LoadResumeBitmapAsync(transferId)`) to match an interrupted `.state` resume file on disk to the exact transfer session.
  * `string FileName`: Sanitized target filename (e.g., `lecture_notes.zip` or `clipboard.txt`) used by the receiver to write the reconstructed output file.
  * `long TotalSizeBytes`: Uses 64-bit `long` (up to ~9 exabytes) instead of 32-bit `int` (which overflows at **2.14 GB**), enabling transfers of large ISOs, videos, and archives.
  * `int ChunkSizeBytes`: Uses 32-bit `int` (e.g., `1_048_576` for 1 MB) because C# `byte[]` lengths and `Stream.ReadAsync` buffers require `int` indexing.
  * `int TotalChunkCount`: Precomputed chunk count (`Math.Ceiling((double)TotalSizeBytes / ChunkSizeBytes)`), which determines the exact length of the `bool[]` resume bitmap and tells `StreamingChunksState` when to transition to `VerifyingChecksumState`.
  * `string ExpectedFileSha256`: Hex-encoded SHA-256 digest of the **entire unencrypted payload** computed before sending. Used in `VerifyingChecksumState` to guarantee end-to-end integrity even after reassembling thousands of chunks.

---

### Entity 4: `PacketFrame.cs` (The Wire-Level Transport Frame)
```csharp
namespace ZeroCloudTransfer.Core.Models;

public sealed record PacketFrame(
    FrameType Type,
    int ChunkIndex,
    byte[] Payload);
```
* **System Responsibility:** Represents one discrete framed message traveling across `ITransportChannel` (`SendFrameAsync` / `ReceiveFrameAsync`). Because TCP is a continuous stream of bytes (not message-oriented), `TransportChannelBase` reads a length-prefixed header and materializes a `PacketFrame` for the State Machine.
* **Why a `sealed record`?** A received frame is an immutable network event—states inspect `frame.Type`, `frame.ChunkIndex`, and `frame.Payload` without altering the incoming message.
* **Property-by-Property Justification:**
  * `FrameType Type`: Tells the active `ITransferState` what protocol event just occurred (`HandshakeAck`, `ChunkData`, `ChunkAck`, `Abort`, etc.).
  * `int ChunkIndex`: Identifies which chunk (`0` to `TotalChunkCount - 1`) this frame refers to (used on `ChunkData` and `ChunkAck`; set to `-1` or `0` for control frames like `HandshakeReq` or `Complete`).
  * `byte[] Payload`: The serialized body bytes of the frame (UTF-8 JSON manifest during handshake, bitmap bytes during resume sync, or encrypted chunk bytes during data streaming).

---

### Entity 5: `ChunkEnvelope.cs` (The Chain of Responsibility Pipeline Carrier)
```csharp
namespace ZeroCloudTransfer.Core.Models;

public sealed class ChunkEnvelope
{
    public int ChunkIndex { get; init; }
    public byte[] RawBytes { get; set; } = Array.Empty<byte>();
    public string ChunkHash { get; set; } = string.Empty;
    public bool IsEncrypted { get; set; }
    public bool IsLastChunk { get; init; }
}
```
* **System Responsibility:** Carries a single chunk of data through the **Chain of Responsibility** processing pipeline (`ChunkValidationHandler` $\rightarrow$ `AesEncryptionHandler` $\rightarrow$ `Sha256ChecksumHandler` $\rightarrow$ `NetworkDispatchHandler`).
* **Why a `sealed class` instead of a `record`?**
  * Each handler in the pipeline enriches or transforms the chunk in place:
    1. `ChunkValidationHandler` checks that `RawBytes` is non-empty and within `ChunkSizeBytes`.
    2. `AesEncryptionHandler` encrypts `RawBytes` with AES-GCM, overwrites `RawBytes` with the ciphertext, and flips `IsEncrypted = true`.
    3. `Sha256ChecksumHandler` hashes the resulting `RawBytes` and stores the digest in `ChunkHash`.
    4. `NetworkDispatchHandler` wraps `RawBytes` into a `PacketFrame(FrameType.ChunkData, ChunkIndex, RawBytes)` and dispatches it over `ITransportChannel`.
  * Mutating one `ChunkEnvelope` instance in place eliminates redundant object allocations across thousands of chunks.
* **Property-by-Property Justification:**
  * `int ChunkIndex { get; init; }`: `init`-only so no pipeline handler can accidentally corrupt a chunk's sequence position.
  * `byte[] RawBytes { get; set; }`: Initialized to `Array.Empty<byte>()` (avoiding `null` warnings under `<Nullable>enable</Nullable>` without allocating a new empty array) and mutable via `set` so encryption/decryption handlers can swap plaintext $\leftrightarrow$ ciphertext.
  * `string ChunkHash { get; set; }`: Populated by `Sha256ChecksumHandler` so per-chunk integrity can be verified immediately upon arrival rather than waiting until the end of a 10 GB file.
  * `bool IsEncrypted { get; set; }`: Explicit state flag preventing double-encryption or accidental plaintext dispatch if the pipeline is misconfigured.
  * `bool IsLastChunk { get; init; }`: `init`-only boolean marking the final chunk (which is almost always smaller than `ChunkSizeBytes`, e.g., 340 KB instead of 1 MB), letting validation and storage handlers handle partial tail chunks properly.

---

## 4. What We Delivered in Ticket #2
- Created `FrameType.cs`, `PeerInfo.cs`, `TransferManifest.cs`, `PacketFrame.cs`, and `ChunkEnvelope.cs` inside `src/ZeroCloudTransfer.Core/Models/`.
- Verified `dotnet build` passed with **0 warnings and 0 errors**.
- Committed and pushed to `main` (closing GitHub Issue `#1`).