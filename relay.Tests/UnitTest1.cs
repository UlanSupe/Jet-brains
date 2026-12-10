using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Updraft.Relay.Tests;

public sealed class RelayFactory : WebApplicationFactory<global::Program>
{
    public const string AdminPin = "2468";

    readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "updraft-relay-tests", Guid.NewGuid().ToString("N"));
    readonly string? _previousAdminPin = Environment.GetEnvironmentVariable("ADMIN_PIN");
    string _startupOutput = "";

    public string RunStorePath => Path.Combine(_contentRoot, "data", "runs.jsonl");
    public string StartupOutput => _startupOutput;

    public RelayFactory()
    {
        Directory.CreateDirectory(_contentRoot);
        CopyStaticFiles();
        Environment.SetEnvironmentVariable("ADMIN_PIN", AdminPin);
        Environment.SetEnvironmentVariable("UPDRAFT_MAX_CLIMB", "1000000000");   // tests fly in microseconds
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseContentRoot(_contentRoot);

    public new HttpClient CreateClient()
    {
        var originalOutput = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            return base.CreateClient();
        }
        finally
        {
            Console.SetOut(originalOutput);
            _startupOutput += output.ToString();
        }
    }

    void CopyStaticFiles()
    {
        var sourceRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "relay", "wwwroot"));
        var destinationRoot = Path.Combine(_contentRoot, "wwwroot");
        foreach (var source in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceRoot, source);
            if (relative.Equals("play", StringComparison.OrdinalIgnoreCase) || relative.StartsWith($"play{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)) continue;
            var destination = Path.Combine(destinationRoot, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(source, destination);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        Environment.SetEnvironmentVariable("ADMIN_PIN", _previousAdminPin);
        if (Directory.Exists(_contentRoot)) Directory.Delete(_contentRoot, true);
    }
}

public sealed class RelayIntegrationTests : IClassFixture<RelayFactory>, IDisposable
{
    readonly RelayFactory _factory;
    readonly HttpClient _client;

    public RelayIntegrationTests(RelayFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Phone_messages_are_stamped_and_stats_and_qr_are_available()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        using var phone = await ConnectPhoneAsync(room);

        using var welcome = await ReceiveJsonAsync(phone);
        Assert.Equal("welcome", welcome.RootElement.GetProperty("t").GetString());

        await SendJsonAsync(phone, new { t = "join", name = "A<l>ice", team = "storm" });
        using var joined = await ReceiveJsonAsync(game);
        var id = joined.RootElement.GetProperty("id").GetInt32();
        Assert.Equal("join", joined.RootElement.GetProperty("t").GetString());
        Assert.True(id > 0);
        Assert.Equal("Alice", joined.RootElement.GetProperty("name").GetString());
        Assert.Equal("storm", joined.RootElement.GetProperty("team").GetString());

        await SendJsonAsync(phone, new { t = "gust" });
        using var gust = await ReceiveJsonAsync(game);
        Assert.Equal("gust", gust.RootElement.GetProperty("t").GetString());
        Assert.Equal(id, gust.RootElement.GetProperty("id").GetInt32());
        Assert.Equal("Alice", gust.RootElement.GetProperty("name").GetString());
        Assert.Equal("storm", gust.RootElement.GetProperty("team").GetString());

        var stats = await WaitForRoomAsync(room, state => state.GetProperty("phonesNow").GetInt32() == 1);
        Assert.Equal(1, stats.GetProperty("phonesNow").GetInt32());

        using var qr = await _client.GetAsync($"/qr?room={room}");
        Assert.Equal(HttpStatusCode.OK, qr.StatusCode);
        Assert.Equal("image/png", qr.Content.Headers.ContentType?.MediaType);
        var png = await qr.Content.ReadAsByteArrayAsync();
        Assert.True(png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
    }

    [Fact]
    public async Task Card_plays_reach_the_game_checked_clamped_and_stamped()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        using var phone = await ConnectPhoneAsync(room);
        using var welcome = await ReceiveJsonAsync(phone);
        await SendJsonAsync(phone, new { t = "join", name = "Nova", team = "tail" });
        using var joined = await ReceiveJsonAsync(game);

        await SendJsonAsync(phone, new { t = "play", card = "squall", x = 1.0, y = 9.0 });   // a Storm card from a Tailwind phone
        await SendJsonAsync(phone, new { t = "play", card = "nuke", x = 1.0, y = 9.0 });
        await Task.Delay(260);
        await SendJsonAsync(phone, new { t = "play", card = "thermal", x = 99.0, y = 9.04 });

        using var play = await ReceiveJsonAsync(game);
        var root = play.RootElement;
        Assert.Equal("play", root.GetProperty("t").GetString());
        Assert.Equal("Nova", root.GetProperty("name").GetString());
        Assert.Equal("thermal", root.GetProperty("card").GetString());
        Assert.Equal(80, root.GetProperty("x").GetInt32());   // tenths, clamped to the playfield
        Assert.Equal(90, root.GetProperty("y").GetInt32());
    }

    [Fact]
    public async Task A_game_message_for_one_phone_reaches_only_that_phone()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        using var first = await ConnectPhoneAsync(room);
        using var firstWelcome = await ReceiveJsonAsync(first);
        using var second = await ConnectPhoneAsync(room);
        using var secondWelcome = await ReceiveJsonAsync(second);
        var id = firstWelcome.RootElement.GetProperty("id").GetInt32();

        await SendJsonAsync(game, new { t = "you", id, e = 7, pts = 15, ok = true });
        using var mine = await ReceiveJsonAsync(first);
        Assert.Equal("you", mine.RootElement.GetProperty("t").GetString());
        Assert.Equal(15, mine.RootElement.GetProperty("pts").GetInt32());
        Assert.False(await ReceivesWithinAsync(second, TimeSpan.FromMilliseconds(300)), "Another phone's message must not be broadcast.");
    }

    [Fact]
    public async Task Phone_gusts_are_limited_to_eight_per_second()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        using var phone = await ConnectPhoneAsync(room);
        using var welcome = await ReceiveJsonAsync(phone);

        await SendJsonAsync(phone, new { t = "join", name = "Gusty", team = "tail" });
        using var joined = await ReceiveJsonAsync(game);

        var timer = Stopwatch.StartNew();
        for (var i = 0; i < 12; i++) await SendJsonAsync(phone, new { t = "gust" });
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(1), "The gust burst must fit inside one rate-limit window.");

        for (var i = 0; i < 8; i++)
        {
            using var gust = await ReceiveJsonAsync(game);
            Assert.Equal("gust", gust.RootElement.GetProperty("t").GetString());
        }

        var stats = await WaitForRoomAsync(room, state => state.GetProperty("gusts").GetInt32() >= 8);
        Assert.Equal(8, stats.GetProperty("gusts").GetInt32());
    }

    [Fact]
    public async Task Phone_messages_beyond_twenty_a_second_are_dropped()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        using var phone = await ConnectPhoneAsync(room);
        using var welcome = await ReceiveJsonAsync(phone);

        await SendJsonAsync(phone, new { t = "join", name = "Spammy", team = "tail" });
        using var joined = await ReceiveJsonAsync(game);

        var timer = Stopwatch.StartNew();
        for (var i = 0; i < 40; i++) await SendJsonAsync(phone, new { t = "team", team = i % 2 == 0 ? "storm" : "tail" });
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(1), "The burst must fit inside one budget window.");

        for (var i = 0; i < 19; i++)
        {
            using var team = await ReceiveJsonAsync(game);
            Assert.Equal("team", team.RootElement.GetProperty("t").GetString());
        }
        Assert.False(await ReceivesWithinAsync(game, TimeSpan.FromMilliseconds(300)), "Messages past the 20/s budget must be dropped.");
    }

    [Fact]
    public async Task Phone_past_the_room_cap_is_told_the_booth_is_full()
    {
        var room = NewRoom();
        var phones = new List<WebSocket>();
        try
        {
            for (var i = 0; i < 300; i++)
            {
                var phone = await ConnectPhoneAsync(room);
                phones.Add(phone);
                using var welcome = await ReceiveJsonAsync(phone);
                Assert.Equal("welcome", welcome.RootElement.GetProperty("t").GetString());
            }

            using (var extra = await ConnectPhoneAsync(room))
                await AssertFullAsync(extra);

            await phones[0].CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "left the line", CancellationToken.None);
            await WaitForRoomAsync(room, state => state.GetProperty("phonesNow").GetInt32() == 299);
            using var next = await ConnectPhoneAsync(room);
            using var nextWelcome = await ReceiveJsonAsync(next);
            Assert.Equal("welcome", nextWelcome.RootElement.GetProperty("t").GetString());
        }
        finally
        {
            foreach (var phone in phones) phone.Dispose();
        }
    }

    [Fact]
    public async Task New_rooms_past_the_relay_cap_are_refused_but_a_game_still_gets_in()
    {
        using var factory = new RelayFactory();
        using var client = factory.CreateClient();
        var phones = new List<WebSocket>();
        try
        {
            for (var i = 0; i < 100; i++)
            {
                var phone = await factory.Server.CreateWebSocketClient().ConnectAsync(new Uri($"ws://localhost/ws?room={NewRoom()}"), CancellationToken.None);
                phones.Add(phone);
                using var welcome = await ReceiveJsonAsync(phone);
                Assert.Equal("welcome", welcome.RootElement.GetProperty("t").GetString());
            }

            using (var refused = await factory.Server.CreateWebSocketClient().ConnectAsync(new Uri($"ws://localhost/ws?room={NewRoom()}"), CancellationToken.None))
                await AssertFullAsync(refused);

            var boothRoom = NewRoom();
            using var game = await factory.Server.CreateWebSocketClient().ConnectAsync(new Uri($"ws://localhost/ws?room={boothRoom}&role=game"), CancellationToken.None);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (true)
            {
                var stats = await client.GetFromJsonAsync<JsonElement>("/stats", timeout.Token);
                if (stats.EnumerateArray().Any(r => r.GetProperty("room").GetString() == boothRoom && r.GetProperty("online").GetBoolean())) break;
                await Task.Delay(20, timeout.Token);
            }
        }
        finally
        {
            foreach (var phone in phones) phone.Dispose();
        }
    }

    [Fact]
    public async Task Dashboard_route_serves_the_dashboard_page()
    {
        using var response = await _client.GetAsync("/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<html", html.ToLowerInvariant());
        Assert.Contains("Download report", html);
    }

    [Fact]
    public void Configured_admin_pin_is_not_written_to_startup_output()
    {
        Assert.DoesNotContain(RelayFactory.AdminPin, _factory.StartupOutput);
    }

    [Fact]
    public async Task Runs_require_a_live_game_socket_and_are_stored_when_accepted()
    {
        var room = NewRoom();
        using (var game = await ConnectGameAsync(room))
        {
            await CloseGameAsync(game, room);
        }

        var run = new { room, name = "Pilot", day = "2030-01-01", score = 420, meters = 123, layer = 1 };
        using var forbidden = await PostRunAsync(run);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        using var liveGame = await ConnectGameAsync(room);
        await FlyAsync(liveGame, room, 123);
        using var accepted = await PostRunAsync(run);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);

        using var acceptedBody = await JsonDocument.ParseAsync(await accepted.Content.ReadAsStreamAsync());
        var id = acceptedBody.RootElement.GetProperty("id").GetString();
        Assert.False(string.IsNullOrWhiteSpace(id));

        using var stored = await _client.GetAsync($"/api/run/{id}");
        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
        using var storedBody = await JsonDocument.ParseAsync(await stored.Content.ReadAsStreamAsync());
        Assert.Equal(id, storedBody.RootElement.GetProperty("id").GetString());
        Assert.Equal("Pilot", storedBody.RootElement.GetProperty("name").GetString());
        Assert.True(File.Exists(_factory.RunStorePath));
    }

    [Fact]
    public async Task Only_a_flight_the_relay_watched_live_can_post_its_score_once()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        var run = new { room, name = "Ace", score = 1200, meters = 900, layer = 2 };

        using (var unwatched = await PostRunAsync(run))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, unwatched.StatusCode);

        await FlyAsync(game, room, 400);
        using (var higher = await PostRunAsync(run))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, higher.StatusCode);   // claims more than the flight reached

        await FlyAsync(game, room, 900);
        using (var real = await PostRunAsync(run))
            Assert.Equal(HttpStatusCode.OK, real.StatusCode);
        using (var again = await PostRunAsync(run))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, again.StatusCode);   // one card per flight

        // Someone else posting for this booth's flight, without the token the relay gave the booth screen.
        await FlyAsync(game, room, 900);
        var stolen = _token;
        _token = "0123456789ABCDEF0123456789ABCDEF";
        using (var thief = await PostRunAsync(new { room, name = "Thief", score = 1200, meters = 900, layer = 2 }))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, thief.StatusCode);
        _token = stolen;
        using (var owner = await PostRunAsync(run))
            Assert.Equal(HttpStatusCode.OK, owner.StatusCode);

        // A flight that reports more at the end than it ever showed while flying.
        await FlyAsync(game, room, 100, landAt: 5400);
        using (var jump = await PostRunAsync(new { room, name = "Ace", score = 7000, meters = 5400, layer = 9, summit = true }))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, jump.StatusCode);
    }

    [Fact]
    public async Task A_flight_that_climbs_faster_than_the_wisp_can_fly_is_refused()
    {
        var old = Environment.GetEnvironmentVariable("UPDRAFT_MAX_CLIMB");
        Environment.SetEnvironmentVariable("UPDRAFT_MAX_CLIMB", "250");
        try
        {
            var room = NewRoom();
            using var game = await ConnectGameAsync(room);
            await FlyAsync(game, room, 5400);   // the whole sky in a few milliseconds
            using var forged = await PostRunAsync(new { room, name = "Bot", score = 7000, meters = 5400, layer = 9, summit = true });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, forged.StatusCode);

            await FlyAsync(game, room, 200);   // a slow start is fine
            using var real = await PostRunAsync(new { room, name = "Bot", score = 250, meters = 200, layer = 1 });
            Assert.Equal(HttpStatusCode.OK, real.StatusCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable("UPDRAFT_MAX_CLIMB", old);
        }
    }

    [Fact]
    public async Task A_phone_that_reconnects_keeps_its_id_even_before_its_old_socket_closes()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        var key = Guid.NewGuid().ToString("N");
        using var phone = await ConnectPhoneAsync(room, key);
        using var welcome = await ReceiveJsonAsync(phone);
        var id = welcome.RootElement.GetProperty("id").GetInt32();
        await SendJsonAsync(phone, new { t = "join", name = "Tunnel", team = "storm" });
        using (var joined = await ReceiveJsonAsync(game)) Assert.Equal(id, joined.RootElement.GetProperty("id").GetInt32());

        // The phone comes back while its old socket still looks open, then the old one finally drops.
        using var back = await ConnectPhoneAsync(room, key);
        using var again = await ReceiveJsonAsync(back);
        Assert.Equal(id, again.RootElement.GetProperty("id").GetInt32());
        await phone.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "old socket", CancellationToken.None);
        await SendJsonAsync(back, new { t = "join", name = "Tunnel", team = "storm" });
        using (var rejoined = await ReceiveJsonAsync(game))
        {
            Assert.Equal("join", rejoined.RootElement.GetProperty("t").GetString());   // no "leave" for the live phone
            Assert.Equal(id, rejoined.RootElement.GetProperty("id").GetInt32());
        }
        await WaitForRoomAsync(room, r => r.GetProperty("phonesNow").GetInt32() == 1);

        using var stranger = await ConnectPhoneAsync(room, Guid.NewGuid().ToString("N"));
        using var other = await ReceiveJsonAsync(stranger);
        Assert.NotEqual(id, other.RootElement.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Join_link_sends_a_second_window_to_the_newest_game_screen()
    {
        var older = NewRoom();
        var newer = NewRoom();
        using var first = await ConnectGameAsync(older);
        await WaitForRoomAsync(older, r => r.GetProperty("online").GetBoolean());
        using var second = await ConnectGameAsync(newer);
        await WaitForRoomAsync(newer, r => r.GetProperty("online").GetBoolean());

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        using var join = await client.GetAsync("/join");
        Assert.Equal(HttpStatusCode.Redirect, join.StatusCode);
        Assert.Equal($"/?room={newer}", join.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Runs_no_real_flight_could_produce_are_refused()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        object[] impossible =
        [
            new { room, name = "Huge", score = 999_999, meters = 4000, layer = 7 },
            new { room, name = "Space", score = 9000, meters = 99_999, layer = 9 },
            new { room, name = "Jump", score = 300, meters = 100, layer = 9 },
            new { room, name = "Top", score = 300, meters = 100, layer = 1, summit = true },
            new { room, name = "Style", score = 300, meters = 100, layer = 1, style = 50_000 },
            new { room, name = "Text", score = "lots", meters = 100, layer = 1 },
            new { room, name = "Minus", score = -5, meters = 100, layer = 1 }
        ];
        await FlyAsync(game, room, 5400);
        foreach (var run in impossible)
        {
            using var refused = await PostRunAsync(run);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        }

        // A summit flight on Storm Season with a big style haul is still a real flight.
        using var summit = await PostRunAsync(new { room, name = "Ace", score = 6750 + 4200 + 3000, meters = 5400, layer = 9, summit = true, style = 4200 });
        Assert.Equal(HttpStatusCode.OK, summit.StatusCode);
    }

    [Fact]
    public async Task Report_summarizes_selected_day_and_room_flights_and_daily_counters()
    {
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        using var phone = await ConnectPhoneAsync(room);
        using var welcome = await ReceiveJsonAsync(phone);
        await SendJsonAsync(phone, new { t = "join", name = "Wind One", team = "tail" });
        using (var joined = await ReceiveJsonAsync(game)) Assert.Equal("join", joined.RootElement.GetProperty("t").GetString());

        await SendJsonAsync(phone, new { t = "gust" });
        using (var gust = await ReceiveJsonAsync(game)) Assert.Equal("gust", gust.RootElement.GetProperty("t").GetString());
        await SendJsonAsync(phone, new { t = "vote", vid = 1, opt = 0 });
        using (var vote = await ReceiveJsonAsync(game)) Assert.Equal("vote", vote.RootElement.GetProperty("t").GetString());
        await SendJsonAsync(phone, new { t = "react", r = "fire" });
        using (var reaction = await ReceiveJsonAsync(game)) Assert.Equal("react", reaction.RootElement.GetProperty("t").GetString());
        await Task.Delay(1100);
        await SendJsonAsync(phone, new { t = "special" });
        using (var special = await ReceiveJsonAsync(game)) Assert.Equal("special", special.RootElement.GetProperty("t").GetString());

        var day = BoardDay.For(DateTimeOffset.UtcNow, Environment.GetEnvironmentVariable("TZ"));
        var flights = new object[]
        {
            new { room, name = "Ada", day, score = 100, meters = 5400, layer = 9, summit = true, crowd = 2, winds = new[] { new { name = "Juniper", team = "tail", total = 10 } } },
            new { room, name = "Bea", day, score = 80, meters = 80, layer = 1, summit = false, crowd = 4, winds = new[] { new { name = "Juniper", team = "tail", total = 12 }, new { name = "Stormy", team = "storm", total = 5 } } },
            new { room, name = "ada", day, score = 150, meters = 150, layer = 1, summit = false, crowd = 6, winds = new[] { new { name = "Juniper", team = "tail", total = 15 } } }
        };
        foreach (var flight in flights)
        {
            await FlyAsync(game, room, (int)flight.GetType().GetProperty("meters")!.GetValue(flight)!);
            using var saved = await PostRunAsync(flight);
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        }

        using var response = await _client.GetAsync($"/api/report?day={day}&room={room}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var report = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = report.RootElement;
        var summary = root.GetProperty("summary");
        Assert.Equal(day, root.GetProperty("day").GetString());
        Assert.Equal(room, root.GetProperty("room").GetString());
        Assert.True(root.GetProperty("counterDataAvailable").GetBoolean());
        Assert.Equal(3, summary.GetProperty("flights").GetInt32());
        Assert.Equal(2, summary.GetProperty("uniqueFlyers").GetInt32());
        Assert.Equal(1, summary.GetProperty("phonesJoined").GetInt32());
        Assert.Equal(1, summary.GetProperty("peakCrowd").GetInt32());
        Assert.Equal(4, summary.GetProperty("averageCrowdPerFlight").GetDouble());
        Assert.Equal(1, summary.GetProperty("gusts").GetInt32());
        Assert.Equal(1, summary.GetProperty("votes").GetInt32());
        Assert.Equal(1, summary.GetProperty("reactions").GetInt32());
        Assert.Equal(1, summary.GetProperty("specials").GetInt32());
        Assert.Equal(100d / 3, summary.GetProperty("summitRate").GetDouble(), 8);
        Assert.Equal(3, summary.GetProperty("busiestHour").GetProperty("flights").GetInt32());
        Assert.Equal(3, root.GetProperty("flights").GetArrayLength());
        Assert.Equal("ada", root.GetProperty("topFlyers")[0].GetProperty("name").GetString());
        Assert.Equal("Juniper", root.GetProperty("topWinds")[0].GetProperty("name").GetString());
        Assert.Equal(15, root.GetProperty("topWinds")[0].GetProperty("total").GetInt32());

        using var otherRoom = await _client.GetAsync($"/api/report?day={day}&room=OTHER");
        using var emptyReport = await JsonDocument.ParseAsync(await otherRoom.Content.ReadAsStreamAsync());
        Assert.Equal(0, emptyReport.RootElement.GetProperty("summary").GetProperty("flights").GetInt32());
        Assert.False(emptyReport.RootElement.GetProperty("counterDataAvailable").GetBoolean());

        using var invalidDay = await _client.GetAsync("/api/report?day=not-a-date");
        Assert.Equal(HttpStatusCode.BadRequest, invalidDay.StatusCode);
    }

    [Fact]
    public async Task Admin_requires_pin_valid_commands_and_sanitizes_announcement_text()
    {
        var room = NewRoom();
        using (var game = await ConnectGameAsync(room))
        {
            using var wrongPin = await _client.PostAsJsonAsync("/api/admin", new { pin = "wrong", cmd = "announce", room });
            Assert.Equal(HttpStatusCode.Unauthorized, wrongPin.StatusCode);

            using var unknownCommand = await _client.PostAsJsonAsync("/api/admin", new { pin = RelayFactory.AdminPin, cmd = "unknown", room });
            Assert.Equal(HttpStatusCode.BadRequest, unknownCommand.StatusCode);

            await CloseGameAsync(game, room);
        }

        using var offline = await _client.PostAsJsonAsync("/api/admin", new { pin = RelayFactory.AdminPin, cmd = "announce", room });
        Assert.Equal(HttpStatusCode.NotFound, offline.StatusCode);

        using var liveGame = await ConnectGameAsync(room);
        var input = "<b>" + new string('x', 70) + "</b>";
        using var announced = await _client.PostAsJsonAsync("/api/admin", new { pin = RelayFactory.AdminPin, cmd = "announce", room, text = input });
        Assert.Equal(HttpStatusCode.OK, announced.StatusCode);

        using var message = await ReceiveJsonAsync(liveGame);
        Assert.Equal("admin", message.RootElement.GetProperty("t").GetString());
        var text = message.RootElement.GetProperty("text").GetString() ?? string.Empty;
        Assert.Equal(60, text.Length);
        Assert.Equal("b" + new string('x', 59), text);
        Assert.DoesNotContain('<', text);
        Assert.DoesNotContain('>', text);
    }

    [Fact]
    public async Task Top_endpoint_uses_the_configured_timezone_for_the_daily_board()
    {
        var oldTimeZone = Environment.GetEnvironmentVariable("TZ");
        const string timeZoneId = "America/Los_Angeles";
        Environment.SetEnvironmentVariable("TZ", timeZoneId);
        try
        {
            var room = NewRoom();
            using var game = await ConnectGameAsync(room);
            var day = BoardDay.For(DateTimeOffset.UtcNow, timeZoneId);
            await FlyAsync(game, room, 0);
            using var saved = await PostRunAsync(new { room, name = "Timezone", day, score = 50 });
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

            using var top = await _client.GetAsync($"/api/top?room={room}");
            using var board = await JsonDocument.ParseAsync(await top.Content.ReadAsStreamAsync());
            Assert.Equal(1, board.RootElement.GetProperty("runs").GetInt32());
            Assert.Equal("Timezone", board.RootElement.GetProperty("flyers")[0].GetProperty("name").GetString());
        }
        finally
        {
            Environment.SetEnvironmentVariable("TZ", oldTimeZone);
        }
    }

    [Fact]
    public async Task Report_counts_phones_on_the_booth_day_not_the_relay_day()
    {
        // The relay runs on UTC; a booth in another timezone is often on another date (Los Angeles after 4 pm).
        // Pick a zone whose date differs from UTC right now, so the old relay-day counters would read zero.
        var tz = DateTimeOffset.UtcNow.Hour >= 10 ? "Pacific/Kiritimati" : "Etc/GMT+12";
        var boothDay = BoardDay.For(DateTimeOffset.UtcNow, tz);
        Assert.NotEqual(BoardDay.For(DateTimeOffset.UtcNow, null), boothDay);
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        using var phone = await ConnectPhoneAsync(room);
        await SendJsonAsync(phone, new { t = "join", name = "Late", team = "tail" });
        using (var join = await ReceiveJsonAsync(game)) Assert.Equal("join", join.RootElement.GetProperty("t").GetString());

        using var response = await _client.GetAsync($"/api/report?day={boothDay}&room={room}&tz={Uri.EscapeDataString(tz)}");
        using var report = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(report.RootElement.GetProperty("counterDataAvailable").GetBoolean());
        Assert.Equal(1, report.RootElement.GetProperty("summary").GetProperty("phonesJoined").GetInt32());
    }

    [Fact]
    public async Task Top_endpoint_uses_the_booth_day_when_given()
    {
        // The game stamps runs with the booth PC's local date, which can differ from the relay's TZ day.
        var room = NewRoom();
        using var game = await ConnectGameAsync(room);
        await FlyAsync(game, room, 0);
        using var saved = await PostRunAsync(new { room, name = "Evening", day = "2030-06-01", score = 70 });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        using var top = await _client.GetAsync($"/api/top?room={room}&day=2030-06-01");
        using var board = await JsonDocument.ParseAsync(await top.Content.ReadAsStreamAsync());
        Assert.Equal(1, board.RootElement.GetProperty("runs").GetInt32());
        Assert.Equal("Evening", board.RootElement.GetProperty("flyers")[0].GetProperty("name").GetString());

        using var invalid = await _client.GetAsync($"/api/top?room={room}&day=tomorrow");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Theory]
    [InlineData("America/Los_Angeles", "2025-12-31")]
    [InlineData("Asia/Tokyo", "2026-01-01")]
    public void Board_day_uses_the_configured_timezone(string timeZoneId, string expected)
    {
        var utcNow = new DateTimeOffset(2026, 1, 1, 0, 30, 0, TimeSpan.Zero);
        Assert.Equal(expected, BoardDay.For(utcNow, timeZoneId));
    }

    [Fact]
    public void Board_day_falls_back_to_utc_when_timezone_is_missing_or_invalid()
    {
        var utcNow = new DateTimeOffset(2026, 1, 1, 0, 30, 0, TimeSpan.Zero);
        Assert.Equal("2026-01-01", BoardDay.For(utcNow, null));
        Assert.Equal("2026-01-01", BoardDay.For(utcNow, ""));
        Assert.Equal("2026-01-01", BoardDay.For(utcNow, "Not/A_Timezone"));
    }

    async Task<WebSocket> ConnectGameAsync(string room) =>
        await _factory.Server.CreateWebSocketClient().ConnectAsync(new Uri($"ws://localhost/ws?room={room}&role=game"), CancellationToken.None);

    string _token = "";

    // The game's side of one flight, as the relay sees it: take-off (the relay answers with the flight's token),
    // a climb, landing. Later PostRunAsync calls carry that token, as the game does.
    async Task FlyAsync(WebSocket game, string room, int meters, int? landAt = null)
    {
        var before = (await WaitForRoomAsync(room, _ => true)).GetProperty("runs").GetInt32();
        await SendJsonAsync(game, new { t = "run_start", player = "Test" });
        while (true)
        {
            using var m = await ReceiveJsonAsync(game);
            if (m.RootElement.GetProperty("t").GetString() != "flight") continue;
            _token = m.RootElement.GetProperty("token").GetString()!;
            break;
        }
        await SendJsonAsync(game, new { t = "state", phase = "run", alt = meters });
        await SendJsonAsync(game, new { t = "run_end", verdict = "tail", player = "Test", alt = landAt ?? meters });
        await WaitForRoomAsync(room, r => r.GetProperty("runs").GetInt32() > before);
    }

    Task<HttpResponseMessage> PostRunAsync(object run)
    {
        var body = JsonSerializer.SerializeToNode(run)!.AsObject();
        body["token"] = _token;
        return _client.PostAsJsonAsync("/api/run", body);
    }

    async Task<WebSocket> ConnectPhoneAsync(string room, string key) =>
        await _factory.Server.CreateWebSocketClient().ConnectAsync(new Uri($"ws://localhost/ws?room={room}&key={key}"), CancellationToken.None);

    async Task<WebSocket> ConnectPhoneAsync(string room) =>
        await _factory.Server.CreateWebSocketClient().ConnectAsync(new Uri($"ws://localhost/ws?room={room}"), CancellationToken.None);

    async Task<JsonElement> WaitForRoomAsync(string room, Func<JsonElement, bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (true)
        {
            using var response = await _client.GetAsync("/stats", timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token);
            foreach (var state in document.RootElement.EnumerateArray())
            {
                if (state.GetProperty("room").GetString() == room && condition(state)) return state.Clone();
            }
            await Task.Delay(20, timeout.Token);
        }
    }

    async Task CloseGameAsync(WebSocket game, string room)
    {
        await game.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "test complete", CancellationToken.None);
        await WaitForRoomAsync(room, state => !state.GetProperty("online").GetBoolean());
    }

    static async Task SendJsonAsync(WebSocket socket, object message)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(message);
        await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    static async Task<JsonDocument> ReceiveJsonAsync(WebSocket socket)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(new ArraySegment<byte>(chunk), timeout.Token);
            if (result.MessageType == WebSocketMessageType.Close) throw new InvalidOperationException("The relay closed the WebSocket unexpectedly.");
            buffer.Write(chunk, 0, result.Count);
        } while (!result.EndOfMessage);
        return JsonDocument.Parse(buffer.ToArray());
    }

    static async Task AssertFullAsync(WebSocket socket)
    {
        using var full = await ReceiveJsonAsync(socket);
        Assert.Equal("full", full.RootElement.GetProperty("t").GetString());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var closing = await socket.ReceiveAsync(new ArraySegment<byte>(new byte[64]), timeout.Token);
        Assert.Equal(WebSocketMessageType.Close, closing.MessageType);
    }

    static async Task<bool> ReceivesWithinAsync(WebSocket socket, TimeSpan wait)
    {
        using var timeout = new CancellationTokenSource(wait);
        try
        {
            await socket.ReceiveAsync(new ArraySegment<byte>(new byte[4096]), timeout.Token);
            return true;
        }
        catch (OperationCanceledException) { return false; }
    }

    static string NewRoom() => "R" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant();

    public void Dispose() => _client.Dispose();
}

public sealed class ConnTests
{
    // A phone on dead Wi-Fi: every send hangs until the relay gives up on it.
    sealed class StuckSocket : WebSocket
    {
        WebSocketState _state = WebSocketState.Open;
        public int SendCalls;
        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override WebSocketState State => _state;
        public override string? SubProtocol => null;
        public override void Abort() => _state = WebSocketState.Aborted;
        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override void Dispose() { }
        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) => Task.Delay(Timeout.Infinite, cancellationToken).ContinueWith(_ => new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));
        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref SendCalls);
            return Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }

    [Fact]
    public async Task Post_never_waits_on_a_phone_that_stops_reading()
    {
        var socket = new StuckSocket();
        var conn = new Conn(socket, TimeSpan.FromMilliseconds(200));

        var timer = Stopwatch.StartNew();
        for (var i = 0; i < 100; i++) conn.Post("""{"t":"state"}""");
        Assert.True(timer.Elapsed < TimeSpan.FromMilliseconds(100), "Posting must not wait for the phone.");

        var deadline = Stopwatch.StartNew();
        while (socket.State != WebSocketState.Aborted && deadline.Elapsed < TimeSpan.FromSeconds(2)) await Task.Delay(20);
        Assert.Equal(WebSocketState.Aborted, socket.State);
        await Task.Delay(100);
        Assert.Equal(1, socket.SendCalls);
    }
}
