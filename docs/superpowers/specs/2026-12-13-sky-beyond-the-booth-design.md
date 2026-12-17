# The sky beyond the booth — design

**Why:** UPDRAFT already gives the line a game. The judges include Cloud9's events, partnerships and marketing
people: the next multiplier is reach past the 15 people in line, measured, and a link between the booth and the match
on stage. No live playtest is possible before the deadline, so everything here must be checkable by a judge alone.

**Chosen (by the user):** direction 2 "the sky is bigger than the booth", plus the Cloud9 wave from direction 1.
Rejected: a phone-side ROI pack (raffle, heatmap, languages) as the main bet: useful but doesn't change how the
project reads. Languages became an Air card.

## What was built

- **Online vs at the booth.** A phone whose IP is on the booth screen's network (same public IP, or both private /
  loopback) is *at the booth*; any other is *online*. X-Forwarded-For is spoofable, so it is used for metrics only.
  `/stats`, the dashboard KPI "Played online" and the day's report count both.
- **Watchers** (`/ws?role=watch`): read-only sockets that get every game broadcast plus each join and drop; never
  players, never counted. Capped at 50 per room.
- **Stream overlay** (`/overlay?room=`, `&bg=1` for a normal tab): join QR, live sky, each side's pull over 20 s,
  a feed of who threw what (at the booth / online), reach line, and the CLOUD9 WAVE banner.
- **Cloud9 wave.** Staff button on the dashboard (PIN): the relay sends `cmd:"wave"` to the game and `{t:"wave"}` to
  every phone and watcher. The game (v1.0.6+) adds four golden rings straight up the flyer's path, a banner and a
  sound; older games ignore it, so the relay can ship first. Judge mode gets the button without a PIN, only in rooms
  the relay created as demo rooms (`/api/demo-room`), once per 30 s; a room with a live non-demo booth can't become one.
- **Online booth mode.** `set ONLINE=1` in `start-booth.bat` points the booth at the public relay in a room of its own
  (`C9` + digits, so nobody else can take it over), wakes the host first and opens the overlay. Default stays local.

## Built by Air (`docs/AIR_TASKS.md`)

A 6-second 9:16 flight clip from the card page; the phone page in five languages. Both shipped and were reviewed.

## Not done

A bridge from a local booth relay to the public one (complex, invisible to judges); a real match-data feed for the
wave (judges can't see a live match; a button shows the same thing).
