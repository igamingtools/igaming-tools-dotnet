using System;
using System.Threading.Tasks;
using Xunit;

namespace IGamingTools.Tests
{
    /// <summary>A fact that runs only when IGT_API_KEY is set; skipped otherwise.</summary>
    public sealed class LiveFactAttribute : FactAttribute
    {
        public LiveFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("IGT_API_KEY")))
            {
                Skip = "IGT_API_KEY is not set.";
            }
        }
    }

    /// <summary>One call per method against the live API. The key is read from the environment and never printed.</summary>
    public sealed class LiveTests
    {
        private static IGamingToolsClient Client() => new(
            Environment.GetEnvironmentVariable("IGT_API_KEY") ?? string.Empty,
            null,
            Environment.GetEnvironmentVariable("IGT_API_BASE"));

        [LiveFact]
        public async Task SearchSlotsPaginatesAndGetSlotUnwrapsData()
        {
            using var c = Client();
            var page = await c.SearchSlotsAsync(new SlotSearchParams { PageSize = 2 });
            Assert.NotEmpty(page.Results);
            Assert.True(page.Results.Count <= 2);
            Assert.False(string.IsNullOrEmpty(page.NextCursor));

            var next = await c.SearchSlotsAsync(new SlotSearchParams { PageSize = 2, Cursor = page.NextCursor });
            Assert.NotEmpty(next.Results);
            Assert.NotEqual(page.Results[0].Slug, next.Results[0].Slug);

            var slot = await c.GetSlotAsync(page.Results[0].Slug!);
            Assert.Equal(page.Results[0].Slug, slot.Slug);
            Assert.False(string.IsNullOrEmpty(slot.Name));
        }

        [LiveFact]
        public async Task SearchSlotsWithFilters()
        {
            using var c = Client();
            var page = await c.SearchSlotsAsync(new SlotSearchParams { Search = "bass", HasBonusBuy = true, RtpMin = 90, PageSize = 3 });
            Assert.All(page.Results, s => Assert.Contains("bass", (s.Name ?? string.Empty) + " " + s.Raw.GetRawText(), StringComparison.OrdinalIgnoreCase));
        }

        [LiveFact]
        public async Task ListProvidersAndGetProvider()
        {
            using var c = Client();
            var page = await c.ListProvidersAsync(new BrandListParams { PageSize = 2 });
            Assert.NotEmpty(page.Results);
            var provider = await c.GetProviderAsync(page.Results[0].Slug!);
            Assert.Equal(page.Results[0].Slug, provider.Slug);
            Assert.False(string.IsNullOrEmpty(provider.Name));
        }

        [LiveFact]
        public async Task ListRegulators()
        {
            using var c = Client();
            var page = await c.ListRegulatorsAsync(new BrandListParams { PageSize = 2 });
            Assert.NotEmpty(page.Results);
        }

        [LiveFact]
        public async Task ListNews()
        {
            using var c = Client();
            var page = await c.ListNewsAsync(new NewsListParams { Language = "en", PageSize = 2 });
            Assert.NotEmpty(page.Results);
        }

        [LiveFact]
        public async Task UnknownSlugIs404()
        {
            using var c = Client();
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => c.GetSlotAsync("no-such-slot-igt-dotnet-client-test"));
            Assert.Equal(404, e.StatusCode);
            Assert.False(string.IsNullOrEmpty(e.Detail));
        }

        [LiveFact]
        public async Task BadKeyIsRejected()
        {
            using var c = new IGamingToolsClient("invalid-key", null, Environment.GetEnvironmentVariable("IGT_API_BASE"));
            var e = await Assert.ThrowsAsync<IGamingToolsException>(() => c.ListRegulatorsAsync());
            Assert.True(e.StatusCode is 401 or 403, "status " + e.StatusCode);
            Assert.DoesNotContain("invalid-key", e.Message);
        }
    }
}
