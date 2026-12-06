# Relay limits — design (small change)

## Why
A booth queue can mean a hundred phones joining at once and hundreds of taps a second, and the hosted relay is
public. The 8 gusts/s per-phone cap and the team-size gust threshold in the game already keep taps in check
(load test: 100 phones, ~500 taps/s, 0 lost). Three gaps remain:

1. Only GUST is rate-limited; join, team, predict and vote reach the game unthrottled.
2. Fan-out awaits each phone in turn, so one phone on bad Wi-Fi stalls every phone and the game's receive loop.
3. Nothing caps phones per room or rooms per relay.

## Goals / non-goals / anti-goals
- Goal: a script or a stuck phone can't flood the game or stall the crowd; a real booth crowd never notices.
- Non-goal: tap batching (needs a protocol change and a Unity rebuild), DDoS protection.
- Anti-goal: per-IP limits. At a booth every phone shares the venue Wi-Fi's one IP; a per-IP cap would lock the
  crowd out.

## Approaches
- A. Hard limits: low message caps, kick offenders, per-IP caps. Rejected: punishes eager tappers, and per-IP
  breaks the booth.
- **B. Compromise (picked by the user):** soft budgets that drop excess without kicking, bounded per-phone send
  queues, generous caps with a friendly "full" message.
- C. Coalesce taps in the relay (one "N gusts" message per phone per 100 ms). Rejected for now: protocol change and
  Unity rebuild for load the game already handles.

## Design (B)
- **Message budget:** at most 20 messages a second per phone, all types together; extra messages are dropped
  silently. The 8 gusts/s cap stays inside it.
- **Slow phones:** fan-out posts to each phone without waiting. Each connection holds at most 32 pending sends;
  beyond that, messages for that phone are dropped (the next state frame comes 250 ms later). A send stuck for 5 s
  aborts that connection, and its loop cleans up as on any disconnect.
- **Phones per room:** 300. Phone number 301 gets `{"t":"full"}` and is closed; the phone page says the booth is full
  and retries every 10 s instead of 1.5 s.
- **Rooms:** at most 100 rooms per relay. A phone asking for a new room past the cap gets `{"t":"full"}`. My call: a
  game socket may still create its room past the cap, so a booth screen is never locked out; rooms are not deleted
  when empty, because the dashboard and daily report read their counters.

## Checks
Integration tests for the message budget, the 300-phone cap and the room cap; a unit test that a phone that never
reads can't block `Post` and gets aborted after the timeout. Re-run `tools/load-test.mjs` with 100 phones: still 0
lost.
