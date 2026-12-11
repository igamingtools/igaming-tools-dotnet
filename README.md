# IGamingTools.Client

IGamingTools.Client lets .NET applications read the [iGaming Tools](https://i-gaming.tools/) REST API.

iGaming Tools is a data API about online slots. A slot record is produced by opening the game's
live demo in a headless browser and checking the paytable figures with OCR. It carries the RTP
configurations, volatility, maximum win, minimum and maximum bet, bonus buy options, features and
themes. The API also lists the studios that make the games, including their licence numbers, the
regulators that issue licences, and news articles taken from studio and regulator sites.
iGaming Tools only publishes data: it runs no games and accepts no bets.

This package covers the six read-only endpoints, targets .NET 8 and .NET Standard 2.0, and uses
only `System.Text.Json` besides the base library.

## Install

```sh
dotnet add package IGamingTools.Client
```

## Get a free API key

1. Sign up at [i-gaming.tools](https://i-gaming.tools/).
2. Confirm your email address.
3. Create a key on your [account page](https://i-gaming.tools/account/).

## Quick start

```csharp
using IGamingTools;

using var client = new IGamingToolsClient(Environment.GetEnvironmentVariable("IGT_API_KEY")!);

var page = await client.SearchSlotsAsync(new SlotSearchParams
{
    Search = "bass",
    HasBonusBuy = true,
    RtpMin = 96,
    PageSize = 20,
});

foreach (var slot in page.Results)
{
    Console.WriteLine($"{slot.Slug}  {slot.Name}  {slot.Provider?.Name}  {slot.RtpDefault}");
}

if (page.Results.Count > 0)
{
    var detail = await client.GetSlotAsync(page.Results[0].Slug!);
    foreach (var v in detail.RtpVariants)
    {
        Console.WriteLine($"{v.Variant}: {v.Rtp}");
    }
}
```

## Methods

Every method takes an optional `CancellationToken` as its last argument.

| Method | Endpoint | Returns |
|---|---|---|
| `SearchSlotsAsync(SlotSearchParams?)` | `GET /slots/` | `Page<Slot>`: filter by name, studio, game category, volatility, mechanic, bonus buy, RTP range, release date, ordering |
| `GetSlotAsync(string slug)` | `GET /slots/{slug}/` | `SlotDetail`: the slot record (the `data` part of the answer), plus `SpecSheet` and `Assets` |
| `ListProvidersAsync(BrandListParams?)` | `GET /providers/` | `Page<Brand>`: game studios, by name or country |
| `GetProviderAsync(string slug)` | `GET /providers/{slug}/` | `Provider`: headquarters, offices, licences, company contacts, counts |
| `ListRegulatorsAsync(BrandListParams?)` | `GET /regulators/` | `Page<Brand>`: gambling regulators, by name or country |
| `ListNewsAsync(NewsListParams?)` | `GET /news/` | `Page<NewsArticle>`: industry news, newest first, by studio or regulator, language and date |

Allowed values for each filter are listed in the [API documentation](https://i-gaming.tools/docs/).
Unset filters (null or empty string) are left out of the request; booleans are sent as `true`/`false`.

### Records

Each record has typed properties for the commonly used fields and keeps the whole JSON object in
`Raw` (a `JsonElement`), so the rest of a large answer, and any field the API adds later, stays
available without a client update:

```csharp
var studio = await client.GetProviderAsync("netent");
var hq = studio.Raw.GetProperty("firmographics");
```

### Pagination

List calls return `Page<T>` with `Results` and `NextCursor`. Pass `NextCursor` back as `Cursor`,
keeping the same filters; it is null on the last page.

```csharp
var p = new BrandListParams { Country = "Malta", PageSize = 100 };
do
{
    var page = await client.ListProvidersAsync(p);
    foreach (var studio in page.Results)
    {
        // ...
    }
    p.Cursor = page.NextCursor;
} while (p.Cursor != null);
```

### Errors

- `IGamingToolsException` for an HTTP error answer, a network failure or timeout, or an answer
  that is not the expected JSON. `StatusCode` is the HTTP status (0 when there is none), `Detail`
  the API's `detail` message, `Code` its machine-readable `code` (such as `not_found`), and
  `FieldErrors` its per-field validation messages.
- `ArgumentException` for a slug that is empty, `.` or `..`, or contains `/`. No request is sent.

A missing API key raises `IGamingToolsException` (status 0) on the first call, before any request.
Cancelling the token raises `OperationCanceledException` as usual.

```csharp
try
{
    await client.GetSlotAsync("no-such-slot");
}
catch (IGamingToolsException e) when (e.StatusCode == 404)
{
    // unknown slug
}
```

### HttpClient

Pass your own `HttpClient`, for example one from `IHttpClientFactory`, to control timeouts,
proxies and handlers. The client never disposes an `HttpClient` it was given; without one it
builds its own with a 30-second timeout and disposes it in `Dispose()`.

```csharp
var client = new IGamingToolsClient(apiKey, httpClient, baseUrl: "https://i-gaming.tools/api/v1");
client.UserAgent = "my-app/1.0";
```

## Tests

```sh
dotnet test                                 # unit tests, no network; live tests are skipped
IGT_API_KEY=your-key dotnet test            # also runs one call per method against the live API
```

## Links

- Website: https://i-gaming.tools/
- API documentation: https://i-gaming.tools/docs/
- Source: https://github.com/igamingtools/igaming-tools-dotnet

## License

MIT, see [LICENSE](LICENSE).
