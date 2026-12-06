# Relay limits Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Stop a script or a stuck phone from flooding the game or stalling the crowd, without a real booth crowd noticing.

**Architecture:** All changes live in the relay's `Conn`, `Phone` and `/ws` handler (`relay/Program.cs`), plus the phone page's reconnect delay. Fan-out stops awaiting each phone; budgets drop excess silently.

**Tech Stack:** ASP.NET Core (.NET 10) WebSockets, xUnit + `WebApplicationFactory`, vanilla JS.

**Spec:** `docs/superpowers/specs/2026-12-06-relay-limits-design.md`

## Global Constraints

- 20 messages/s per phone (all types), excess dropped silently, no kick; 8 gusts/s cap unchanged.
- 32 pending sends per connection; 5 s stuck send aborts the connection.
- 300 phones per room; 100 rooms per relay; a game socket may create its room past the room cap; rooms are never deleted.
- Over a cap the phone gets `{"t":"full"}` and the socket is closed.
- No per-IP limits. No new dependencies.

## Review Focus

- A phone that disconnects while sends are pending: the pending counter must not go negative or leak (covered by the `Post` unit test reaching steady state).
- A full room after someone leaves: the next phone must get in (covered in Task 2's test).
- Game reconnect into an existing room while at the room cap: must still work (existing room, no cap check).
- The phone page after `full`: must keep retrying (10 s), not stop.
- `Broadcast` from `RunGame` must not throw if a phone closes mid-loop (`ConcurrentDictionary` enumeration is safe).

---

### Task 1: Non-blocking fan-out with bounded per-phone queues

**Files:**
- Modify: `relay/Program.cs` (`Conn`, `Broadcast`, its three callers in `RunGame`)
- Modify: `relay/relay.csproj` (add `<InternalsVisibleTo Include="Updraft.Relay.Tests" />`)
- Test: `relay.Tests/UnitTest1.cs` (new class `ConnTests`)

**Interfaces:**
- Produces: `Conn(WebSocket ws, TimeSpan? sendTimeout = null)` (default 5 s); `public const int MaxPending = 32;` `public void Post(string msg)`; `static void Broadcast(Room room, string msg)` (no longer async).

- [ ] **Step 1: Write the failing test** `Post_never_waits_on_a_phone_that_stops_reading`: a fake `WebSocket` whose `SendAsync` waits until cancelled (counts calls, `Abort()` sets state Aborted). `new Conn(fake, TimeSpan.FromMilliseconds(200))`; 100 × `Post` completes in < 100 ms; within 2 s `fake.State == WebSocketState.Aborted`; `fake.SendCalls == 1`.
- [ ] **Step 2:** `dotnet test relay.Tests` → fails to compile (no `Post`).
- [ ] **Step 3:** Implement: `Send` uses a `CancellationTokenSource(sendTimeout)`; on `OperationCanceledException` call `ws.Abort()`. `Post` increments `_pending` (drop if > `MaxPending`) and fires `Send` with a continuation that decrements. `Broadcast` posts to each phone.
- [ ] **Step 4:** `dotnet test relay.Tests` → all green.

### Task 2: Phone message budget and caps

**Files:**
- Modify: `relay/Program.cs` (`Phone.AllowMessage()`, `/ws` handler, `RunPhone` loop head)
- Modify: `relay/wwwroot/index.html` (`case 'full'`, reconnect delay)
- Test: `relay.Tests/UnitTest1.cs`

**Interfaces:**
- Produces: `Phone.AllowMessage()` (20/s window, same shape as `AllowGust`); constants `MaxPhonesPerRoom = 300`, `MaxRooms = 100`.

- [ ] **Step 1: Write failing tests:**
  - `Phone_messages_beyond_twenty_a_second_are_dropped`: join, then 40 `team` messages inside 1 s → game receives exactly 19 `team` (join used 1 of 20), then nothing for 300 ms.
  - `Phone_past_the_room_cap_is_told_the_booth_is_full`: 300 phones connect (each gets `welcome`); phone 301 receives `{"t":"full"}` then Close; after one phone closes, a new phone gets `welcome`.
  - `New_rooms_past_the_relay_cap_are_refused_but_a_game_still_gets_in`: on its own `RelayFactory`, phones open new rooms until one receives `full` (must happen by attempt 100); then a game socket to a new room receives the replayed `host`-side nothing and its room shows in `/stats` as online.
- [ ] **Step 2:** `dotnet test relay.Tests` → the three new tests fail.
- [ ] **Step 3:** Implement: in `/ws`, phones may not create a room when `rooms.Count >= MaxRooms`, and may not join a room holding `MaxPhonesPerRoom` phones; both cases accept the socket, send `{"t":"full"}`, close. `RunPhone` skips any message when `!p.AllowMessage()`. Phone page: on `full` set `joinStatus` to "The booth is full — trying again in a moment" and use a 10 s reconnect delay instead of 1.5 s.
- [ ] **Step 4:** `dotnet test relay.Tests` → all green.

### Task 3: Prove it under load and document

**Files:**
- Modify: `README.md` (load-test section: one line on the new limits)

- [ ] **Step 1:** Run the relay locally and `node tools/load-test.mjs ws://localhost:5080 100 30` → 100/100 connected, 0 lost, spammer ≈ 8/s.
- [ ] **Step 2:** Add the limits line to the README; `graphify update .` if available.
- [ ] **Step 3:** Commit (only when the user asks).
