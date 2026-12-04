## Core Benefits
* **Full Wi-Fi Speed, Zero Internet Required:** Transfers files directly between devices on the same router at 50–100+ MB/s without consuming mobile data or waiting on slow cloud uploads.
* **No App Install Needed for Phones:** Android and iPhone users just scan a QR code with their normal camera to send or receive files through their mobile browser.
* **Private & Secure by Default:** Files never touch external servers; transfers are encrypted with AES-GCM and verified chunk-by-chunk with SHA-256.
* **Automatic Resume on Drop:** If Wi-Fi disconnects mid-transfer, restarting picks up at the exact interrupted byte instead of starting from zero.
* **Zero-Dependency Single Binary:** Runs as one standalone executable on Windows, Linux, or macOS without installing runtimes or extra libraries.

## How Simple It Is to Work

1. **Laptop $\leftrightarrow$ Laptop (2 Commands)**
   * **Receiver** types `receive` in their terminal (auto-announces presence on local Wi-Fi).
   * **Sender** types `send <file>`, picks the receiver from the detected list, confirms a 4-digit PIN, and the file streams directly.

2. **Laptop $\leftrightarrow$ Phone (1 Command + Camera Scan)**
   * **Laptop** runs `send <file> --web` (or `receive --web`), which starts a tiny local web page and prints a QR code in the terminal.
   * **Phone** scans the QR code and taps **Download** or **Upload** right in Safari/Chrome.