# 📡 Basic gRPC Service in C#

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![gRPC](https://img.shields.io/badge/gRPC-AspNetCore-0097A7?style=flat-square&logo=google&logoColor=white)
![CloudEvents](https://img.shields.io/badge/CloudEvents-1.0-FF6B35?style=flat-square)
![buf](https://img.shields.io/badge/buf-v2-0078D4?style=flat-square)
![License](https://img.shields.io/badge/license-MIT-brightgreen?style=flat-square)

A minimal **ASP.NET Core (.NET 10)** gRPC service exploring three communication
patterns — unary, bidirectional streaming, and server-side streaming — with every
response wrapped in a [CloudEvents v1.0](https://cloudevents.io/) envelope.

Protobuf code is generated with the **buf CLI** rather than Grpc.Tools, keeping
generation explicit and reproducible. The server speaks **HTTPS only**, locally and
in production.

---

## ✨ Features

- 🔁 **Unary RPC** — `Hello` returns a personalised greeting as a Cloud Event
- 💬 **Bidirectional streaming** — `Talk` drives a real-time chat backed by an [ELIZA](https://en.wikipedia.org/wiki/ELIZA) chatbot
- ⚡ **Server streaming** — `Background` fans out across N concurrent fake service calls and streams cumulative results back as each one completes
- 🏥 **gRPC Health Checking Protocol** — available in all environments
- 🔍 **gRPC Server Reflection** — enabled in `Development` only
- 🔐 **HTTPS only** — Kestrel is configured with a single TLS endpoint; plain HTTP is never served

---

## 🗂️ Project Structure

The service follows a **Vertical Slice Architecture**: every RPC is a self-contained
feature under `Features/`, the gRPC class is a thin transport adapter, and shared
building blocks live in `Common/`. Slice boundaries are enforced by architecture tests.

```
.
├── 📜 proto/                                # Protobuf source of truth (buf module)
│   ├── basic/service/v1/                    # Messages, enums, Cloud Event payloads
│   ├── basic/v1/                            # BasicService RPC definition
│   └── io/cloudevents/v1/                   # CloudEvents spec proto
├── src/
│   ├── BasicGrpc.Contracts/                 # Class library with the buf-generated C#
│   │   └── ⚙️  gen/                          # Generated — do not edit by hand
│   └── BasicGrpc.Service/                   # ASP.NET Core gRPC host
│       ├── 🔐 certs/                         # Local TLS certificates (git-ignored)
│       ├── Common/
│       │   ├── CloudEvents/                 # ICloudEventFactory (TimeProvider + IIdGenerator)
│       │   └── Grpc/                        # ExceptionInterceptor (exception → gRPC status)
│       ├── Features/
│       │   ├── Hello/                       # Unary greeting
│       │   ├── Talk/                        # Bidi streaming + ELIZA chatbot
│       │   └── Background/                  # Fan-out/fan-in, options, IExternalServiceClient
│       ├── Grpc/BasicServiceV1.cs           # Thin transport: delegates to feature handlers
│       ├── Properties/launchSettings.json   # dotnet run / IDE launch profile
│       ├── appsettings.json                 # Kestrel endpoint + Background limits
│       ├── appsettings.Development.json     # Local TLS certificate paths
│       └── Program.cs                       # Composition root & middleware pipeline
├── tests/
│   ├── BasicGrpc.Service.Tests/             # Unit tests per slice (fake time, fake clients)
│   ├── BasicGrpc.Service.IntegrationTests/  # Full gRPC pipeline via WebApplicationFactory
│   └── BasicGrpc.ArchitectureTests/         # Slice-boundary rules (NetArchTest)
├── BasicGrpc.slnx                           # Solution
├── Directory.Build.props                    # Shared build settings (warnings as errors, analyzers)
├── Directory.Packages.props                 # Central NuGet package versions
├── global.json                              # Opts dotnet test into Microsoft.Testing.Platform
├── buf.gen.yaml / buf.yaml                  # Buf generation & lint config
└── mise.toml                                # Tool versions & dev tasks (mise)
```

### 🧱 Adding a feature

1. Add the RPC and messages under `proto/` and run `mise run proto:gen`.
2. Create `src/BasicGrpc.Service/Features/<Name>/` with a `<Name>Handler` and an
   `Add<Name>Feature()` extension, then register it in `Program.cs`.
3. Override the RPC in `Grpc/BasicServiceV1.cs` as a one-line delegation to the handler.
4. Throw `ValidationException` for bad input; `ExceptionInterceptor` maps it to `InvalidArgument`.
5. Add unit tests in `tests/BasicGrpc.Service.Tests/Features/`. Features must not reference each other.

### ⚙️ Configuration

| Key | Default | Purpose |
|---|---|---|
| `Background:MaxProcesses` | `100` | Upper bound for `BackgroundRequest.processes`; larger requests fail with `InvalidArgument` |
| `Background:CallTimeout` | `00:00:05` | Per external call timeout; a timed-out call counts as an error |

Options are validated at startup, so the service refuses to start with invalid values.

---

## 🧰 Prerequisites

> 💡 **Using [mise](https://mise.jdx.dev)?** It installs every tool below at the
> pinned version — skip ahead to [⚡ Quick start with mise](#-quick-start-with-mise).

| Tool | Version | Check |
|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0+ | `dotnet --version` |
| [buf CLI](https://buf.build/docs/installation) | v2+ | `buf --version` |
| [mkcert](https://github.com/FiloSottile/mkcert) | any | Recommended for local TLS |
| [grpcurl](https://github.com/fullstorydev/grpcurl) | any | Optional, for manual testing |

---

## ⚡ Quick start with mise

`mise.toml` pins the toolchain (.NET 10, buf, mkcert, grpcurl) and defines tasks
for the whole workflow.

```bash
mise install        # install pinned tools
mise run setup      # generate TLS certs (mkcert) + dotnet restore
mise run run        # buf generate (if protos changed) + dotnet run
```

| Task | Description |
|---|---|
| `setup` | Generate local certs and restore NuGet packages |
| `certs` | `mkcert -install` and write `src/BasicGrpc.Service/certs/local.crt` / `src/BasicGrpc.Service/certs/local.key` |
| `proto:gen` | `buf generate` — skipped when protos and buf config are unchanged |
| `proto:lint` | `buf lint` |
| `proto:format` | `buf format -w` |
| `proto:breaking` | `buf breaking --against '.git#branch=main'` |
| `restore` / `build` / `run` / `watch` / `test` | The usual `dotnet` commands (`build`, `run` and `test` generate protos first) |
| `publish` | Release build into `./publish` |
| `clean` | `dotnet clean` and remove `bin/`, `obj/`, `publish/` |
| `grpc:list` / `grpc:health` | List services / check health via grpcurl |
| `grpc:hello [name]` | Call `Hello` (default `World`) |
| `grpc:background [processes]` | Call `Background` (default `5`) |

Run `mise tasks` to list them all. The `grpc:*` tasks expect the server to be
running and the mkcert CA to be trusted (they don't pass `-insecure`).

The manual steps below do the same thing without mise.

---

## 🚀 Getting Started

### 1️⃣ Clone the repository

```bash
git clone https://github.com/carvue/basic-grpc-service-csharp.git
cd basic-grpc-service-csharp
```

---

### 2️⃣ 🔐 Generate TLS certificates

The server expects a certificate at `src/BasicGrpc.Service/certs/local.crt` and a private key at
`src/BasicGrpc.Service/certs/local.key`. Both files are git-ignored — generate them once locally.

#### 🏆 Option A — mkcert (recommended)

mkcert installs a root CA into your system and browser trust stores, so you get
zero SSL warnings and no need for `-insecure` flags anywhere.

**Install mkcert**

<details>
<summary>🍎 macOS</summary>

```bash
brew install mkcert
brew install nss   # only needed if you use Firefox
```

</details>

<details>
<summary>🐧 Linux</summary>

```bash
# Debian / Ubuntu
sudo apt install libnss3-tools
curl -sSL https://github.com/FiloSottile/mkcert/releases/latest/download/mkcert-v*-linux-amd64 \
     -o /usr/local/bin/mkcert && chmod +x /usr/local/bin/mkcert

# Arch
sudo pacman -S mkcert

# Fedora / RHEL
sudo dnf install mkcert
```

</details>

<details>
<summary>🪟 Windows</summary>

```powershell
# winget
winget install FiloSottile.mkcert

# or Chocolatey
choco install mkcert

# or Scoop
scoop install mkcert
```

</details>

**Install the local CA and generate the certificate**

```bash
mkcert -install   # run once per machine
mkcert -cert-file src/BasicGrpc.Service/certs/local.crt -key-file src/BasicGrpc.Service/certs/local.key localhost 127.0.0.1 ::1
```

---

#### 🔧 Option B — OpenSSL (no extra tooling)

Generates a self-signed certificate. Clients will need to trust it manually or
connect with verification disabled (e.g. `grpcurl -insecure`).

<details>
<summary>🍎 macOS / 🐧 Linux</summary>

```bash
openssl req -x509 -newkey rsa:4096 -sha256 -days 365 -nodes \
  -keyout src/BasicGrpc.Service/certs/local.key \
  -out   src/BasicGrpc.Service/certs/local.crt \
  -subj  "/CN=localhost" \
  -addext "subjectAltName=DNS:localhost,IP:127.0.0.1,IP:::1"
```

</details>

<details>
<summary>🪟 Windows — OpenSSL (via winget / Chocolatey / Scoop)</summary>

```powershell
winget install ShiningLight.OpenSSL

openssl req -x509 -newkey rsa:4096 -sha256 -days 365 -nodes `
  -keyout src/BasicGrpc.Service/certs/local.key `
  -out   src/BasicGrpc.Service/certs/local.crt `
  -subj  "/CN=localhost" `
  -addext "subjectAltName=DNS:localhost,IP:127.0.0.1,IP:::1"
```

</details>

<details>
<summary>🪟 Windows — PowerShell (no OpenSSL)</summary>

```powershell
$cert = New-SelfSignedCertificate `
  -DnsName "localhost" `
  -CertStoreLocation "cert:\CurrentUser\My" `
  -NotAfter (Get-Date).AddYears(1)

Export-Certificate -Cert $cert -FilePath src\BasicGrpc.Service\certs\local.crt -Type CERT
```

> ⚠️ This exports a DER-encoded certificate without a separate private key file.
> Converting it to PEM requires additional steps — OpenSSL is strongly recommended
> on Windows when mkcert is not an option.

</details>

---

### 3️⃣ ⚙️ Generate protobuf code

The `src/BasicGrpc.Contracts/gen/` directory contains C# generated by the buf CLI. Re-run whenever you
change a `.proto` file.

**Install buf**

<details>
<summary>🍎 macOS / 🐧 Linux</summary>

```bash
brew install bufbuild/buf/buf
```

</details>

<details>
<summary>🪟 Windows</summary>

```powershell
winget install bufbuild.buf
```

</details>

<details>
<summary>📦 npm (cross-platform)</summary>

```bash
npm install -g @bufbuild/buf
```

</details>

**Run generation**

```bash
buf generate
```

This executes both plugins defined in `buf.gen.yaml`:

| Plugin | Version | Generates |
|---|---|---|
| `buf.build/protocolbuffers/csharp` | v34.0 | Message types (`gen/**/*.cs`) |
| `buf.build/grpc/csharp` | v1.78.1 | Service stubs (`gen/**/BasicGrpc.cs`) |

All files land in `src/BasicGrpc.Contracts/gen/` under the base namespace `BasicGrpcService`.

**Other useful buf commands**

```bash
buf lint                                      # lint against the STANDARD ruleset
buf breaking --against '.git#branch=main'     # detect breaking proto changes
```

---

### 4️⃣ 🏗️ Build & run

```bash
dotnet restore BasicGrpc.slnx                 # restore NuGet packages
dotnet build BasicGrpc.slnx                   # compile (warnings are errors)
dotnet test --solution BasicGrpc.slnx         # unit, integration & architecture tests
dotnet run --project src/BasicGrpc.Service    # start the server
```

The server starts at **`https://localhost:9443`** (HTTP/2 only).

> 💡 `dotnet run` automatically picks up `appsettings.Development.json` and the
> `Development` launch profile, so the local certificates and log levels are applied
> without any extra flags.

**IDE quick-start**

| IDE | Steps |
|---|---|
| 🪟 Visual Studio | Open `BasicGrpc.slnx` → press **▶ Run** |
| 🖥️ VS Code | Install [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit) → **Run and Debug** → select `BasicGrpc.Service` |
| 🖥️ Rider | Open `BasicGrpc.slnx` → press **▶ Run** |

---

## 📡 API Reference

All responses are wrapped in a [CloudEvents v1.0](https://cloudevents.io/) envelope
(`io.cloudevents.v1.CloudEvent`) carrying a packed protobuf payload.

### `basic.v1.BasicService`

| Method | Pattern | Request | Response |
|---|---|---|---|
| `Hello` | Unary | `HelloRequest` | `HelloResponse` |
| `Talk` | Bidirectional streaming | `TalkRequest` | `TalkResponse` |
| `Background` | Server streaming | `BackgroundRequest` | `BackgroundResponse` |

---

#### 👋 `Hello` — Unary

Returns a personalised greeting inside a Cloud Event.

```bash
grpcurl -insecure \
  -d '{"message": "World"}' \
  localhost:9443 basic.v1.BasicService/Hello
```

---

#### 🧠 `Talk` — Bidirectional Streaming

Real-time chat powered by the ELIZA chatbot (DOCTOR script). Every message sent
gets an immediate psychotherapist-style reply.

```bash
grpcurl -insecure \
  -d @ \
  localhost:9443 basic.v1.BasicService/Talk <<EOF
{"message": "I feel anxious"}
{"message": "My mother never listened to me"}
{"message": "goodbye"}
EOF
```

---

#### ⚡ `Background` — Server Streaming

Spawns `processes` concurrent fake service calls and streams a cumulative status
event as each one finishes — results arrive in **completion order**, not submission
order.

```bash
grpcurl -insecure \
  -d '{"processes": 5}' \
  localhost:9443 basic.v1.BasicService/Background
```

Each intermediate event carries state `PROCESS` with all responses collected so far.
The final event carries `COMPLETE` or `COMPLETE_WITH_ERROR`.

---

## 🏥 Health Checks & 🔍 Reflection

### Health checks

The [gRPC Health Checking Protocol](https://github.com/grpc/grpc/blob/master/doc/health-checking.md)
runs in **all environments** — ready for Kubernetes probes and load balancers out of
the box.

```bash
# Overall server health
grpcurl -insecure localhost:9443 grpc.health.v1.Health/Check

# BasicService-specific health
grpcurl -insecure \
  -d '{"service": "basic.v1.BasicService"}' \
  localhost:9443 grpc.health.v1.Health/Check
```

### Reflection

Server reflection is available in `Development` only, so your full schema is never
accidentally exposed in production.

```bash
grpcurl -insecure localhost:9443 list                           # all services
grpcurl -insecure localhost:9443 describe basic.v1.BasicService # service detail
```

---

## 🐳 Production Deployment

The server binds **HTTPS only**. Supply the production certificate via environment
variables — the standard .NET `__` separator maps directly to the config hierarchy,
no code changes needed.

```bash
Kestrel__Certificates__Default__Path=/run/secrets/service.crt
Kestrel__Certificates__Default__KeyPath=/run/secrets/service.key
```

**Docker**

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY publish/ .
ENTRYPOINT ["dotnet", "BasicGrpc.Service.dll"]
```

```bash
docker run \
  -e Kestrel__Certificates__Default__Path=/certs/service.crt \
  -e Kestrel__Certificates__Default__KeyPath=/certs/service.key \
  -v /host/certs:/certs:ro \
  -p 9443:9443 \
  basic-grpc-service-csharp
```

**☸️ Kubernetes liveness / readiness probes**

```yaml
livenessProbe:
  grpc:
    port: 9443
    service: ""
readinessProbe:
  grpc:
    port: 9443
    service: "basic.v1.BasicService"
```

---

## 📄 License

[MIT](LICENSE) © Carsten Vuellings
