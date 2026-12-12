# CHARGE & DROP: the phone game (replaces the card game)

## Why
A booth review of THE LINE KNOWS (cards) found:
1. The phone was a tactics game (sky map, 3 cards, aiming, energy, team caps, votes, reactions, specials, Final Gust):
   a stranger in a noisy line, with one hand and a few seconds of attention, gets lost.
2. About half of the card plays in busy runs were refused (energy, team full, too close). A refusal feels like a broken button.
3. The hosted demo leans on a sleeping free relay; more parts, more ways to fail in front of a judge.
4. Too many mechanics for a 75-second run and a 2-minute video.

The user's design (their words, condensed): one two-beat mini-game on one thumb, the same for both teams with a
different look and effect, understandable in 3 seconds. Each team also gets its own design and colour world on the phone.

## The game (one 2–3 second cycle)
The phone has two zones: a **charge ring** at the bottom under the thumb, and above it a **live view of three lanes**
(left, centre, right) of the sky just above the flyer, synced with the big screen.

1. **Charge (timing, not mashing).** Press and hold the ring. A ring closes in on the thumb. A target band lights up:
   act while the closing ring is inside the band. Inside the band = a normal charge; dead centre = **PERFECT**;
   too early or too late = the charge **burns** and the ring locks for 1 second.
2. **Swipe (tactics).** Without lifting, flick up toward a lane. The flick is the moment that counts for the timing,
   and its direction picks the lane: predict where the flyer will be in about 1.75 seconds.

Players keep looking from the phone (timing) to the big screen (the flyer's path): Tailwind throws lift where the flyer
is heading, Storm blocks the way it will try to escape.

Lifting the thumb without a flick cancels quietly (no penalty): only a mistimed flick burns.

## Effects on the big screen
- Lanes are fixed thirds of the sky (x in [-8, 8]); a drop lands at the lane centre, about 1.75 s ahead of the flyer
  (its climb speed × 1.75, kept between 6 and 20 units above it).
- **Tailwind** drops a thermal: normal = a ring, **PERFECT** = a big golden-edged ring with more lift.
- **Storm** drops a thundercloud: normal = a cloud, **PERFECT** = a wide cloud that also drifts toward the flyer.
- Every drop carries the thrower's name (and PERFECT). Three faint lane guides show above the flyer during a run.
- **Nothing is refused.** A team with 6 drops still ahead loses its oldest when a 7th lands.
- **Final 10 seconds:** the perfect band doubles in width on every phone ("FINAL 10").

## Two team designs on the phone
- **Tailwind**: warm turquoise to aqua, dawn-sky gradient, round soft shapes, a swirling vortex ring, rising chevrons,
  friendly copy ("Lift BOT!"), soft haptics.
- **Storm**: indigo and violet with electric-yellow sparks, night-cloud background with lightning flickers, sharp clipped
  corners, a jagged crackling ring, bolt icons, mischievous copy ("Block BOT!"), sharp double-buzz haptics.

## Kept
CALL IT before take-off, teams, points, MVP, flight card, dashboard, the flyer's own game (nine layers, weather,
lightning, rings, Golden Feather, ghost, slow-mo, Sky Director).

## Cut
Cards and hands, energy, team caps and spacing refusals, secrets (squall, updraft, mirage), Flare, Jet Stream and
Twister, Crowd Calls (votes every 15 s), emoji reactions, the Final Gust tap race.

## Trust
The phone judges its own timing (so lag never decides a perfect), and sends `{t:"drop", lane, perfect}`.
The green zone opens 0.6 s after the press, so no real thumb flicks twice inside 0.6 s. The relay accepts at most one
drop per phone every 0.35 s and the game one every 0.3 s (in real time, so slow-mo never refuses a drop): looser
than a real thumb, because Wi-Fi can bunch two honest drops together. (The first draft said 0.9 s, which would have
refused a fast, honest player.) A bad lane is rejected before it costs the phone its slot. A script could claim
PERFECT every time, which only changes size and points. Documented as a known limit.

## Offline and judge paths
- Keep-awake workflow already pings the hosted relay during judging.
- `/judge` (added 2026-12-12): one page, one fresh room: the booth screen on `?autopilot` (sky spirits fill both
  sides), the phone page in a 390 x 844 frame, and `/dashboard?room=` for that room. Picking a side on that phone
  takes it from the spirits, so a judge plays against the sky with no setup. No game change, no release needed.
- Sky spirits (added the same day): at take-off any side with no phones gets two bot phones named "Sky …" that play
  the same mini-game, so the first fan of the day, alone, still meets a crowd. A person joining that side takes it over
  at once; spirits never count as people (boards, crowd counts, CROWD FAVOURITE, MVP over a person).
- `-democrowd` (Windows) / `?democrowd` (browser): bot phones play the same mini-game inside the game on both sides,
  every flight, for demos and recordings.

## Numbers (builder's call, tuned with the autopilot and the crowd sim)
Ring closes over 1.1 s; band centre at 0.8 s; PERFECT ±70 ms (±140 ms in the final 10 s); normal ±200 ms.
A phone's cloud stuns for 75 % of a sky cloud's stun and knocks down a little less (5 vs 6); normal thermals are
1.3 wide. Found by flying the autopilot against 8 simulated phones: at full sky-cloud strength Storm won 4 of 5 and
pinned the flyer near layer 2; at 55 % Tailwind won 3 of 3; at 75 % the split was 2–2, ending at 2,320–3,940 m. Drops land with a little sideways spread inside their lane and stack upward when a
spot is taken, so a busy lane stays readable.
Points: thermal taken 8 / 14 perfect, cloud hit 10 / 16. Winning side +10 for phones that dropped at least once.
