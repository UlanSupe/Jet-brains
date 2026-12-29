// UPDRAFT relay: phones <-> booth game over WebSockets, one room per booth screen.
// The game is the authority (scores, drops); the relay only stamps phone messages with id/name/team,
// rate-limits taps and fans game messages out to phones.
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using QRCoder;

var port = Environment.GetEnvironmentVariable("PORT") ?? "5080";
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? $"http://0.0.0.0:{port}");
var app = builder.Build();

var rooms = new ConcurrentDictionary<string, Room>(StringComparer.OrdinalIgnoreCase);
// Caps for a public relay. Never per IP: at a booth every phone shares the venue Wi-Fi's one address.
// ponytail: checked before joining, so a burst of simultaneous joins can overshoot by a few; fine for a soft cap.
const int MaxPhonesPerRoom = 300, MaxRooms = 100, MaxWatchersPerRoom = 50;
var nextId = 0;
// The booth screen that opened last: /join sends a judge's second window there without typing a room code.
string? newestGameRoom = null;
// Staff PIN for /api/admin: ADMIN_PIN env var, or a fresh 4-digit PIN printed on start.
var adminPin = Environment.GetEnvironmentVariable("ADMIN_PIN");
if (string.IsNullOrWhiteSpace(adminPin))
{
    adminPin = Random.Shared.Next(1000, 10000).ToString();
    Console.WriteLine($"UPDRAFT staff PIN: {adminPin}  (dashboard -> Booth controls)");
}
else Console.WriteLine("UPDRAFT staff PIN supplied through ADMIN_PIN (dashboard -> Booth controls).");
var runs = new RunStore(Path.Combine(app.Environment.ContentRootPath, "data", "runs.jsonl"));

app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(15) });
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // The WebGL build in wwwroot/play ships pre-gzipped (*.js.gz, *.wasm.gz, *.data.gz): serve those as-is
    // with Content-Encoding so the browser inflates them, and the real type of the file inside.
    ContentTypeProvider = UnityContentTypes(),
    OnPrepareResponse = ctx =>
    {
        // Ask again every time (a 304 when nothing changed). Without this a browser guesses, and after a release it ran
        // the last build's engine from its cache with the new build's data: the game crashed at start.
        ctx.Context.Response.Headers.CacheControl = "no-cache";
        var name = ctx.File.Name;
        if (!name.EndsWith(".gz")) return;
        ctx.Context.Response.Headers.ContentEncoding = "gzip";
        ctx.Context.Response.ContentType = name[..^3] switch
        {
            var n when n.EndsWith(".js") => "application/javascript",
            var n when n.EndsWith(".wasm") => "application/wasm",
            _ => "application/octet-stream"
        };
    }
});

// Base URL phones should open. PUBLIC_URL wins (hosted deploy); otherwise the booth PC's LAN address.
string PublicBase(HttpContext ctx) =>
    (Environment.GetEnvironmentVariable("PUBLIC_URL") ?? $"http://{LanIp()}:{ctx.Connection.LocalPort}").TrimEnd('/');

string JoinUrl(HttpContext ctx, string room) => $"{PublicBase(ctx)}/?room={Uri.EscapeDataString(room)}";
// The card link carries the flight itself (base64url JSON after #): a booth relay's LAN address is gone once the fan
// leaves the booth Wi-Fi, and a hosted relay forgets its runs on restart, but the card page can still draw from the link.
string CardUrl(HttpContext ctx, string id) => $"{PublicBase(ctx)}/card/{Uri.EscapeDataString(id)}{CardFragment(runs.Get(id))}";

// ponytail: two screens opened seconds apart race for /join; the QR and the link under it are always exact.
app.MapGet("/join", () => Results.Redirect($"/?room={Uri.EscapeDataString(newestGameRoom ?? "BOOTH")}"));
app.MapGet("/join-url", (HttpContext ctx, string room) => Results.Text(JoinUrl(ctx, room)));
app.MapGet("/card-url", (HttpContext ctx, string id) => Results.Text(CardUrl(ctx, id)));

// QR for the join page (?room=) or for a finished run's flight card (?card=).
app.MapGet("/qr", (HttpContext ctx, string? room, string? card) =>
{
    var url = card != null ? CardUrl(ctx, card) : JoinUrl(ctx, room ?? "BOOTH");
    using var gen = new QRCodeGenerator();
    using var data = gen.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
    var png = new PngByteQRCode(data).GetGraphic(12, [10, 14, 30, 255], [255, 255, 255, 255]);
    return Results.File(png, "image/png");
});

// ---- flight cards + boards (the game posts each finished run) ----
app.MapPost("/api/run", async (HttpContext ctx) =>
{
    if (ctx.Request.ContentLength is null or > 64_000) return Results.StatusCode(413);
    JsonObject? run;
    try { run = (await JsonNode.ParseAsync(ctx.Request.Body))?.AsObject(); } catch (JsonException) { return Results.BadRequest(); }
    var room = Clean(run?["room"]?.GetValue<string>(), 8).ToUpperInvariant();
    // Only a room with a live booth screen may post: keeps a public relay from being stuffed with fake scores.
    if (run == null || !rooms.TryGetValue(room, out var r) || r.Game == null) return Results.StatusCode(403);
    // The game sends "run_end" on its socket and then posts: give a post that overtook its landing a moment to settle.
    for (var i = 0; i < 30 && r.Flight.InFlight; i++) await Task.Delay(100);
    if (!PlausibleRun(run) || !r.Flight.Claim(run)) return Results.UnprocessableEntity();
    run["name"] = Clean(run["name"]?.GetValue<string>(), 12);
    if (!Names.Ok(run["name"]!.GetValue<string>())) run["name"] = "???";
    run["room"] = room;
    run.Remove("token");   // stored runs are public
    return Results.Json(new { id = runs.Add(run) });
});

// Booth controls from the dashboard: switch today's sky, record a PRO ghost, put a message on screen, reset the day.
app.MapPost("/api/admin", async (HttpContext ctx) =>
{
    JsonObject? body;
    try { body = (await JsonNode.ParseAsync(ctx.Request.Body))?.AsObject(); } catch (JsonException) { return Results.BadRequest(); }
    var pin = body?["pin"]?.GetValue<string>() ?? "";
    if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(pin), Encoding.UTF8.GetBytes(adminPin)))
    {
        await Task.Delay(400);   // slow down guessing
        return Results.StatusCode(401);
    }
    var cmd = body!["cmd"]?.GetValue<string>() ?? "";
    if (cmd is not ("sky:GOLDEN HOUR" or "sky:STORM SEASON" or "sky:FEATHER DAY" or "pro" or "reset" or "announce" or "wave")) return Results.BadRequest();
    // Announcements land on the booth screen: no rich-text tags, short.
    var text = new string((body["text"]?.GetValue<string>() ?? "").Where(c => c is not ('<' or '>') && !char.IsControl(c)).Take(60).ToArray()).Trim();
    var room = Clean(body["room"]?.GetValue<string>(), 8).ToUpperInvariant();
    if (!rooms.TryGetValue(room, out var r) || r.Game == null) return Results.NotFound();
    await r.Game.Send(JsonSerializer.Serialize(new { t = "admin", cmd, text }));
    // Cloud9 wave: the stage's big moment reaches every phone in the line and online, and every stream overlay.
    if (cmd == "wave") Broadcast(r, """{"t":"wave"}""");
    return Results.Ok();
});

app.MapGet("/api/run/{id}", (string id) => runs.Get(id) is { } run ? Results.Text(run.ToJsonString(), "application/json") : Results.NotFound());
app.MapGet("/api/runs", (string? room, int? limit) => Results.Text(new JsonArray(runs.Recent(room, limit ?? 50).Select(r => (JsonNode)r.DeepClone()).ToArray()).ToJsonString(), "application/json"));
// `day` = the booth's own date (the dashboard sends the browser's); without it the board falls back to TZ.
app.MapGet("/api/top", (string? room, string? day) =>
    day != null && !DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
        ? Results.BadRequest(new { error = "day must use YYYY-MM-DD" })
        : Results.Json(runs.Top(room, day)));
app.MapGet("/card/{id}", () => Results.File(Path.Combine(app.Environment.WebRootPath, "card.html"), "text/html"));
app.MapGet("/dashboard", () => Results.File(Path.Combine(app.Environment.WebRootPath, "dashboard.html"), "text/html"));
// Judge mode: the booth screen (autopilot, sky spirits), one phone and that room's dashboard on one page.
// Second monitor facing the line: join QR, today's best flyers and winds, the last flight.
// Judge mode asks for a demo room: there anyone may fire a Cloud9 wave without the staff PIN (once per 30 s), so a
// judge can try it. A real booth room is never a demo, and a room with a live booth screen can't be turned into one.
app.MapPost("/api/demo-room", (string? room) =>
{
    string code;
    if (room != null) { code = Clean(room, 8).ToUpperInvariant(); if (code.Length == 0) return Results.BadRequest(); }
    else do code = new string(Enumerable.Range(0, 4).Select(_ => "ABCDEFGHJKLMNPQRSTUVWXYZ"[Random.Shared.Next(24)]).ToArray());
        while (rooms.ContainsKey(code));
    if (!rooms.ContainsKey(code) && rooms.Count >= MaxRooms) return Results.StatusCode(503);
    var r = rooms.GetOrAdd(code, c => new Room(c) { Demo = true });
    if (!r.Demo && r.Game != null) return Results.Conflict();
    r.Demo = true;
    return Results.Text(code);
});
app.MapPost("/api/wave", async (string room) =>
{
    if (!rooms.TryGetValue(Clean(room, 8).ToUpperInvariant(), out var r) || r.Game == null) return Results.NotFound();
    if (!r.Demo) return Results.StatusCode(403);
    var now = Environment.TickCount64;
    if (r.LastWave != 0 && now - r.LastWave < 30_000) return Results.StatusCode(429);
    r.LastWave = now;   // ponytail: two clicks in the same millisecond can both pass; it's a demo button
    await r.Game.Send(JsonSerializer.Serialize(new { t = "admin", cmd = "wave", text = "" }));
    Broadcast(r, """{"t":"wave"}""");
    return Results.Ok();
});

// Stream overlay (OBS browser source) and live view of the booth's sky for anyone, anywhere.
app.MapGet("/overlay", () => Results.File(Path.Combine(app.Environment.WebRootPath, "overlay.html"), "text/html"));
app.MapGet("/stage", () => Results.File(Path.Combine(app.Environment.WebRootPath, "stage.html"), "text/html"));
app.MapGet("/judge", () => Results.File(Path.Combine(app.Environment.WebRootPath, "judge.html"), "text/html"));

// Booth metrics for the events team: how many runs, how many phones, peak crowd.
app.MapGet("/health", () => Results.Text("ok"));   // for uptime monitors; the booth dashboard stays the deploy check
app.MapGet("/stats", () => Results.Json(rooms.Values.Select(r => new
{
    room = r.Code, online = r.Game != null, runs = r.Runs, phonesEver = r.PhonesEver, phonesNow = r.Phones.Count, peakCrowd = r.PeakCrowd,
    phonesOnline = r.Phones.Values.Count(p => p.Joined && p.Online), onlineEver = r.OnlineEver, watchers = r.Watchers.Count,
    drops = r.Drops, calls = r.Calls, since = r.Created
})));

// `tz` = the booth browser's timezone (the dashboard sends it), so the day's phone counters match the booth's date.
app.MapGet("/api/report", (string? day, string? room, string? tz) =>
{
    var timeZoneId = tz ?? Environment.GetEnvironmentVariable("TZ");
    var reportDay = day ?? BoardDay.For(DateTimeOffset.UtcNow, timeZoneId);
    if (!DateOnly.TryParseExact(reportDay, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        return Results.BadRequest(new { error = "day must use YYYY-MM-DD" });
    var roomCode = room == null ? null : Clean(room, 8).ToUpperInvariant();
    if (room != null && roomCode!.Length == 0) return Results.BadRequest(new { error = "room is invalid" });
    return Results.Json(runs.Report(reportDay, roomCode, rooms.Values, timeZoneId));
});

app.Map("/ws", async (HttpContext ctx) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
    var code = Clean(ctx.Request.Query["room"], 8).ToUpperInvariant();
    if (code.Length == 0) { ctx.Response.StatusCode = 400; return; }
    var isGame = ctx.Request.Query["role"] == "game";
    var isWatch = ctx.Request.Query["role"] == "watch";
    // A booth screen may always open its room; phones can't create rooms past the cap or crowd a full one.
    if (!isGame && ((!rooms.ContainsKey(code) && rooms.Count >= MaxRooms) || (rooms.TryGetValue(code, out var known) && known.Phones.Count >= MaxPhonesPerRoom)))
    {
        await RefuseFull(ctx);
        return;
    }
    var room = rooms.GetOrAdd(code, c => new Room(c));
    // Refused before the socket opens: a stranger's screen never sees the room, its phones or its flight token.
    if (isGame && !room.ClaimScreen(Clean(ctx.Request.Query["gk"], 40))) { ctx.Response.StatusCode = 409; return; }
    if (isWatch && room.Watchers.Count >= MaxWatchersPerRoom) { await RefuseFull(ctx); return; }
    var ws = new Conn(await ctx.WebSockets.AcceptWebSocketAsync());
    var ip = ClientIp(ctx);

    if (isGame) { room.GameIp = ip; await RunGame(room, ws); }
    else if (isWatch) await RunWatcher(room, ws);
    else await RunPhone(room, ws, room.IdFor(Clean(ctx.Request.Query["key"], 40), () => Interlocked.Increment(ref nextId)), ip);
});

// Sweep rooms nobody ever flew: a stale room code creates a room that would otherwise live until the relay
// restarts, and MaxRooms (100) of them would lock out the next booth screen. A room that has hosted a screen
// (HadGame) is never swept — its per-hour counters feed the day's report.
_ = Task.Run(async () =>
{
    while (true)
    {
        await Task.Delay(TimeSpan.FromMinutes(1));
        foreach (var code in rooms.Keys)
        {
            if (!rooms.TryGetValue(code, out var r) || r.HadGame || r.Game != null) continue;
            if (!r.Phones.IsEmpty || !r.Watchers.IsEmpty) continue;
            if (Environment.TickCount64 - Volatile.Read(ref r.LastActive) < TimeSpan.FromMinutes(10).TotalMilliseconds) continue;
            if (!rooms.TryRemove(code, out var removed)) continue;
            // A phone joined in the instant between the check and the remove: the room goes straight back.
            if (!removed.Phones.IsEmpty || !removed.Watchers.IsEmpty || removed.Game != null)
                rooms.GetOrAdd(code, removed);
        }
    }
});

app.Run();

async Task RunGame(Room room, Conn ws)
{
    var old = room.Game;
    room.Game = ws;
    room.HadGame = true;
    room.Touch();
    newestGameRoom = room.Code;
    if (old != null) _ = old.Close();   // never awaited: a dead screen must not hold up the one that replaces it
    // Replay current crowd so a restarted game sees phones that joined earlier.
    foreach (var p in room.Phones.Values.Where(p => p.Joined))
        await ws.Send(Stamp("join", p));
    Broadcast(room, """{"t":"host_online"}""");

    await foreach (var msg in ws.Receive())
    {
        room.ScreenAlive();
        // Take-off: the flight's one-time token goes to this booth screen only, never to the phones.
        if (room.Flight.Watch(msg) is { } token) await ws.Send($$"""{"t":"flight","token":"{{token}}"}""");
        if (msg.Contains("\"run_end\"")) room.Runs++;
        // {"t":"you","id":N,...} is one phone's points and feedback: only that phone gets it.
        if (msg.StartsWith("{\"t\":\"you\""))
        {
            if (Number(SafeParse(msg)?["id"]) is var to && room.Phones.TryGetValue((int)to, out var phone)) phone.Ws.Post(msg);
            continue;
        }
        Broadcast(room, msg);
    }
    if (room.Game == ws)
    {
        room.Game = null;
        Broadcast(room, """{"t":"host_offline"}""");
    }
}

// A stream overlay or any spectator: gets what the phones get (sky, state, wave) plus every join and drop with its
// thrower's name. It can't play and isn't counted as crowd.
static async Task RunWatcher(Room room, Conn ws)
{
    room.Touch();
    room.Watchers[ws] = 0;
    await foreach (var _ in ws.Receive()) { }
    room.Watchers.TryRemove(ws, out _);
}

async Task RunPhone(Room room, Conn ws, int id, string ip)
{
    var p = new Phone(id, ws);
    room.Phones[id] = p;
    room.PhoneConnected();
    await ws.Send($$"""{"t":"welcome","id":{{id}},"host":{{(room.Game != null ? "true" : "false")}}}""");

    await foreach (var raw in ws.Receive())
    {
        room.Touch();
        if (!p.AllowMessage()) continue;
        JsonNode? n;
        try { n = JsonNode.Parse(raw); } catch (JsonException) { continue; }
        var t = n?["t"]?.GetValue<string>();
        switch (t)
        {
            case "join":
                p.Name = Clean(n!["name"]?.GetValue<string>(), 12);
                if (p.Name.Length == 0) p.Name = $"Wind{id}";
                if (!Names.Ok(p.Name)) p.Name = $"Wind {id}";   // names go up on the booth's big screen
                p.Team = n["team"]?.GetValue<string>() == "storm" ? "storm" : "tail";
                // Online = not on the booth's own network: a fan playing from a stream or from home.
                p.Online = !SameNetwork(ip, room.GameIp);
                if (!p.Joined && p.Online) room.RecordOnline();
                p.Joined = true;
                await SendGame(room, Stamp("join", p));
                Watch(room, Stamp("join", p));
                break;
            case "team" when p.Joined:
                p.Team = n!["team"]?.GetValue<string>() == "storm" ? "storm" : "tail";
                await SendGame(room, Stamp("team", p));
                break;
            // CHARGE & DROP: a charged flick into lane 0-2. The phone judges its own timing (lag never decides a
            // PERFECT); a real charge can't flick twice inside 0.35 s, so faster drops are a script and are dropped.
            case "drop" when p.Joined:
                var lane = n!["lane"] is JsonValue lv && lv.TryGetValue<int>(out var li) ? li : -1;
                if (lane is < 0 or > 2 || !p.AllowSlow(ref p.LastDrop, 350)) break;   // a bad lane never costs the slot
                var perfect = n["perfect"] is JsonValue pv && pv.TryGetValue<bool>(out var pb) && pb;
                room.RecordDrop();
                var dropMsg = Stamp("drop", p, $",\"lane\":{lane},\"perfect\":{(perfect ? "true" : "false")}");
                await SendGame(room, dropMsg);
                Watch(room, dropMsg);
                break;
            case "predict" when p.Joined:
                var pick = n!["opt"]?.GetValue<int>() ?? -1;
                // One vote per phone per window: a bad option never costs the slot, but a script can't pad CALL IT.
                if (pick is < 0 or > 3 || !p.AllowSlow(ref p.LastPredict, 600)) break;
                room.RecordCall();
                await SendGame(room, Stamp("predict", p, $",\"opt\":{pick}"));
                break;
        }
    }
    // A reconnect may already own this id: only the connection that's still current says goodbye.
    if (room.Phones.TryRemove(new KeyValuePair<int, Phone>(id, p)) && p.Joined) await SendGame(room, Stamp("leave", p));
}

static Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider UnityContentTypes()
{
    var p = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
    p.Mappings[".data"] = "application/octet-stream";
    p.Mappings[".wasm"] = "application/wasm";
    p.Mappings[".gz"] = "application/gzip";
    return p;
}

// The phone page shows "booth is full" and retries slowly.
static async Task RefuseFull(HttpContext ctx)
{
    using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
    await ws.SendAsync("{\"t\":\"full\"}"u8.ToArray(), WebSocketMessageType.Text, true, CancellationToken.None);
    await ws.CloseOutputAsync(WebSocketCloseStatus.EndpointUnavailable, "full", CancellationToken.None);
}

static double Number(JsonNode? v) => v is JsonValue j && j.TryGetValue<double>(out var d) && double.IsFinite(d) ? d : 0;
static JsonNode? SafeParse(string json) { try { return JsonNode.Parse(json); } catch (JsonException) { return null; } }

static string Stamp(string t, Phone p, string extra = "") =>
    $"{{\"t\":\"{t}\",\"id\":{p.Id},\"name\":{JsonSerializer.Serialize(p.Name)},\"team\":\"{p.Team}\",\"online\":{(p.Online ? "true" : "false")}{extra}}}";

// Render and most hosts put the caller's address in X-Forwarded-For. ponytail: a client can fake it; it only sorts
// fans into "at the booth" and "online" for the events team's numbers, it never gates anything.
static string ClientIp(HttpContext ctx) =>
    ctx.Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim() is { Length: > 0 } f ? f : ctx.Connection.RemoteIpAddress?.ToString() ?? "";

// Same public address as the booth screen, or both inside a private network (booth PC + its Wi-Fi).
static bool SameNetwork(string phone, string game)
{
    static bool Local(string s) => IPAddress.TryParse(s, out var a) && (IPAddress.IsLoopback(a) || IsPrivate(a));
    return phone == game || (Local(phone) && Local(game)) || game.Length == 0;
}

static async Task SendGame(Room room, string msg)
{
    if (room.Game is { } g) await g.Send(msg);
}

static void Broadcast(Room room, string msg)
{
    foreach (var p in room.Phones.Values) p.Ws.Post(msg);
    Watch(room, msg);
}

static void Watch(Room room, string msg)
{
    foreach (var w in room.Watchers.Keys) w.Post(msg);
}

// Plausibility, not proof: a browser build can't keep a secret, so this only refuses what no real flight could post.
// Mirrors the game's score (altitude x sky multiplier up to 1.25 + style + up to 7,500 summit time bonus) and its
// 9 layers of 600 m. ponytail: style cap is ~4x the best haul seen in playtests (3,515); raise it if a real run trips it.
static bool PlausibleRun(JsonObject run)
{
    const int SummitMeters = 5400, MaxStyle = 15_000, SummitBonus = 7_500;
    int? Int(string key) => run[key] switch { null => 0, JsonValue v when v.TryGetValue<int>(out var i) => i, _ => null };
    if (Int("meters") is not { } meters || Int("score") is not { } score || Int("layer") is not { } layer || Int("style") is not { } style)
        return false;
    var summit = run["summit"] is JsonValue s && s.TryGetValue<bool>(out var b) && b;
    return meters is >= 0 and <= SummitMeters + 100
        && layer is >= 0 and <= 9 && layer <= meters / 600 + 1
        && style is >= 0 and <= MaxStyle
        && score >= 0 && score <= meters * 1.25 + MaxStyle + (summit ? SummitBonus : 0)
        && (!summit || meters >= SummitMeters - 10);
}

// Letters, digits, space, - and _ only: names are shown on the booth screen.
// What a flight card needs, short enough for a scannable QR: the path is cut to 20 points.
static string CardFragment(JsonObject? run)
{
    if (run == null) return "";
    var card = new JsonObject();
    foreach (var k in new[] { "name", "score", "meters", "layer", "summit", "day", "sky", "style", "rank", "crowd", "verdict", "mvp", "top", "par", "secs" })
        if (run[k] is { } v) card[k] = v.DeepClone();
    if (run["badges"] is JsonArray b) card["badges"] = new JsonArray(b.Take(4).Select(x => x?.DeepClone()).ToArray());
    if (run["path"] is JsonArray p && p.Count > 1)
        card["path"] = new JsonArray(Enumerable.Range(0, 20).Select(i => p[(int)Math.Round(i * (p.Count - 1) / 19.0)]?.DeepClone()).ToArray());
    return "#" + System.Buffers.Text.Base64Url.EncodeToString(Encoding.UTF8.GetBytes(card.ToJsonString()));
}

static string Clean(string? s, int max) =>
    new string((s ?? "").Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_').Take(max).ToArray()).Trim();

// Prefer a private Wi-Fi/LAN address (192.168/10/172.16-31) on an adapter with a gateway: VPN adapters
// (Radmin, Hamachi, ZeroTier) often grab other ranges and phones on the booth Wi-Fi can't reach them.
static string LanIp() =>
    NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(n => n.GetIPProperties().UnicastAddresses.Select(a => (a.Address, gw: n.GetIPProperties().GatewayAddresses.Count > 0)))
        .Where(x => x.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(x.Address))
        .OrderByDescending(x => IsPrivate(x.Address))
        .ThenByDescending(x => x.gw)
        .Select(x => x.Address.ToString())
        .FirstOrDefault() ?? "localhost";

static bool IsPrivate(IPAddress ip)
{
    var b = ip.GetAddressBytes();
    return b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] is >= 16 and <= 31);
}

// Finished runs, kept in memory and appended to a JSONL file so a relay restart keeps the day's cards and boards.
class RunStore
{
    readonly ConcurrentDictionary<string, JsonObject> _byId = new();
    readonly List<JsonObject> _all = new();
    readonly string _file;
    readonly object _lock = new();

    public RunStore(string file)
    {
        _file = file;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (!File.Exists(file)) return;
        foreach (var line in File.ReadLines(file))
        {
            try { if (JsonNode.Parse(line) is JsonObject o && o["id"]?.GetValue<string>() is { } id) { _byId[id] = o; _all.Add(o); } }
            catch (JsonException) { /* skip a torn last line */ }
        }
    }

    public string Add(JsonObject run)
    {
        var id = Convert.ToHexString(Guid.NewGuid().ToByteArray(), 0, 5).ToLowerInvariant();
        run["id"] = id;
        run["ts"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_lock)
        {
            _byId[id] = run;
            _all.Add(run);
            File.AppendAllText(_file, run.ToJsonString() + Environment.NewLine);
        }
        return id;
    }

    public JsonObject? Get(string id) => _byId.TryGetValue(id, out var r) ? r : null;

    public List<JsonObject> Recent(string? room, int limit)
    {
        lock (_lock) return _all.Where(r => room == null || Str(r, "room") == room.ToUpperInvariant()).TakeLast(Math.Clamp(limit, 1, 500)).Reverse().ToList();
    }

    public object Report(string day, string? room, IEnumerable<Room> rooms, string? timeZoneId)
    {
        List<JsonObject> flights;
        lock (_lock)
            flights = _all.Where(r => Str(r, "day") == day && (room == null || Str(r, "room").Equals(room, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(r => Long(r, "ts")).ToList();

        var roomCounters = rooms.Where(r => room == null || r.Code.Equals(room, StringComparison.OrdinalIgnoreCase))
            .Select(r => r.DailyCounters(day, BoardDay.Resolve(timeZoneId))).Where(c => c != null).Select(c => c!).ToArray();
        var hours = new int[24];
        var timeZone = BoardDay.Resolve(timeZoneId);
        foreach (var flight in flights)
        {
            try { hours[TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(Long(flight, "ts")), timeZone).Hour]++; }
            catch (ArgumentOutOfRangeException) { }
        }

        var summitCount = flights.Count(r => Bool(r, "summit"));
        var busiestHour = flights.Count == 0 ? null : new
        {
            hour = $"{Array.IndexOf(hours, hours.Max()):D2}:00",
            flights = hours.Max()
        };
        var topFlyers = flights.GroupBy(r => Str(r, "name"), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(r => Int(r, "score")).First())
            .OrderByDescending(r => Int(r, "score")).Take(5)
            .Select(r => new { name = Str(r, "name"), score = Int(r, "score"), meters = Int(r, "meters"), layer = Int(r, "layer"), flights = flights.Count(f => Str(f, "name").Equals(Str(r, "name"), StringComparison.OrdinalIgnoreCase)) });
        var topWinds = flights.SelectMany(r => r["winds"]?.AsArray() ?? [])
            .OfType<JsonObject>()
            .GroupBy(w => Str(w, "name"), StringComparer.OrdinalIgnoreCase)
            .Select(g => new { name = Str(g.Last(), "name"), team = Str(g.Last(), "team"), total = g.Max(w => Int(w, "total")) })
            .OrderByDescending(w => w.total).Take(5);
        var crowdTotal = flights.Sum(r => Int(r, "crowd"));

        return new
        {
            day,
            room,
            timeZone = timeZone.Id,
            counterDataAvailable = roomCounters.Length > 0,
            counterNote = "Phone and interaction counters are held in memory and reset when the relay restarts.",
            summary = new
            {
                flights = flights.Count,
                uniqueFlyers = flights.Select(r => Str(r, "name")).Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                phonesJoined = roomCounters.Sum(c => c!.PhonesJoined),
                phonesOnline = roomCounters.Sum(c => c!.Online),
                peakCrowd = roomCounters.Length == 0 ? 0 : roomCounters.Max(c => c!.PeakCrowd),
                averageCrowdPerFlight = flights.Count == 0 ? 0 : (double)crowdTotal / flights.Count,
                drops = roomCounters.Sum(c => c!.Drops),
                calls = roomCounters.Sum(c => c!.Calls),
                summitRate = flights.Count == 0 ? 0 : (double)summitCount / flights.Count * 100,
                busiestHour
            },
            topFlyers,
            topWinds,
            flights = flights.Select(r => r.DeepClone()).ToArray()
        };
    }

    // Today's best flyers (best run per name) and best winds (latest day total per phone name).
    public object Top(string? room, string? boardDay = null)
    {
        var today = boardDay ?? BoardDay.For(DateTimeOffset.UtcNow, Environment.GetEnvironmentVariable("TZ"));
        List<JsonObject> day;
        lock (_lock) day = _all.Where(r => Str(r, "day") == today && (room == null || Str(r, "room") == room.ToUpperInvariant())).ToList();
        var flyers = day.GroupBy(r => Str(r, "name"))
            .Select(g => g.OrderByDescending(r => Int(r, "score")).First())
            .OrderByDescending(r => Int(r, "score")).Take(10)
            .Select(r => new { name = Str(r, "name"), score = Int(r, "score"), meters = Int(r, "meters"), layer = Int(r, "layer"), id = Str(r, "id") });
        var winds = day.SelectMany(r => r["winds"]?.AsArray() ?? [])
            .OfType<JsonObject>()
            .GroupBy(w => Str(w, "name"))
            .Select(g => new { name = g.Key, team = Str(g.Last(), "team"), total = g.Max(w => Int(w, "total")) })
            .OrderByDescending(w => w.total).Take(10);
        return new { flyers, winds, runs = day.Count };
    }

    static string Str(JsonObject o, string k) => o[k]?.GetValue<string>() ?? "";
    static int Int(JsonObject o, string k) => o[k] is JsonValue v && v.TryGetValue<int>(out var i) ? i : 0;
    static long Long(JsonObject o, string k) => o[k] is JsonValue v && v.TryGetValue<long>(out var i) ? i : 0;
    static bool Bool(JsonObject o, string k) => o[k] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
}

// The relay watches every flight live: take-off, the altitude the game reports four times a second, landing. A score
// is only accepted for a flight it watched, once, and never above what that flight reached or faster than the wisp
// can climb. The score must carry the one-time token the relay handed that booth screen at take-off, so nobody else
// can post for someone's flight. A browser game can't keep a long-lived secret, so a forger now has to fly a fake
// flight in real time and inside physics, one per room per flight, instead of posting a number.
sealed class FlightWatch
{
    // ponytail: metres per second averaged from take-off; real flights average 50-75 m/s, a burst peaks near 350 m/s.
    // UPDRAFT_MAX_CLIMB is the calibration knob.
    static double MaxClimb => double.TryParse(Environment.GetEnvironmentVariable("UPDRAFT_MAX_CLIMB"), System.Globalization.CultureInfo.InvariantCulture, out var v) && v > 0 ? v : 250;
    const int Slack = 300, ClaimWindowSeconds = 120;
    readonly Lock _gate = new();
    long _started;
    int _maxAlt, _endAlt = -1;
    bool _flying, _bad, _claimed = true;
    string _token = "";
    DateTime _ended;

    public bool InFlight { get { lock (_gate) return _flying; } }

    // Returns the new flight's token on take-off, else null.
    public string? Watch(string msg)
    {
        if (!msg.StartsWith("{\"t\":\"run_start\"") && !msg.StartsWith("{\"t\":\"state\"") && !msg.StartsWith("{\"t\":\"run_end\"")) return null;
        JsonNode? n;
        try { n = JsonNode.Parse(msg); } catch (JsonException) { return null; }
        var alt = n?["alt"] is JsonValue a && a.TryGetValue<int>(out var i) ? i : 0;
        lock (_gate)
        {
            switch (n?["t"]?.GetValue<string>())
            {
                case "run_start":
                    (_started, _maxAlt, _endAlt, _flying, _bad, _claimed) = (System.Diagnostics.Stopwatch.GetTimestamp(), 0, -1, true, false, false);
                    return _token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
                case "state" when _flying && n["phase"]?.GetValue<string>() == "run":
                    _bad |= !Reachable(alt);
                    _maxAlt = Math.Max(_maxAlt, alt);
                    break;
                case "run_end" when _flying:
                    _flying = false;
                    _bad |= !Reachable(alt) || alt > _maxAlt + Slack;
                    _endAlt = alt;
                    _ended = DateTime.UtcNow;
                    break;
            }
        }
        return null;
    }

    bool Reachable(int alt) => alt <= MaxClimb * System.Diagnostics.Stopwatch.GetElapsedTime(_started).TotalSeconds + Slack;

    // The game's POST for the flight that just landed: once, and no higher than the relay saw it fly.
    public bool Claim(JsonObject run)
    {
        var meters = run["meters"] is JsonValue m && m.TryGetValue<int>(out var v) ? v : 0;
        var token = run["token"] is JsonValue t && t.TryGetValue<string>(out var tv) ? tv : "";
        lock (_gate)
        {
            if (_token.Length == 0 || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(_token))) return false;
            if (_claimed || _bad || _endAlt < 0 || meters > _endAlt || DateTime.UtcNow - _ended > TimeSpan.FromSeconds(ClaimWindowSeconds)) return false;
            _claimed = true;
            return true;
        }
    }
}

class Room(string code)
{
    public readonly FlightWatch Flight = new();
    readonly ConcurrentDictionary<string, int> _keys = new(StringComparer.Ordinal);

    // A phone that drops and comes back (tunnel, locked screen, flaky Wi-Fi) keeps its id, so the game keeps its team,
    // energy and points. The key is a random token the phone keeps in localStorage; the newest connection wins, since a
    // phone's old socket often lingers half-open after it reconnects.
    public int IdFor(string key, Func<int> next) => key.Length < 16 ? next() : _keys.GetOrAdd(key, _ => next());

    readonly ConcurrentDictionary<string, DailyRoomCounters> _hours = new(StringComparer.Ordinal);
    public string Code { get; } = code;
    public DateTime Created { get; } = DateTime.UtcNow;
    public Conn? Game;
    public readonly ConcurrentDictionary<int, Phone> Phones = new();
    public int Runs, PhonesEver, PeakCrowd, Drops, Calls, OnlineEver;
    public string GameIp = "";

    // The screen that opened the room holds it with its own random key while it is live, so nobody who merely knows
    // the room code can push the booth screen out mid-flight. A closed or silent screen (a dead PC: a live one sends
    // its state several times a second) frees the room. Builds before v1.0.9 send no key and stay replaceable.
    string _screenKey = "";
    long _lastScreen;
    public void ScreenAlive() => Volatile.Write(ref _lastScreen, Environment.TickCount64);
    public bool ClaimScreen(string key)
    {
        lock (_keys)
        {
            var silentMs = int.TryParse(Environment.GetEnvironmentVariable("UPDRAFT_SCREEN_SILENT_MS"), out var ms) ? ms : 10_000;
            var live = Game != null && Environment.TickCount64 - Volatile.Read(ref _lastScreen) < silentMs;
            if (live && _screenKey.Length > 0 && !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(_screenKey))) return false;
            _screenKey = key;
            ScreenAlive();
            return true;
        }
    }

    public bool Demo;
    public long LastWave;
    // Rooms that never hosted a booth screen (a stale link, a typo, a scanner hitting /ws) are swept once they sit
    // empty, so a long-lived public relay can't fill up to MaxRooms and lock out the next booth. A room a screen
    // has flown keeps its daily counters for the report and is never swept.
    public bool HadGame;
    public long LastActive = Environment.TickCount64;
    public void Touch() => Volatile.Write(ref LastActive, Environment.TickCount64);
    public readonly ConcurrentDictionary<Conn, byte> Watchers = new();
    public void RecordOnline() { Interlocked.Increment(ref OnlineEver); Hour().Online(); }

    public void PhoneConnected()
    {
        Touch();
        Interlocked.Increment(ref PhonesEver);
        var crowd = Phones.Count;
        UpdatePeak(ref PeakCrowd, crowd);
        Hour().PhoneConnected(crowd);
    }

    public void RecordDrop() { Interlocked.Increment(ref Drops); Hour().Drop(); }
    public void RecordCall() { Interlocked.Increment(ref Calls); Hour().Call(); }

    // Counters are kept per UTC hour and summed into a day in the booth's own timezone, so a booth whose date differs
    // from the relay's (Los Angeles after 4 pm on a UTC host) still sees its phones.
    // ponytail: hour buckets, so a half-hour-offset zone (India) can put up to 30 min of events on the next day.
    public DailyRoomSnapshot? DailyCounters(string day, TimeZoneInfo timeZone)
    {
        var hours = _hours.Where(h => TimeZoneInfo.ConvertTime(
                DateTimeOffset.ParseExact(h.Key, "yyyy-MM-ddTHH", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal), timeZone)
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) == day).Select(h => h.Value.Snapshot()).ToList();
        return hours.Count == 0 ? null : new DailyRoomSnapshot(hours.Sum(h => h.PhonesJoined), hours.Max(h => h.PeakCrowd),
            hours.Sum(h => h.Drops), hours.Sum(h => h.Calls), hours.Sum(h => h.Online));
    }

    DailyRoomCounters Hour() =>
        _hours.GetOrAdd(DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH", CultureInfo.InvariantCulture), _ => new DailyRoomCounters());

    static void UpdatePeak(ref int location, int value)
    {
        var current = Volatile.Read(ref location);
        while (value > current)
        {
            var observed = Interlocked.CompareExchange(ref location, value, current);
            if (observed == current) return;
            current = observed;
        }
    }
}

record DailyRoomSnapshot(int PhonesJoined, int PeakCrowd, int Drops, int Calls, int Online);

class DailyRoomCounters
{
    int _phonesJoined, _peakCrowd, _drops, _calls, _online;

    public void PhoneConnected(int crowd)
    {
        Interlocked.Increment(ref _phonesJoined);
        var current = Volatile.Read(ref _peakCrowd);
        while (crowd > current)
        {
            var observed = Interlocked.CompareExchange(ref _peakCrowd, crowd, current);
            if (observed == current) break;
            current = observed;
        }
    }

    public void Drop() => Interlocked.Increment(ref _drops);
    public void Call() => Interlocked.Increment(ref _calls);
    public void Online() => Interlocked.Increment(ref _online);

    public DailyRoomSnapshot Snapshot() => new(
        Volatile.Read(ref _phonesJoined), Volatile.Read(ref _peakCrowd), Volatile.Read(ref _drops), Volatile.Read(ref _calls), Volatile.Read(ref _online));
}

class Phone(int id, Conn ws)
{
    public int Id { get; } = id;
    public Conn Ws { get; } = ws;
    public string Name = "", Team = "tail";
    public bool Joined, Online;
    public long LastDrop, LastPredict;

    // At most one message per `gapMs`.
    public bool AllowSlow(ref long last, int gapMs)
    {
        var now = Environment.TickCount64;
        if (now - last < gapMs) return false;
        last = now;
        return true;
    }
    long _msgStart;
    int _msgs;

    // Every message type together: extra ones are dropped, never kicked, so an eager thumb loses nothing it needs.
    public bool AllowMessage() => Allow(ref _msgStart, ref _msgs, 20);

    static bool Allow(ref long windowStart, ref int count, int perSecond)
    {
        var now = Environment.TickCount64;
        if (now - windowStart > 1000) { windowStart = now; count = 0; }
        return ++count <= perSecond;
    }
}

class Conn(WebSocket ws, TimeSpan? sendTimeout = null)
{
    // A phone on bad Wi-Fi may hold this many messages in flight; past that its copies are dropped (the next state frame
    // follows 250 ms later). A send stuck for longer than the timeout aborts the socket, and its loop cleans up.
    public const int MaxPending = 32;
    readonly TimeSpan _sendTimeout = sendTimeout ?? TimeSpan.FromSeconds(5);
    readonly SemaphoreSlim _lock = new(1, 1);
    int _pending;

    public async Task Send(string msg)
    {
        if (ws.State != WebSocketState.Open) return;
        await _lock.WaitAsync();
        try
        {
            if (ws.State != WebSocketState.Open) return;
            using var timeout = new CancellationTokenSource(_sendTimeout);
            await ws.SendAsync(Encoding.UTF8.GetBytes(msg), WebSocketMessageType.Text, true, timeout.Token);
        }
        catch (OperationCanceledException) { ws.Abort(); }
        catch (WebSocketException) { }
        catch (ObjectDisposedException) { }
        finally { _lock.Release(); }
    }

    // Fan-out: never wait on one phone, never queue without end.
    public void Post(string msg)
    {
        if (Interlocked.Increment(ref _pending) > MaxPending) { Interlocked.Decrement(ref _pending); return; }
        _ = Send(msg).ContinueWith(_ => Interlocked.Decrement(ref _pending), TaskScheduler.Default);
    }

    public async Task Close()
    {
        // A dead peer never answers the close: without the limit its replacement would wait here for good.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        try { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "replaced", timeout.Token); }
        catch (OperationCanceledException) { ws.Abort(); }
        catch (WebSocketException) { }
        catch (ObjectDisposedException) { }
    }

    public async IAsyncEnumerable<string> Receive()
    {
        var buf = new byte[4096];
        while (ws.State == WebSocketState.Open)
        {
            WebSocketReceiveResult r;
            var sb = new StringBuilder();
            try
            {
                do
                {
                    r = await ws.ReceiveAsync(buf, CancellationToken.None);
                    if (r.MessageType == WebSocketMessageType.Close) yield break;
                    sb.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                    if (sb.Length > 64_000) yield break; // game state frames are small; drop abusers
                } while (!r.EndOfMessage);
            }
            catch (WebSocketException) { yield break; }
            yield return sb.ToString();
        }
    }
}

public static class BoardDay
{
    public static TimeZoneInfo Resolve(string? timeZoneId)
    {
        var timeZone = TimeZoneInfo.Utc;
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            try { timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return timeZone;
    }

    public static string For(DateTimeOffset utcNow, string? timeZoneId) =>
        TimeZoneInfo.ConvertTime(utcNow, Resolve(timeZoneId)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

// Nicknames and callsigns show on the booth's big screen in front of a crowd.
// ponytail: a word list after leetspeak folding; spaced-out letters or look-alike characters still slip through.
static class Names
{
    static readonly string[] Anywhere = ["fuck", "shit", "cunt", "nigg", "bitch", "whore", "slut", "nazi", "hitler", "penis",
        "pussy", "porn", "twat", "wank", "retard", "faggot", "хуй", "хуе", "пизд", "ебат", "ебан", "бля", "шлюх", "сука", "пидор", "пидр"];
    static readonly string[] Whole = ["ass", "fuk", "fuc", "fck", "sex", "kkk", "nig", "fag", "cum", "dik", "tit", "xxx", "naz", "sht",
        "pns", "vag", "cok", "dick", "cock", "rape", "anal", "hoe"];

    public static bool Ok(string name)
    {
        var f = new string(name.ToLowerInvariant().Select(c => c switch
        {
            '0' => 'o', '1' or '!' => 'i', '3' => 'e', '4' or '@' => 'a', '5' or '$' => 's', '7' => 't', _ => c
        }).Where(char.IsLetter).ToArray());
        return !Whole.Contains(f) && !Anywhere.Any(f.Contains);
    }
}

public partial class Program { }
