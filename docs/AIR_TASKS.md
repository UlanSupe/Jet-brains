# Task cards for JetBrains Air

Two self-contained pieces of the "sky beyond the booth" update, sized for one Air session each. The core of that update
(online fans, stream overlay, Cloud9 wave, online booth mode) is already in `main`; these cards build on it and touch no
other part of the game. Run them the same way as [JUNIE_TASKS.md](JUNIE_TASKS.md): plan first, review every diff,
commit with the tool in the message, and write 4–5 honest lines per card in [AI_WORKFLOW.md](AI_WORKFLOW.md).

**Evidence for criterion 1 and the bonus prize:** keep the `.air` folder Air creates, start a screen recording
(Win+Alt+R) before you paste the prompt, and commit as `card: flight clip (Air)` / `phone: languages (Air)`.

---

## Card A · Flight clip for social media — **Air**

**Why:** the flight card is a still image. A 6-second vertical clip of the climb is what a fan actually posts to
Stories or TikTok, and every post is reach for Cloud9 and the booth (marketing judges).

**Prompt:**
```
In relay/wwwroot/card.html (the UPDRAFT flight card page), add a "Clip" button next to "Save image" and "Share".

It renders a 6-second vertical video (1080x1920, 30 fps) of the flight, in the card's existing visual style
(same colours, fonts, sky gradient by layer, glass panel), entirely in the browser:
- 0-4 s: the altitude curve draws itself left to right with a glowing head; the metres counter counts up with it;
  the layer name changes as the curve crosses each 600 m line; the dashed TAILWIND LINE is visible from the start.
- 4-6 s: badges pop in one by one, then the verdict line ("STORM WON THE SKY · MVP Kite") and the UPDRAFT wordmark.
Use the same `run` object draw() already gets (it may come from the link fragment or from /api/run/<id>).

Record it with canvas.captureStream(30) + MediaRecorder. Prefer 'video/mp4' when MediaRecorder.isTypeSupported says
so (Safari), else 'video/webm;codecs=vp9', else 'video/webm'. When done, share the file with navigator.share({files})
if canShare allows it, else download it as updraft-<name>.mp4/.webm. While recording, show progress on the button
and disable it. If MediaRecorder is missing, hide the button.

Constraints: no new files, no libraries, no build step; keep the existing still card and its buttons working
exactly as now; respect prefers-reduced-motion by rendering a 2-second clip with no count-up.
```

**Done when:**
1. `dotnet run --project relay`, then open a card with data in the link, e.g. one from `/card-url?id=<id>` after an
   autopilot flight (`Updraft/Builds/Windows/UPDRAFT.exe -autopilot -relay http://localhost:5080 -room AIRT`).
2. Clip in desktop Chrome downloads a webm that plays for ~6 s with the curve drawing and the counter matching the card.
3. On a phone (Android Chrome or iPhone Safari) Clip opens the share sheet with a video file.
4. Save image and Share still behave as before; `dotnet test relay.Tests` still passes.

---

## Card B · Phone page in five languages — **Air**

**Why:** online fans come from Cloud9's whole audience, not one city. The first screen must read in their language in
under 3 seconds, or they close it.

**Prompt:**
```
Localize the UPDRAFT phone page relay/wwwroot/index.html into English (default), Spanish, Portuguese (Brazil),
French and Russian.

- Pick the language from navigator.languages; allow ?lang=es|pt|fr|ru to force one; fall back to English.
- Move every user-facing string of the page into one STRINGS object keyed by language (labels, buttons, hints,
  toasts, the team blurbs in THEME, CALL IT texts, status lines). Keep names, numbers and the words UPDRAFT,
  TAILWIND, STORM and PERFECT untranslated: they also appear on the booth's big screen.
- Set <html lang> to the chosen language. No libraries, no extra files.
- Texts must fit the existing layout on a 360x740 phone: check the longest language (usually Portuguese or French)
  and shorten the translation rather than the layout.
Don't change any game behaviour, message format or timing.
```

**Done when:** `/?room=TEST&lang=pt` (and `es`, `fr`, `ru`) shows a fully translated join screen, flight screen and end
screen with nothing clipped at 360x740 (browser device toolbar); English is unchanged; a phone joins and drops as before;
`dotnet test relay.Tests` passes.
