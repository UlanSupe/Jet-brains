# Booth guide for staff

One page for the people running the booth. No technical knowledge needed after the first start.

**You need:** a Windows PC with the .NET 10 SDK, a mouse or a gamepad, a Wi-Fi router or a phone hotspot, and if you can a
second monitor facing the line.

## Start of the day

1. Connect the second monitor and choose **Extend** (Win + P). Connect the PC to the booth's own Wi-Fi.
2. Double-click `start-booth.bat`. The game fills the main monitor, the stage screen (join QR and live board) fills the second one,
   and the dashboard opens in the browser. The very first start needs internet and about a minute; later ones need neither.
3. If Windows asks about the firewall, allow **private networks**. Without it phones cannot join.
4. Write down the **staff PIN** from the relay window. Leave that window open: closing it stops the booth.
5. Check with your own phone: scan the QR, pick a side, throw one drop during a flight.

## Between players

Nothing to do. The results screen goes back to the title after 15 seconds.

| Situation | What happens or what to press |
|---|---|
| Next fan is already there | Space or a click on the results screen |
| The same fan wants another go | **R** on the results screen (Y on an Xbox pad): straight to the countdown |
| Fan walks away mid-flight | After 8 s the game asks "STILL THERE?", after 15 s it drops the flight and saves nothing |
| Fan walks away while typing a callsign | Back to the title after 30 s |
| You have to stop a flight now | **Esc** (Select on a pad). Nothing is saved |
| Small kids, first-timers | **Assist** on the colour screen: the game steers, they only tap |
| Nobody in line | Sky spirits play the wind, the flyer never flies alone |

How to play, in one breath: **tap to flap, hold to glide, steer into the rings.** One hand on the mouse is enough: the wisp follows the cursor.

## From the dashboard (staff PIN)

- **Cloud9 wave** when Cloud9 takes a round on stage: golden lift for the flyer, a flash on every phone.
- **Next run = PRO ghost** before a Cloud9 player flies: everybody races that flight for the rest of the day.
- **Message on the big screen**, today's sky, **Reset the day**.

## End of the day

1. Dashboard, **Download report**: one CSV row per flight and a summary.
2. Close the game (Alt + F4), then the relay window.
3. A new day starts by itself at midnight, even if the PC stays on: new sky, empty boards, earlier flights stay in the report.

## If something goes wrong

| Problem | Fix |
|---|---|
| Phones cannot open the page | Same Wi-Fi as the PC? Firewall allowed on private networks (port 5080)? Guest networks often block phones from reaching a PC: use your own router or a hotspot |
| "Relay offline" on the game screen | Run `start-booth.bat` again. Phones and the game reconnect by themselves |
| The game froze or was closed | Run `start-booth.bat` again. Today's board is saved after every flight |
| Stage screen is on the wrong monitor | Alt + F4 on it, make the game's monitor the main display, start again |
