## Project Structure

```
socket-programming/
├── SocketProgramming.sln
├── SocketShared/       # Shared library: Config, CryptoHelper, Logger, MessageHelper
├── ServerApp/          # TCP server (appsettings.example.json → copy to appsettings.json)
└── ClientApp/          # TCP client, console (appsettings.example.json → copy to appsettings.json)
```

---

## ▶️ How to Run the Project

### 1. Clone the Repository

```
git clone https://github.com/muarif2k1/socket-programming.git
cd socket-programming
```

---

### 2. Open in Visual Studio 2022

* Open the solution file (`SocketProgramming.sln`)

---

### 3. Configure `appsettings.json`

`appsettings.json` is gitignored (it holds your shared secret key), so it
won't exist yet after cloning. Each of `ServerApp` and `ClientApp` ships an
`appsettings.example.json` — copy it and fill in your own key:

Then edit both new `appsettings.json` files:

```json
{
  "IP": "127.0.0.1",
  "Port": 5000,
  "Key": "some-shared-secret"
}
```

Make sure `appsettings.json` in both projects has:

* **Build Action** → Content
* **Copy to Output Directory** → Copy if newer

---

### 4. Set Multiple Startup Projects

* Right-click Solution → Properties
* Select **Multiple startup projects**

  * `ServerApp` → Start
  * `ClientApp` → Start

---

### 5. Run the Application

* Press **F5**

---

### 6. Test Input

In the client console:

```
SetA-Two
```

Type `exit` (or press Ctrl+C on either app) to shut down cleanly.

---

### ✅ Expected Output

* Server sends timestamps at 1-second intervals
* Client displays responses in real-time

![Client and server console output](screenshots/output.png)

---

### ⚠️ Note

* Ensure Server starts before Client (handled automatically in multiple startup mode)
* Both apps must use the same IP, Port, and Key from config
* Messages are encrypted (AES-256-CBC, random IV per message) and authenticated
  (HMAC-SHA256) end-to-end between client and server
