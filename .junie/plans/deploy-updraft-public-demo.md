---
sessionId: session-261201-222657-y3c2
---

# Requirements

### Overview & Goals
Make UPDRAFT usable as a public hackathon demo: judges can open the Unity WebGL build, phones can join the same relay over WebSockets, and staff can reach the dashboard with a protected booth-controls PIN.

### Scope
- Add a multi-stage .NET 10 Docker build and Docker context exclusions under `relay/`.
- Include the ignored Unity WebGL output in the image from a versioned GitHub Release ZIP; do not commit generated output to `main`.
- Add a Render deployment blueprint, with `PORT`, public origin, timezone, and `ADMIN_PIN` configured through deployment settings/secrets.
- Make relay daily boards use the configured `TZ`; document free-host ephemeral run storage and cold-start behavior.
- Promote the existing browser-play guidance to a top-of-README “Try it now” section with deployed `/play/`, phone-join, and `/dashboard` directions.
- Do not change gameplay rules or phone-page behavior.

# Technical Design

### Current Implementation
- `relay/Program.cs` is the .NET 10 minimal API entry point. It reads `PORT` and `PUBLIC_URL`, enables WebSockets, serves static files from `wwwroot`, creates the run store at `data/runs.jsonl`, and currently selects the daily board with `DateTime.Now` in `RunStore.Top`.
- `Updraft/Assets/Updraft/Editor/UpdraftSetup.cs` builds WebGL into `relay/wwwroot/play`; root `.gitignore` excludes that output and `relay/data/`.
- `README.md` already describes local WebGL testing, but its judge links use a placeholder relay host. There is no relay-specific .NET test project or configured Git remote in this checkout.

### Key Decisions
- **WebGL artifact:** publish a versioned ZIP to GitHub Releases and pin its public asset URL in a small tracked release-pointer file under `relay/`. The Docker build downloads and unpacks it into `wwwroot/play`, leaving generated output off `main` and avoiding a host-specific build-argument dependency.
- **Host:** use Render Free with a root `render.yaml` pointing to the Docker context in `relay/`. Its free service supports Docker and WebSockets and includes 750 instance-hours/month, but sleeps after 15 minutes without inbound traffic; waking takes about a minute. Koyeb offers one 512 MB / 0.1 vCPU free instance per organization and sleeps after one idle hour; Fly.io supports WebSockets but has no ongoing free tier for new deployments. [Render free services](https://render.com/docs/free) · [Koyeb instances](https://www.koyeb.com/docs/reference/instances) · [Fly.io pricing](https://fly.io/docs/about/pricing/).
- **Security and persistence:** keep `ADMIN_PIN` as an unsynced host secret, not a repository value. Do not configure a persistent disk on the free demo; explicitly disclose that Render’s filesystem, including `relay/data/runs.jsonl`, is ephemeral and run history can disappear on sleep/restart/redeploy.
- **Board date:** derive the relay board’s current day using the IANA timezone named by `TZ` (UTC fallback), rather than relying on an unspecified server-local timezone. Keep the existing run payload and game rules unchanged.

### Proposed Changes
- Add `relay/Dockerfile` with .NET 10 SDK restore/publish and ASP.NET runtime stages; download the pinned release ZIP during image build and place its files at the path already served by the relay. Add `relay/.dockerignore` to exclude local build output, run data, and generated `wwwroot/play/` content from the Docker context.
- Add root `render.yaml` for the free Docker web service and its runtime environment. Leave `ADMIN_PIN` and `PUBLIC_URL` as dashboard-supplied values; set `TZ` explicitly and use the host-assigned listening port.
- Update `RunStore.Top` in `relay/Program.cs` to compute the board date in the configured timezone, and add a `relay.Tests/` xUnit integration-test project using `Microsoft.AspNetCore.Mvc.Testing` for timezone/date behavior and the relay HTTP/WebSocket contracts. Add both projects to a root solution so Rider discovers the tests.
- Update the top of `README.md` with “Try it now” links based on the actual Render service URL, judge and phone instructions, dashboard location, release-asset update steps, host-secret setup, and ephemeral-storage/cold-start caveats. Retain local run instructions.

### Architecture Diagram
```mermaid
graph LR
  Unity[Unity WebGL build] --> Release[Versioned GitHub Release ZIP]
  Release --> Docker[Relay Docker image]
  Docker --> Render[Render free service]
  Judge[Judge browser] --> Render
  Phone[Phone browser] --> Render
  Render --> Store[Ephemeral runs.jsonl]
```

### Risks
- The GitHub Release pointer must be updated whenever a new WebGL build is published; the documented workflow must keep the asset ZIP layout compatible with `wwwroot/play/`.
- Render’s first request after idle may take about a minute, and local run data is lost when the free service sleeps or restarts. The README must set expectations rather than imply durable leaderboards.
- The final public hostname is assigned during deployment and is not available in this checkout; the README must clearly identify the one origin to replace/set after creating the Render service.

# Testing

### Validation Approach
- Build and test the relay and focused timezone behavior; build the Docker image with a valid release ZIP and verify the image contains the expected WebGL entry point and compressed assets under `wwwroot/play/`.
- Run the container with representative `PORT`, `PUBLIC_URL`, `TZ`, and `ADMIN_PIN` settings; verify `/play/`, `/dashboard`, `/qr`, and the WebSocket-based booth/phone path are reachable.
- Confirm board-day behavior for at least two timezone offsets around a UTC date boundary, including the UTC fallback.
- Check the Render blueprint structure and README setup instructions; do not claim a live public URL until Render has provisioned one.

# Delivery Steps

### ! Step 1: Containerize the relay and include the released WebGL build
The relay image builds from the `relay/` context and serves a pinned GitHub Release WebGL asset at `/play/` without tracking generated build output on `main`.

- Add `relay/Dockerfile` with .NET 10 SDK restore/publish and ASP.NET runtime stages.
- Add a tracked release-pointer file under `relay/`; download and unpack its versioned ZIP into `wwwroot/play/` during image build.
- Add `relay/.dockerignore` to exclude `bin/`, `obj/`, `data/`, and local `wwwroot/play/` output.
- Build the image with a sample/real release asset and verify the published static files are present.

### ✓ Step 2: Add Render deployment configuration and safe runtime settings
A Render Blueprint can build and run the Docker relay with its required public URL, listening port, timezone, and staff secret configured outside source control.

- Add root `render.yaml` pointing at `relay/Dockerfile` and the `relay/` Docker context, on the free web-service plan.
- Configure the runtime port and `TZ`; require `PUBLIC_URL` and `ADMIN_PIN` to be supplied in the Render dashboard, with the PIN treated as a secret.
- Leave persistent storage unconfigured for the free demo and document that local run history is ephemeral.
- Verify the blueprint fields and ensure no secret is committed.

### ✓ Step 3: Use the configured timezone for relay daily boards
`RunStore.Top` selects the day using the configured timezone rather than the container’s unspecified local timezone, with existing run/game contracts preserved.

- Update `RunStore.Top` in `relay/Program.cs` to resolve `TZ` as an IANA timezone and use UTC when unset.
- Add `relay.Tests/` with xUnit and `Microsoft.AspNetCore.Mvc.Testing`; test timezone boundaries and UTC fallback, phone identity stamping, gust rate limiting, run authorization/storage, admin PIN/commands/announcement sanitization/offline handling, QR PNG output, and room phone counts. Use an isolated temporary run-store path.
- Add the relay and test project to a root solution, build the relay, and run the new tests; confirm the Unity gameplay and phone-page behavior remain untouched.

### ! Step 4: Document the public demo workflow and validate judge-facing routes
The top of `README.md` tells judges how to open the deployed build, join from a phone, and find the dashboard, while explaining release updates and free-host limitations.

- Add a “Try it now” section with `/play/`, phone join instructions, and `/dashboard` links based on the Render service’s provisioned public origin.
- Document how to publish/update the GitHub Release ZIP and its tracked Docker-build pointer.
- Document Render setup for `PUBLIC_URL`, secret `ADMIN_PIN`, `TZ`, approximately one-minute idle wake-up, and ephemeral `/data/runs.jsonl` data.
- Run the container with representative environment values and verify `/play/`, `/dashboard`, `/qr`, and a WebSocket join path; avoid presenting an unprovisioned hostname as live.