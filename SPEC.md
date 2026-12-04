# NetDrop — System & Object-Oriented Architecture (`ARCHITECTURE.md`)

## 1. System Overview & End Goal
**NetDrop** is a zero-cloud, peer-to-peer local network transfer engine written in **C# (.NET 10)** and distributed as a self-contained single-file native executable (`netdrop` on Linux/macOS, `netdrop.exe` on Windows).

It enables high-speed, encrypted, resumable transfers across:
1. **Laptop $\leftrightarrow$ Laptop (Native CLI Mode):** Automatic LAN peer discovery via UDP broadcast + direct binary chunk streaming over raw TCP sockets.
2. **Laptop $\leftrightarrow$ Mobile Phone (Zero-Install Web Bridge Mode):** Embedded local HTTP server + terminal QR code so any Android/iOS browser can send or receive files over local Wi-Fi without installing an app.

### Architectural Priorities
* **80%+ Pure OOP & Design Patterns:** Every core subsystem is driven by explicit interfaces, abstract base classes, State Machines, Chain of Responsibility, Strategy, Factory Method, and Observer patterns.
* **Strict Dependency Inversion (DIP):** Core domain logic and chunk pipelines have zero direct dependencies on `System.Net.Sockets`, `System.IO`, or `Spectre.Console`.
* **Deterministic Resume & Integrity:** Every 1 MB chunk is hashed with SHA-256 and tracked via a persistent `.netdrop.state` bitmap so interrupted transfers resume at the exact byte offset.

---

## 2. Solution & Project Folder Structure

```text
NetDrop/
├── NetDrop.sln
├── docs/
│   ├── ARCHITECTURE.md
│   └── uml/
│       └── class_diagram.mmd
├── src/
│   ├── NetDrop.Core/                  # Zero external dependencies (Pure Domain & Patterns)
│   │   ├── Interfaces/
│   │   │   ├── ITransferState.cs
│   │   │   ├── IChunkHandler.cs
│   │   │   ├── ITransportChannel.cs
│   │   │   ├── IPeerDiscoveryService.cs
│   │   │   ├── IChunkStorage.cs
│   │   │   ├── ITransferObserver.cs
│   │   │   └── IPayloadSource.cs
│   │   ├── Abstractions/
│   │   │   ├── TransferStateBase.cs
│   │   │   ├── ChunkHandlerBase.cs
│   │   │   └── TransportChannelBase.cs
│   │   ├── Models/
│   │   │   ├── PeerInfo.cs
│   │   │   ├── TransferManifest.cs
│   │   │   ├── ChunkEnvelope.cs
│   │   │   ├── PacketFrame.cs
│   │   │   └── FrameType.cs
│   │   ├── StateMachine/
│   │   │   ├── TransferContext.cs
│   │   │   ├── DiscoveringPeerState.cs
│   │   │   ├── AwaitingApprovalState.cs
│   │   │   ├── StreamingChunksState.cs
│   │   │   ├── VerifyingChecksumState.cs
│   │   │   ├── CompletedState.cs
│   │   │   └── InterruptedState.cs
│   │   ├── Pipeline/
│   │   │   ├── ChunkValidationHandler.cs
│   │   │   ├── AesEncryptionHandler.cs
│   │   │   ├── Sha256ChecksumHandler.cs
│   │   │   └── NetworkDispatchHandler.cs
│   │   └── Factories/
│   │       └── PayloadSourceFactory.cs
│   │
│   ├── NetDrop.Infrastructure/        # Concrete I/O, Sockets, Crypto, Web Bridge
│   │   ├── Transport/
│   │   │   ├── TcpTransportChannel.cs
│   │   │   └── HttpWebBridgeChannel.cs
│   │   ├── Discovery/
│   │   │   └── UdpPeerDiscoveryService.cs
│   │   ├── Storage/
│   │   │   └── ResumableDiskChunkStorage.cs
│   │   └── Sources/
│   │       ├── FilePayloadSource.cs
│   │       ├── DirectoryArchivePayloadSource.cs
│   │       └── ClipboardTextPayloadSource.cs
│   │
│   └── NetDrop.Cli/                   # Composition Root (DI), CLI Commands, TUI
│       ├── Program.cs
│       ├── Commands/
│       │   ├── SendCommand.cs
│       │   ├── ReceiveCommand.cs
│       │   └── BeamClipCommand.cs
│       └── Observers/
│           └── SpectreConsoleProgressObserver.cs
│
└── tests/
    └── NetDrop.Core.Tests/            # Fast in-memory unit tests (No Wi-Fi needed)
        ├── Mocks/
        │   └── InMemoryMockChannel.cs
        ├── StateMachineTests.cs
        └── ChunkPipelineTests.cs