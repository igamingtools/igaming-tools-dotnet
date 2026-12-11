using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace IGamingTools.Tests
{
    public sealed class ClientTests
    {
        private const string Key = "test-key-123";
        private readonly FakeHandler _fake = new();
        private readonly IGamingToolsClient _client;

        public ClientTests()
        {
            _client = new IGamingToolsClient(" " + Key + " ", new HttpClient(_fake), "https://api.example/api/v1/");
        }

        private string Url => _fake.Last.RequestUri!.ToString();

        [Fact]
        public async Task SearchSlotsSendsFiltersAndParsesPage()
        {
            _fake.Json(@"{""next"":""https://i-gaming.tools/api/v1/slots/?cursor=cD0xMjM%3D&search=bass"",""previous"":null,
              ""results"":[{""slug"":""big-bass"",""name"":""Big Bass"",""provider"":{""slug"":""pragmatic-play"",""name"":""Pragmatic Play""},
              ""game_category"":""video_slot"",""rtp_default"":""96.71"",""volatility"":""high"",""max_win"":2100,""mechanic"":""lines"",
              ""release_date"":null,""demo_url"":null,""updated_at"":""2026-01-01T00:00:00Z"",""trend"":""up""}]}");

            var page = await _client.SearchSlotsAsync(new SlotSearchParams
            {
                Search = "bass", Provider = "pragmatic-play", HasBonusBuy = true, RtpMin = 96, RtpMax = 96.5,
                Volatility = "high", Ordering = "-release_date", PageSize = 10, Cursor = "abc",
            });

            Assert.Equal(
                "https://api.example/api/v1/slots/?search=bass&provider=pragmatic-play&volatility=high&has_bonus_buy=true" +
                "&rtp_min=96&rtp_max=96.5&ordering=-release_date&page_size=10&cursor=abc", Url);
            Assert.Equal("cD0xMjM=", page.NextCursor);
            var s = Assert.Single(page.Results);
            Assert.Equal("big-bass", s.Slug);
            Assert.Equal("Pragmatic Play", s.Provider!.Name);
            Assert.Equal("96.71", s.RtpDefault);
            Assert.Equal(2100, s.MaxWin);
            Assert.Null(s.ReleaseDate);
            Assert.Equal("up", s.Raw.GetProperty("trend").GetString());
        }

        [Fact]
        public async Task EmptyParamsAreDroppedAndFalseIsSent()
        {
            _fake.Json(@"{""next"":null,""previous"":null,""results"":[]}");
            var page = await _client.SearchSlotsAsync(new SlotSearchParams { Search = "", Provider = null, HasBonusBuy = false });
            Assert.Equal("https://api.example/api/v1/slots/?has_bonus_buy=false", Url);
            Assert.Empty(page.Results);
            Assert.Null(page.NextCursor);
        }

        [Fact]
        public async Task NullParamsSendNoQuery()
        {
            _fake.Json(@"{""next"":null,""results"":[]}");
            await _client.SearchSlotsAsync();
            Assert.Equal("https://api.example/api/v1/slots/", Url);
        }

        [Fact]
        public async Task ValuesAreEscaped()
        {
            _fake.Json(@"{""next"":null,""results"":[]}");
            await _client.ListProvidersAsync(new BrandListParams { Country = "Isle of Man", Search = "a&b=c" });
            Assert.Equal("https://api.example/api/v1/providers/?search=a%26b%3Dc&country=Isle%20of%20Man", _fake.Last.RequestUri!.AbsoluteUri);
        }

        [Fact]
        public async Task SendsAuthAcceptAndUserAgentHeaders()
        {
            _fake.Json(@"{""next"":null,""results"":[]}");
            await _client.ListRegulatorsAsync();
            var h = _fake.Last.Headers;
            Assert.Equal("Token " + Key, h.GetValues("Authorization").Single());
            Assert.Equal("application/json", h.GetValues("Accept").Single());
            Assert.Equal("igaming-tools-dotnet/" + IGamingToolsClient.Version, string.Join(" ", h.GetValues("User-Agent")));
            Assert.Equal(HttpMethod.Get, _fake.Last.Method);
        }

        [Fact]
        public async Task GetSlotUnwrapsData()
        {
            _fake.Json(@"{""data"":{""slug"":""big-bass"",""name"":""Big Bass"",""provider"":{""slug"":""pp"",""name"":""PP""},""rtp_default"":""96.50"",
              ""rtp_variants"":[{""rtp"":""96.50"",""variant"":""default"",""condition_note"":"""",""is_default"":true},{""rtp"":""94.00"",""variant"":""94"",""is_default"":false}],
              ""reels"":5,""rows"":3,""has_bonus_buy"":""yes"",""bonus_buys"":[{""label"":""Free Spins"",""cost"":""100.00""}],
              ""themes"":[{""slug"":""fishing"",""name"":""Fishing""}],""features"":[],""status"":""active""},
              ""spec_sheet"":{""source"":""x""},""assets"":{""icon"":null}}");

            var d = await _client.GetSlotAsync(" /big-bass/ ");

            Assert.Equal("https://api.example/api/v1/slots/big-bass/", Url);
            Assert.Equal("big-bass", d.Slug);
            Assert.Equal("PP", d.Provider!.Name);
            Assert.Equal(2, d.RtpVariants.Count);
            Assert.True(d.RtpVariants[0].IsDefault);
            Assert.Equal("94.00", d.RtpVariants[1].Rtp);
            Assert.Equal(5, d.Reels);
            Assert.Equal(3, d.Rows);
            Assert.Equal("yes", d.HasBonusBuy);
            Assert.Equal("active", d.Raw.GetProperty("status").GetString());
            Assert.Equal("100.00", d.Raw.GetProperty("bonus_buys")[0].GetProperty("cost").GetString());
            Assert.False(d.Raw.TryGetProperty("data", out _));
            Assert.Equal("x", d.SpecSheet!.Value.GetProperty("source").GetString());
            Assert.Equal(JsonValueKind.Object, d.Assets!.Value.ValueKind);
        }

        [Fact]
        public async Task GetSlotWithoutEnvelopeUsesRoot()
        {
            _fake.Json(@"{""slug"":""s"",""name"":""S""}");
            var d = await _client.GetSlotAsync("s");
            Assert.Equal("S", d.Name);
            Assert.Null(d.SpecSheet);
            Assert.Empty(d.RtpVariants);
        }

        [Fact]
        public async Task GetSlotEscapesSlug()
        {
            _fake.Json(@"{""data"":{""slug"":""a b""}}");
            await _client.GetSlotAsync("a b");
            Assert.Equal("https://api.example/api/v1/slots/a%20b/", _fake.Last.RequestUri!.AbsoluteUri);
        }

        [Fact]
        public async Task ListProvidersParsesBrands()
        {
            _fake.Json(@"{""next"":""https://i-gaming.tools/api/v1/providers/?cursor=cD00ODY%3D"",""previous"":null,
              ""results"":[{""slug"":""netent"",""kind"":""slot_provider"",""name"":""NetEnt"",""aliases"":[""Net Entertainment""],""news_count"":12}]}");
            var page = await _client.ListProvidersAsync(new BrandListParams { Country = "Malta", PageSize = 50 });
            Assert.Equal("https://api.example/api/v1/providers/?country=Malta&page_size=50", Url);
            Assert.Equal("cD00ODY=", page.NextCursor);
            var b = Assert.Single(page.Results);
            Assert.Equal("NetEnt", b.Name);
            Assert.Equal(new[] { "Net Entertainment" }, b.Aliases);
            Assert.Equal(12, b.NewsCount);
        }

        [Fact]
        public async Task GetProviderParsesProfile()
        {
            _fake.Json(@"{""slug"":""netent"",""kind"":""slot_provider"",""name"":""NetEnt"",""aliases"":[],""tagline"":""t"",
              ""counts"":{""slots"":3,""jobs"":0,""news"":1,""team"":0,""has_demand"":false},""firmographics"":{""hq"":""Stockholm""},
              ""verified_at"":""2026-01-01"",""updated_at"":""2026-02-01""}");
            var p = await _client.GetProviderAsync("netent");
            Assert.Equal("https://api.example/api/v1/providers/netent/", Url);
            Assert.Equal("NetEnt", p.Name);
            Assert.Equal("t", p.Tagline);
            Assert.Equal("Stockholm", p.Raw.GetProperty("firmographics").GetProperty("hq").GetString());
            Assert.Equal(3, p.Raw.GetProperty("counts").GetProperty("slots").GetInt32());
        }

        [Fact]
        public async Task ListRegulatorsParsesBrands()
        {
            _fake.Json(@"{""next"":null,""previous"":null,""results"":[{""slug"":""mga"",""kind"":""regulator"",""name"":""Malta Gaming Authority"",""aliases"":[""MGA""],""news_count"":3}]}");
            var page = await _client.ListRegulatorsAsync(new BrandListParams { Search = "malta" });
            Assert.Equal("https://api.example/api/v1/regulators/?search=malta", Url);
            Assert.Null(page.NextCursor);
            Assert.Equal("regulator", page.Results[0].Kind);
        }

        [Fact]
        public async Task ListNewsParsesArticles()
        {
            _fake.Json(@"{""next"":""https://i-gaming.tools/api/v1/news/?cursor=n2"",""previous"":null,""results"":[{""id"":""a1"",""title_en"":""Launch"",
              ""published_at"":""2026-03-01T10:00:00Z"",""language"":""en"",""brand"":{""slug"":""netent"",""name"":""NetEnt"",""kind"":""slot_provider""},
              ""host"":""netent.com"",""url"":""https://netent.com/news/1""},{""id"":""a2"",""title_en"":""No brand"",""brand"":null}]}");
            var page = await _client.ListNewsAsync(new NewsListParams
            {
                BrandSlug = "netent", Language = "en", PublishedAfter = "2026-01-01T00:00:00Z", PublishedBefore = "2026-04-01",
            });
            Assert.Equal(
                "https://api.example/api/v1/news/?brand_slug=netent&language=en&published_after=2026-01-01T00%3A00%3A00Z&published_before=2026-04-01",
                _fake.Last.RequestUri!.AbsoluteUri);
            Assert.Equal("n2", page.NextCursor);
            Assert.Equal("NetEnt", page.Results[0].Brand!.Name);
            Assert.Equal("https://netent.com/news/1", page.Results[0].Url);
            Assert.Null(page.Results[1].Brand);
        }

        [Fact]
        public async Task PaginationFollowsCursor()
        {
            _fake.Json(@"{""next"":""https://i-gaming.tools/api/v1/providers/?country=Malta&cursor=p2&page_size=1"",""results"":[{""slug"":""a""}]}")
                 .Json(@"{""next"":null,""results"":[{""slug"":""b""}]}");
            var p = new BrandListParams { Country = "Malta", PageSize = 1 };
            var slugs = new System.Collections.Generic.List<string?>();
            while (true)
            {
                var page = await _client.ListProvidersAsync(p);
                slugs.AddRange(page.Results.Select(r => r.Slug));
                if (page.NextCursor is null)
                {
                    break;
                }
                p.Cursor = page.NextCursor;
            }
            Assert.Equal(new[] { "a", "b" }, slugs);
            Assert.Equal("https://api.example/api/v1/providers/?country=Malta&page_size=1&cursor=p2", _fake.Requests[1].RequestUri!.ToString());
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", null)]
        [InlineData("https://x/api/v1/slots/", null)]
        [InlineData("https://x/api/v1/slots/?search=a", null)]
        [InlineData("https://x/api/v1/slots/?cursor=", null)]
        [InlineData("https://x/api/v1/slots/?cursor=cD0xMjM%3D", "cD0xMjM=")]
        [InlineData("https://x/?a=1&cursor=a+b%2Fc&z=2", "a b/c")]
        public void CursorIsReadFromNext(string? next, string? want)
        {
            Assert.Equal(want, IGamingToolsClient.CursorOf(next));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("/")]
        [InlineData(" // ")]
        [InlineData(".")]
        [InlineData("..")]
        [InlineData("/../")]
        [InlineData("a/b")]
        [InlineData(null)]
        public async Task BadSlugIsRejectedWithoutRequest(string? slug)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _client.GetSlotAsync(slug!));
            await Assert.ThrowsAsync<ArgumentException>(() => _client.GetProviderAsync(slug!));
            Assert.Empty(_fake.Requests);
        }

        [Theory]
        [InlineData(" big-bass ", "big-bass")]
        [InlineData("/big-bass/", "big-bass")]
        [InlineData("..a", "..a")]
        public void SlugIsCleaned(string slug, string want)
        {
            Assert.Equal(want, IGamingToolsClient.CleanSlug(slug));
        }

        [Fact]
        public async Task MissingKeyFailsWithoutRequest()
        {
            using var c = new IGamingToolsClient("  ", new HttpClient(_fake));
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => c.ListNewsAsync());
            Assert.Equal(0, e.StatusCode);
            Assert.Empty(_fake.Requests);
        }

        [Fact]
        public async Task LiveErrorShapeIsMapped()
        {
            _fake.Json(@"{""detail"":""Validation error."",""code"":""validation_error"",""field_errors"":{""rtp_min"":[""Enter a number.""],""ordering"":""Bad choice.""}}", 400);
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => _client.SearchSlotsAsync());
            Assert.Equal(400, e.StatusCode);
            Assert.Equal("Validation error.", e.Detail);
            Assert.Equal("validation_error", e.Code);
            Assert.Equal(new[] { "Enter a number." }, e.FieldErrors["rtp_min"]);
            Assert.Equal(new[] { "Bad choice." }, e.FieldErrors["ordering"]);
            Assert.Equal("iGaming Tools API answered HTTP 400: Validation error.", e.Message);
        }

        [Theory]
        [InlineData(401, @"{""detail"":""Invalid token.""}", "Invalid token.")]
        [InlineData(404, @"{""detail"":""Not found."",""code"":""not_found""}", "Not found.")]
        [InlineData(400, @"{""rtp_min"":[""A valid number is required.""],""ordering"":[""Bad choice."",""Second.""]}",
            "rtp_min: A valid number is required.; ordering: Bad choice. Second.")]
        [InlineData(500, @"[""boom""]", @"[""boom""]")]
        public async Task ErrorDetailIsWorded(int status, string body, string detail)
        {
            _fake.Json(body, status);
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => _client.GetProviderAsync("x"));
            Assert.Equal(status, e.StatusCode);
            Assert.Equal(detail, e.Detail);
            Assert.DoesNotContain(Key, e.Message);
        }

        [Fact]
        public async Task NonJsonErrorUsesReasonPhrase()
        {
            _fake.Json("<html>Bad gateway</html>", 502, "Bad Gateway");
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => _client.GetProviderAsync("x"));
            Assert.Equal(502, e.StatusCode);
            Assert.Equal("Bad Gateway", e.Detail);
            Assert.Null(e.Code);
            Assert.Empty(e.FieldErrors);
        }

        [Fact]
        public async Task NonJsonSuccessIsAnError()
        {
            _fake.Json("<html>ok</html>");
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => _client.GetProviderAsync("x"));
            Assert.Equal(0, e.StatusCode);
        }

        [Fact]
        public async Task ListWithoutResultsIsAnError()
        {
            _fake.Json(@"{""detail"":""weird""}");
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => _client.ListRegulatorsAsync());
            Assert.Contains("/regulators/", e.Message);
        }

        [Fact]
        public async Task TransportFailureIsWrapped()
        {
            _fake.Throw(new HttpRequestException("connection refused"));
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => _client.ListNewsAsync());
            Assert.Equal(0, e.StatusCode);
            Assert.IsType<HttpRequestException>(e.InnerException);
        }

        [Fact]
        public async Task TimeoutIsWrapped()
        {
            _fake.Throw(new TaskCanceledException("timeout"));
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => _client.ListNewsAsync());
            Assert.Contains("in time", e.Message);
        }

        [Fact]
        public async Task CallerCancellationPropagates()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.SearchSlotsAsync(null, cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.GetSlotAsync("a", cts.Token));
        }

        [Fact]
        public async Task DefaultBaseUrlIsUsed()
        {
            using var c = new IGamingToolsClient(Key, new HttpClient(_fake));
            _fake.Json(@"{""next"":null,""results"":[]}");
            await c.ListRegulatorsAsync();
            Assert.Equal("https://i-gaming.tools/api/v1/regulators/", Url);
        }

        [Fact]
        public void InjectedHttpClientIsNotDisposed()
        {
            var http = new HttpClient(_fake);
            new IGamingToolsClient(Key, http).Dispose();
            Assert.Equal(TimeSpan.FromSeconds(100), http.Timeout); // still usable: a disposed client would throw
        }
    }
}
