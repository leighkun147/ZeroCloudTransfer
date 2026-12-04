# Ticket #1: Solution Architecture & Project Structure

## Overview
This solution consists of **1 `.sln` file** split into **4 distinct assemblies (`.dll`/`.exe`)** following Clean Architecture and the Dependency Inversion Principle (DIP):

* **2 Class Libraries** (`Core`, `Infrastructure`)
* **1 Console App / Executable** (`Cli`)
* **1 xUnit Test Runner** (`Core.Tests`)

---

## Dependency Diagram
```text
[ ZeroCloudTransfer.Cli ] ──────────┐
             │                      │
             ▼                      ▼
[ ZeroCloudTransfer.Infrastructure ] ──► [ ZeroCloudTransfer.Core ]
                                                    ▲
[ ZeroCloudTransfer.Core.Tests ] ───────────────────┘
```

---

## Project Breakdown

### 1. `ZeroCloudTransfer.Core` (`classlib`)
* **Role:** Contains the core business logic, domain interfaces, abstract classes, and state machines.
* **Execution:** Cannot run on its own.
* **Dependencies:** **None.** It is completely independent and references no other class libraries.

### 2. `ZeroCloudTransfer.Infrastructure` (`classlib`)
* **Role:** The outer layer that interacts directly with the operating system (file I/O, network, OS APIs).
* **Dependencies:** References `ZeroCloudTransfer.Core` to implement the interfaces defined in Core.

### 3. `ZeroCloudTransfer.Cli` (`console` / executable)
* **Role:** The application entry point (`Program.cs`) and composition root (wiring up dependencies).
* **Dependencies:** References both `ZeroCloudTransfer.Core` and `ZeroCloudTransfer.Infrastructure`.

### 4. `ZeroCloudTransfer.Core.Tests` (`xunit`)
* **Role:** Automated test suite that verifies the state machines and chunk pipeline logic in isolation.
* **Dependencies:** References `ZeroCloudTransfer.Core`.
# Ticket #1: Verification command 

`cat src/ZeroCloudTransfer.Infrastructure/ZeroCloudTransfer.Infrastructure.csproj
cat src/ZeroCloudTransfer.Cli/ZeroCloudTransfer.Cli.csproj
dotnet build`