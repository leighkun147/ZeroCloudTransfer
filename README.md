# ZeroCloudTransfer

[![.NET 10 Build & Test](https://github.com/leighkun147/ZeroCloudTransfer/actions/workflows/dotnet-ci.yml/badge.svg)](https://github.com/leighkun147/ZeroCloudTransfer/actions/workflows/dotnet-ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

A zero-cloud, peer-to-peer LAN file and clipboard transfer engine written in **C# (.NET 10)** for beaming files between laptops (CLI) and mobile phones (zero-install QR web bridge) over local Wi-Fi.

## Architecture Overview
- **`ZeroCloudTransfer.Core`:** Pure domain layer housing the State Machine (`TransferContext`), Chain of Responsibility chunk pipeline (`Validate -> Encrypt -> Hash -> Dispatch`), Template Method base classes, Factory, and Observer contracts.
- **`ZeroCloudTransfer.Infrastructure`:** UDP LAN discovery, binary TCP framing, embedded HTTP/QR mobile bridge, AES-GCM encryption, SHA-256 verification, and `.state` resumable disk storage.
- **`ZeroCloudTransfer.Cli`:** Composition Root (DI) and terminal UI powered by `Spectre.Console`.
- **`ZeroCloudTransfer.Core.Tests`:** Fast in-memory `xUnit` verification suite.
