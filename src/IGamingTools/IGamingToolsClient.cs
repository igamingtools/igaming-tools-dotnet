using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace IGamingTools
{
    /// <summary>
    /// Read-only client for the iGaming Tools REST API (https://i-gaming.tools/docs/).
    /// </summary>
    /// <remarks>
    /// Every request carries the API key as <c>Authorization: Token &lt;key&gt;</c>. List calls are
    /// cursor-paginated: pass <see cref="Page{T}.NextCursor"/> back as <c>Cursor</c>, with the same filters,
    /// to fetch the next page. The client is safe for concurrent use.
    /// </remarks>
    public sealed class IGamingToolsClient : IDisposable
    {
        /// <summary>The version of this client, sent in the User-Agent header.</summary>
        public const string Version = "0.1.0";

        /// <summary>The API root used when no other base URL is given.</summary>
        public const string DefaultBaseUrl = "https://i-gaming.tools/api/v1";

        /// <summary>The whole-request timeout of the HttpClient the client builds when none is given.</summary>
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

        private const long MaxBody = 32L << 20;

        private readonly string _apiKey;
        private readonly HttpClient _http;
        private readonly bool _ownsHttp;

        /// <summary>Creates a client that authenticates with <paramref name="apiKey"/>.</summary>
        /// <param name="apiKey">An API key; a free one is created at https://i-gaming.tools/account/.</param>
        /// <param name="httpClient">
        /// The HttpClient to send requests with, such as one from IHttpClientFactory. When null, the client
        /// builds its own with a 30-second timeout and disposes it in <see cref="Dispose"/>; a given one is never disposed.
        /// </param>
        /// <param name="baseUrl">The API root, such as "https://i-gaming.tools/api/v1". Null uses <see cref="DefaultBaseUrl"/>.</param>
        public IGamingToolsClient(string apiKey, HttpClient? httpClient = null, string? baseUrl = null)
        {
            _apiKey = (apiKey ?? string.Empty).Trim();
            BaseUrl = (string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl!.Trim()).TrimEnd('/');
            if (httpClient is null)
            {
                _http = new HttpClient { Timeout = DefaultTimeout, MaxResponseContentBufferSize = MaxBody };
                _ownsHttp = true;
            }
            else
            {
                _http = httpClient;
            }
        }

        /// <summary>The API root requests are sent to, without a trailing slash.</summary>
        public string BaseUrl { get; }

        /// <summary>The User-Agent header sent with each request.</summary>
        public string UserAgent { get; set; } = "igaming-tools-dotnet/" + Version;

        /// <summary>Searches slot games by name, studio, game category, volatility, mechanic, bonus buy, RTP range and release date.</summary>
        /// <param name="parameters">Filters and paging; null sends none.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>A page of short slot records.</returns>
        /// <exception cref="IGamingToolsException">The API answered with an error, or could not be reached or read.</exception>
        public Task<Page<Slot>> SearchSlotsAsync(SlotSearchParams? parameters = null, CancellationToken cancellationToken = default)
            => ListAsync("/slots/", parameters, e => new Slot(e), cancellationToken);

        /// <summary>
        /// Gets one slot's record: RTP versions, volatility, max win, bet limits, bonus buy options, features and themes.
        /// </summary>
        /// <param name="slug">A slot slug, such as one from <see cref="SearchSlotsAsync"/>.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The slot record (the "data" part of the detail answer).</returns>
        /// <exception cref="ArgumentException">The slug is empty, "." or "..", or contains "/".</exception>
        /// <exception cref="IGamingToolsException">The API answered with an error, or could not be reached or read.</exception>
        public async Task<SlotDetail> GetSlotAsync(string slug, CancellationToken cancellationToken = default)
        {
            var path = "/slots/" + Uri.EscapeDataString(CleanSlug(slug)) + "/";
            using var doc = await GetAsync(path, null, cancellationToken).ConfigureAwait(false);
            var root = ExpectObject(doc, path);
            // The detail envelope also carries the spec sheet and assets; the slot record itself is under "data".
            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            {
                return new SlotDetail(data, JsonRead.Prop(root, "spec_sheet"), JsonRead.Prop(root, "assets"));
            }
            return new SlotDetail(root, null, null);
        }

        /// <summary>Lists slot game studios, optionally by name or country.</summary>
        /// <param name="parameters">Filters and paging; null sends none.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>A page of short studio records.</returns>
        /// <exception cref="IGamingToolsException">The API answered with an error, or could not be reached or read.</exception>
        public Task<Page<Brand>> ListProvidersAsync(BrandListParams? parameters = null, CancellationToken cancellationToken = default)
            => ListAsync("/providers/", parameters, e => new Brand(e), cancellationToken);

        /// <summary>
        /// Gets one studio's profile: headquarters and offices, licences, public company contacts, and counts of slots, news and jobs.
        /// </summary>
        /// <param name="slug">A studio slug, such as one from <see cref="ListProvidersAsync"/>.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The studio profile.</returns>
        /// <exception cref="ArgumentException">The slug is empty, "." or "..", or contains "/".</exception>
        /// <exception cref="IGamingToolsException">The API answered with an error, or could not be reached or read.</exception>
        public async Task<Provider> GetProviderAsync(string slug, CancellationToken cancellationToken = default)
        {
            var path = "/providers/" + Uri.EscapeDataString(CleanSlug(slug)) + "/";
            using var doc = await GetAsync(path, null, cancellationToken).ConfigureAwait(false);
            return new Provider(ExpectObject(doc, path));
        }

        /// <summary>Lists gambling regulators, optionally by name or country.</summary>
        /// <param name="parameters">Filters and paging; null sends none.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>A page of short regulator records.</returns>
        /// <exception cref="IGamingToolsException">The API answered with an error, or could not be reached or read.</exception>
        public Task<Page<Brand>> ListRegulatorsAsync(BrandListParams? parameters = null, CancellationToken cancellationToken = default)
            => ListAsync("/regulators/", parameters, e => new Brand(e), cancellationToken);

        /// <summary>Lists industry news from studio and regulator websites, newest first.</summary>
        /// <param name="parameters">Filters and paging; null sends none.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>A page of short news records.</returns>
        /// <exception cref="IGamingToolsException">The API answered with an error, or could not be reached or read.</exception>
        public Task<Page<NewsArticle>> ListNewsAsync(NewsListParams? parameters = null, CancellationToken cancellationToken = default)
            => ListAsync("/news/", parameters, e => new NewsArticle(e), cancellationToken);

        /// <summary>Disposes the HttpClient if this client built it; a given HttpClient is left open.</summary>
        public void Dispose()
        {
            if (_ownsHttp)
            {
                _http.Dispose();
            }
        }

        private async Task<Page<T>> ListAsync<T>(
            string path, ListParams? parameters, Func<JsonElement, T> make, CancellationToken cancellationToken)
        {
            using var doc = await GetAsync(path, parameters?.ToQuery(), cancellationToken).ConfigureAwait(false);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
            {
                throw new IGamingToolsException($"Unexpected list answer from {path}.");
            }
            var list = new List<T>(results.GetArrayLength());
            foreach (var item in results.EnumerateArray())
            {
                list.Add(make(item));
            }
            var next = JsonRead.Prop(root, "next");
            return new Page<T>(list, next?.ValueKind == JsonValueKind.String ? CursorOf(next.Value.GetString()) : null);
        }

        private async Task<JsonDocument> GetAsync(
            string path, List<KeyValuePair<string, string>>? query, CancellationToken cancellationToken)
        {
            if (_apiKey.Length == 0)
            {
                throw new IGamingToolsException("No iGaming Tools API key is set.");
            }
            var url = BaseUrl + path;
            if (query is { Count: > 0 })
            {
                var sb = new StringBuilder(url).Append('?');
                for (var i = 0; i < query.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append('&');
                    }
                    sb.Append(Uri.EscapeDataString(query[i].Key)).Append('=').Append(Uri.EscapeDataString(query[i].Value));
                }
                url = sb.ToString();
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("Authorization", "Token " + _apiKey);
            request.Headers.TryAddWithoutValidation("Accept", "application/json");
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);

            HttpResponseMessage response;
            string body;
            try
            {
                response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
#if NET5_0_OR_GREATER
                body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
#else
                body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
#endif
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException e)
            {
                // HttpClient reports its own timeout as a cancellation the caller did not ask for.
                throw new IGamingToolsException("The iGaming Tools API did not answer in time.", e);
            }
            catch (HttpRequestException e)
            {
                // The URL holds no secret (the key travels in a header), so the transport message is safe to show.
                throw new IGamingToolsException("Could not reach the iGaming Tools API: " + e.Message, e);
            }

            using (response)
            {
                var status = (int)response.StatusCode;
                if (status >= 400)
                {
                    throw ErrorOf(status, response.ReasonPhrase, body);
                }
            }

            try
            {
                return JsonDocument.Parse(body);
            }
            catch (JsonException e)
            {
                throw new IGamingToolsException("iGaming Tools API answered with something that is not JSON.", e);
            }
        }

        private static JsonElement ExpectObject(JsonDocument doc, string path)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new IGamingToolsException($"Unexpected answer from {path}: not a JSON object.");
            }
            return doc.RootElement;
        }

        /// <summary>
        /// Trims spaces and slashes, then rejects an empty slug, "." or "..", and any slug with a "/" inside,
        /// the way the reference client's slug_of() does.
        /// </summary>
        internal static string CleanSlug(string? slug)
        {
            var s = (slug ?? string.Empty).Trim().Trim('/');
            if (s.Length == 0 || s == "." || s == ".." || s.IndexOf('/') >= 0)
            {
                throw new ArgumentException("Give one slug, such as one returned by a search or list method.", nameof(slug));
            }
            return s;
        }

        /// <summary>Extracts the "cursor" query parameter from a "next" URL, decoded like urllib's parse_qs.</summary>
        internal static string? CursorOf(string? next)
        {
            if (string.IsNullOrEmpty(next))
            {
                return null;
            }
            var q = next!.IndexOf('?');
            if (q < 0)
            {
                return null;
            }
            var query = next.Substring(q + 1);
            var hash = query.IndexOf('#');
            if (hash >= 0)
            {
                query = query.Substring(0, hash);
            }
            foreach (var pair in query.Split('&'))
            {
                var eq = pair.IndexOf('=');
                var key = eq < 0 ? pair : pair.Substring(0, eq);
                var value = eq < 0 ? string.Empty : pair.Substring(eq + 1);
                if (Decode(key) == "cursor" && value.Length > 0)
                {
                    return Decode(value);
                }
            }
            return null;
        }

        private static string Decode(string s) => Uri.UnescapeDataString(s.Replace('+', ' '));

        /// <summary>
        /// Builds the exception for an HTTP error answer. The API sends {"detail", "code", "field_errors"};
        /// older or other answers may be {"field": ["message", ...]}, which is joined into the detail.
        /// </summary>
        internal static IGamingToolsException ErrorOf(int status, string? reason, string body)
        {
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(body);
            }
            catch (JsonException)
            {
                return new IGamingToolsException(status, string.IsNullOrEmpty(reason) ? "error" : reason!);
            }
            using (doc)
            {
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    var text = JsonRead.Text(root);
                    return new IGamingToolsException(status, text.Length > 300 ? text.Substring(0, 300) : text);
                }

                string detail;
                if (root.TryGetProperty("detail", out var d))
                {
                    detail = JsonRead.Text(d);
                }
                else
                {
                    var parts = new List<string>();
                    foreach (var p in root.EnumerateObject())
                    {
                        parts.Add(p.Name + ": " + JoinMessages(p.Value));
                    }
                    detail = string.Join("; ", parts);
                }

                var code = JsonRead.Prop(root, "code");
                var fields = new Dictionary<string, IReadOnlyList<string>>();
                var fe = JsonRead.Prop(root, "field_errors");
                if (fe?.ValueKind == JsonValueKind.Object)
                {
                    foreach (var p in fe.Value.EnumerateObject())
                    {
                        var messages = new List<string>();
                        if (p.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var m in p.Value.EnumerateArray())
                            {
                                messages.Add(JsonRead.Text(m));
                            }
                        }
                        else
                        {
                            messages.Add(JsonRead.Text(p.Value));
                        }
                        fields[p.Name] = messages;
                    }
                }
                return new IGamingToolsException(
                    status, detail, code?.ValueKind == JsonValueKind.String ? code.Value.GetString() : null, fields);
            }
        }

        private static string JoinMessages(JsonElement v)
        {
            if (v.ValueKind != JsonValueKind.Array)
            {
                return JsonRead.Text(v);
            }
            var parts = new List<string>();
            foreach (var m in v.EnumerateArray())
            {
                parts.Add(JsonRead.Text(m));
            }
            return string.Join(" ", parts);
        }
    }
}
