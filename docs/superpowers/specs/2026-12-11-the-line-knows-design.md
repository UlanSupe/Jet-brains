# THE LINE KNOWS: a real game on the phone (design)

## Why
The phone side was "tap GUST, vote": the tap count decided everything, the spawn point was random, and nobody in
line made a decision that mattered. The user asked for a phone game with its own tactics, and was willing to rebuild
whatever it takes.

## The idea
**The phones see the sky ahead of the flyer, including secrets the big screen hides. Half the line wants to help,
half wants to lie, and the flyer can only listen.**

Every phone shows a live map of the sky above the flyer and a hand of three cards. You choose the card, the spot and
the moment. Some cards are visible on the big screen, some are secret: only phones see them. Both teams see
everything on their phones, so the line knows exactly where the traps and the hidden lifts are, and the flyer
doesn't. Tailwind shouts the truth, Storm shouts lies, and the flyer has to decide whom to trust. It is the
pantomime "he's behind you!" turned into a strategy game: the queue's voice becomes part of the controller.

| Team | Card | Cost | What it does |
|---|---|---|---|
| Tailwind | **Thermal** | 2 | A lift ring with your name, visible to everyone. |
| Tailwind | **Secret Updraft** | 4 | Invisible on the big screen; a big boost if the flyer finds it. |
| Tailwind | **Flare** | 5 | Lights up a spot on the big screen: every secret and mirage there is shown for what it is. |
| Storm | **Thundercloud** | 2 | A storm cloud with your name that drifts toward the flyer. |
| Storm | **Hidden Squall** | 4 | Invisible on the big screen; knocks the flyer down if they fly into it. |
| Storm | **Mirage** | 4 | Looks exactly like a Tailwind thermal (it even carries a Tailwind player's name); a knock-down if touched. |

Secrets shimmer faintly on the big screen when the flyer is within a few metres, and squall and updraft shimmer the
same, so a sharp flyer gets a last-second hint but still can't tell help from harm.

### Phone tactics
- **Prediction:** where will the flyer be in 2–4 seconds? Cards land 4.5–17 units ahead.
- **Economy:** energy 0–10, refills 0.8 a second, starts at 5. Cheap and often, or save for a Flare or a Mirage.
- **Bluff:** a Mirage beside a real thermal; a Squall where the line has been yelling "go left".
- **Counterplay:** a Flare exposes a trap for the flyer and the spectators, proof that ends an argument.
- **Ultimate:** Jet Stream / Twister unlocks after 25 points earned this flight, not after 25 taps.

### Scoring (wind points)
Points come from what your card did to the flyer, not from tapping: Thermal taken +8, Updraft found +15, Thundercloud
hit +10, Squall hit +15, Mirage hit +20, Flare +5 per secret or mirage it exposed. The winning side of the crowd bet
still gets +10. MVP and the daily winds board rank by points.

### Kept as is
CALL IT before take-off, Crowd Calls every 15 s, reactions, and FINAL GUST: the last 10 seconds the map gives way to
one big button, a tug-of-war over altitude.

## Goals, non-goals, anti-goals
- Goal: every phone makes real decisions (which card, where, when, whether to tell the truth) and the line gets loud.
- Goal: learnable in five seconds: tap a card, tap the map.
- Non-goal: hiding information between the two teams (needs per-phone messages; the shared map is the drama).
- Anti-goal: phones that pull eyes off the big screen for good. The payoff (reveals, hits, banners) is on the big
  screen, and the hidden information only pays off if people look up and shout.
- Anti-goal: a flyer who can't win. Team caps, spacing, the shimmer and Flares keep a big Storm team from carpeting
  the sky.

## Approaches considered
- **A. Tactical cards on a live sky map with hidden information (picked).** Decisions, bluffing, and the line's
  voice all matter; reuses the world's rings and clouds.
- B. A separate mini-game per phone (puzzle or rhythm) that charges the team. Rejected: eyes go into the phones,
  the exact problem UPDRAFT exists to solve.
- C. Each phone steers its own cloud in real time. Rejected: 30 clouds on one screen is noise, and steering over
  hosted latency feels bad.

## Design
- **Limits (game is the authority):** cards land 4.5–17 units above the flyer, x in [-7.5, 7.5], at least 2.2 units
  from any other crowd card; each team holds at most min(8, 2 + team size) live cards; energy as above.
- **Wire:** phone → relay `{t:"play", card, x, y}` (x and height above the flyer, in tenths); the relay checks the
  card name, clamps numbers and forwards it stamped. Game → phones `{t:"sky"}` five times a second: flyer position
  and velocity and every object near the flyer as a flat int array `[kind, x10, y10, owner, ...]`, plus team slot
  counts. Game → one phone `{t:"you", id, e, pts, ok}`: the relay delivers it only to that phone.
- **Big screen:** card objects carry the player's name; secrets are invisible until hit or flared; a hit or a flare
  shows a banner ("Gale's HIDDEN SQUALL!", "MIRAGE! Kite fooled you"); the crowd panel shows each team's live cards
  against its cap and how many secrets the line can see.
- **Autopilot:** flies as before; it can't see secrets and chases mirages (as a beginner would).
- **Crowd sim:** plays cards with a simple read of the flyer's path, so demos and the video have a believable crowd.

## Left to the builder
Exact visuals of the shimmer, reveals and the phone map, sound choices from the existing set, and copy on the phone.
