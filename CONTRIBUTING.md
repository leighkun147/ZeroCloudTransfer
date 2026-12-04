# Contributing to ZeroCloudTransfer

## Architectural Rules
1. **Dependency Inversion:** `ZeroCloudTransfer.Core` has zero external dependencies; all arrows point inward.
2. **Design Patterns:** Lifecycle transitions belong in `ITransferState`; chunk pipelines belong in `IChunkHandler`.
3. **Testability:** Core changes must pass in-memory `xUnit` tests in `ZeroCloudTransfer.Core.Tests`.

## Local Verification
```bash
dotnet restore && dotnet build --configuration Release && dotnet test
```
