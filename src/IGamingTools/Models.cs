using System.Collections.Generic;
using System.Text.Json;

namespace IGamingTools
{
    /// <summary>
    /// One page of a cursor-paginated list.
    /// </summary>
    /// <typeparam name="T">The record type of the list.</typeparam>
    public sealed class Page<T>
    {
        internal Page(IReadOnlyList<T> results, string? nextCursor)
        {
            Results = results;
            NextCursor = nextCursor;
        }

        /// <summary>The records on this page.</summary>
        public IReadOnlyList<T> Results { get; }

        /// <summary>
        /// Continues the list; null on the last page. Pass it back as <c>Cursor</c> together with the same filters.
        /// </summary>
        public string? NextCursor { get; }
    }

    /// <summary>
    /// Base of every record: a few typed properties over the full JSON object kept in <see cref="Raw"/>.
    /// </summary>
    public abstract class ApiRecord
    {
        /// <summary>Wraps a JSON object; the element is cloned so it outlives the parsed document.</summary>
        /// <param name="raw">The JSON object of the record.</param>
        protected ApiRecord(JsonElement raw)
        {
            Raw = raw.Clone();
        }

        /// <summary>The whole JSON object, including fields not modelled as properties.</summary>
        public JsonElement Raw { get; }

        /// <summary>The whole JSON object as text.</summary>
        /// <returns>The raw JSON.</returns>
        public override string ToString() => Raw.GetRawText();
    }

    /// <summary>A short reference to a studio or regulator.</summary>
    public sealed class BrandRef : ApiRecord
    {
        internal BrandRef(JsonElement raw) : base(raw)
        {
            Slug = JsonRead.Str(raw, "slug");
            Name = JsonRead.Str(raw, "name");
            Kind = JsonRead.Str(raw, "kind");
        }

        /// <summary>The studio or regulator slug.</summary>
        public string? Slug { get; }

        /// <summary>The display name.</summary>
        public string? Name { get; }

        /// <summary>The brand kind, such as "slot_provider" or "regulator", when present.</summary>
        public string? Kind { get; }
    }

    /// <summary>A short slot record from <see cref="IGamingToolsClient.SearchSlotsAsync"/>.</summary>
    public sealed class Slot : ApiRecord
    {
        internal Slot(JsonElement raw) : base(raw)
        {
            Slug = JsonRead.Str(raw, "slug");
            Name = JsonRead.Str(raw, "name");
            Provider = JsonRead.Ref(raw, "provider");
            GameCategory = JsonRead.Str(raw, "game_category");
            RtpDefault = JsonRead.Str(raw, "rtp_default");
            Volatility = JsonRead.Str(raw, "volatility");
            MaxWin = JsonRead.Long(raw, "max_win");
            Mechanic = JsonRead.Str(raw, "mechanic");
            ReleaseDate = JsonRead.Str(raw, "release_date");
            DemoUrl = JsonRead.Str(raw, "demo_url");
            UpdatedAt = JsonRead.Str(raw, "updated_at");
        }

        /// <summary>The slot slug, for <see cref="IGamingToolsClient.GetSlotAsync"/>.</summary>
        public string? Slug { get; }

        /// <summary>The slot name.</summary>
        public string? Name { get; }

        /// <summary>The studio that made the slot.</summary>
        public BrandRef? Provider { get; }

        /// <summary>Game category, such as "video_slot".</summary>
        public string? GameCategory { get; }

        /// <summary>Default RTP as a decimal string such as "96.50", or null when unknown.</summary>
        public string? RtpDefault { get; }

        /// <summary>Volatility level, such as "high".</summary>
        public string? Volatility { get; }

        /// <summary>Max win as a multiple of the bet, or null when unknown.</summary>
        public long? MaxWin { get; }

        /// <summary>Win mechanic, such as "lines" or "megaways".</summary>
        public string? Mechanic { get; }

        /// <summary>Release date, YYYY-MM-DD, or null when unknown.</summary>
        public string? ReleaseDate { get; }

        /// <summary>The demo URL, when known.</summary>
        public string? DemoUrl { get; }

        /// <summary>When the record last changed, ISO 8601.</summary>
        public string? UpdatedAt { get; }
    }

    /// <summary>One RTP version an operator can choose.</summary>
    public sealed class RtpVariant : ApiRecord
    {
        internal RtpVariant(JsonElement raw) : base(raw)
        {
            Rtp = JsonRead.Str(raw, "rtp");
            Variant = JsonRead.Str(raw, "variant");
            ConditionNote = JsonRead.Str(raw, "condition_note");
            IsDefault = JsonRead.Bool(raw, "is_default") ?? false;
        }

        /// <summary>RTP as a decimal string, such as "96.50".</summary>
        public string? Rtp { get; }

        /// <summary>Variant name.</summary>
        public string? Variant { get; }

        /// <summary>When this variant applies, if noted.</summary>
        public string? ConditionNote { get; }

        /// <summary>True for the default variant.</summary>
        public bool IsDefault { get; }
    }

    /// <summary>
    /// A slot's full record from <see cref="IGamingToolsClient.GetSlotAsync"/>: the "data" part of the detail answer.
    /// Bonus buys, themes, features, bet limits and the rest are in <see cref="ApiRecord.Raw"/>.
    /// </summary>
    public sealed class SlotDetail : ApiRecord
    {
        internal SlotDetail(JsonElement data, JsonElement? specSheet, JsonElement? assets) : base(data)
        {
            Slug = JsonRead.Str(data, "slug");
            Name = JsonRead.Str(data, "name");
            Provider = JsonRead.Ref(data, "provider");
            GameCategory = JsonRead.Str(data, "game_category");
            RtpDefault = JsonRead.Str(data, "rtp_default");
            RtpVariants = JsonRead.Objects(data, "rtp_variants", e => new RtpVariant(e));
            Volatility = JsonRead.Str(data, "volatility");
            MaxWin = JsonRead.Long(data, "max_win");
            Mechanic = JsonRead.Str(data, "mechanic");
            Reels = JsonRead.Long(data, "reels");
            Rows = JsonRead.Long(data, "rows");
            ReleaseDate = JsonRead.Str(data, "release_date");
            HasBonusBuy = JsonRead.Str(data, "has_bonus_buy");
            SpecSheet = specSheet?.Clone();
            Assets = assets?.Clone();
        }

        /// <summary>The slot slug.</summary>
        public string? Slug { get; }

        /// <summary>The slot name.</summary>
        public string? Name { get; }

        /// <summary>The studio that made the slot.</summary>
        public BrandRef? Provider { get; }

        /// <summary>Game category, such as "video_slot".</summary>
        public string? GameCategory { get; }

        /// <summary>Default RTP as a decimal string such as "96.50", or null when unknown.</summary>
        public string? RtpDefault { get; }

        /// <summary>The RTP versions an operator can choose from.</summary>
        public IReadOnlyList<RtpVariant> RtpVariants { get; }

        /// <summary>Volatility level, such as "high".</summary>
        public string? Volatility { get; }

        /// <summary>Max win as a multiple of the bet, or null when unknown.</summary>
        public long? MaxWin { get; }

        /// <summary>Win mechanic, such as "lines" or "megaways".</summary>
        public string? Mechanic { get; }

        /// <summary>Number of reels, when known.</summary>
        public long? Reels { get; }

        /// <summary>Number of rows, when known.</summary>
        public long? Rows { get; }

        /// <summary>Release date, YYYY-MM-DD, or null when unknown.</summary>
        public string? ReleaseDate { get; }

        /// <summary>"yes", "no" or "unknown".</summary>
        public string? HasBonusBuy { get; }

        /// <summary>The "spec_sheet" part of the detail answer (symbols, modes, palette), when present.</summary>
        public JsonElement? SpecSheet { get; }

        /// <summary>The "assets" part of the detail answer (screenshots, icon), when present.</summary>
        public JsonElement? Assets { get; }
    }

    /// <summary>A short studio or regulator record from the provider and regulator lists.</summary>
    public sealed class Brand : ApiRecord
    {
        internal Brand(JsonElement raw) : base(raw)
        {
            Slug = JsonRead.Str(raw, "slug");
            Kind = JsonRead.Str(raw, "kind");
            Name = JsonRead.Str(raw, "name");
            Aliases = JsonRead.Strings(raw, "aliases");
            NewsCount = JsonRead.Long(raw, "news_count");
        }

        /// <summary>The studio or regulator slug.</summary>
        public string? Slug { get; }

        /// <summary>The brand kind, such as "slot_provider" or "regulator".</summary>
        public string? Kind { get; }

        /// <summary>The display name.</summary>
        public string? Name { get; }

        /// <summary>Other names the brand is known by.</summary>
        public IReadOnlyList<string> Aliases { get; }

        /// <summary>Number of news articles linked to the brand, when present.</summary>
        public long? NewsCount { get; }
    }

    /// <summary>
    /// A studio's profile from <see cref="IGamingToolsClient.GetProviderAsync"/>. Headquarters, offices, licences,
    /// company contacts, counts, links and assets are in <see cref="ApiRecord.Raw"/>.
    /// </summary>
    public sealed class Provider : ApiRecord
    {
        internal Provider(JsonElement raw) : base(raw)
        {
            Slug = JsonRead.Str(raw, "slug");
            Kind = JsonRead.Str(raw, "kind");
            Name = JsonRead.Str(raw, "name");
            Aliases = JsonRead.Strings(raw, "aliases");
            Tagline = JsonRead.Str(raw, "tagline");
            VerifiedAt = JsonRead.Str(raw, "verified_at");
            UpdatedAt = JsonRead.Str(raw, "updated_at");
        }

        /// <summary>The studio slug.</summary>
        public string? Slug { get; }

        /// <summary>The brand kind, such as "slot_provider".</summary>
        public string? Kind { get; }

        /// <summary>The display name.</summary>
        public string? Name { get; }

        /// <summary>Other names the studio is known by.</summary>
        public IReadOnlyList<string> Aliases { get; }

        /// <summary>A one-line description, when present.</summary>
        public string? Tagline { get; }

        /// <summary>When the profile was last verified, ISO 8601.</summary>
        public string? VerifiedAt { get; }

        /// <summary>When the profile last changed, ISO 8601.</summary>
        public string? UpdatedAt { get; }
    }

    /// <summary>A short news record from <see cref="IGamingToolsClient.ListNewsAsync"/>.</summary>
    public sealed class NewsArticle : ApiRecord
    {
        internal NewsArticle(JsonElement raw) : base(raw)
        {
            Id = JsonRead.Str(raw, "id");
            TitleEn = JsonRead.Str(raw, "title_en");
            PublishedAt = JsonRead.Str(raw, "published_at");
            Language = JsonRead.Str(raw, "language");
            Brand = JsonRead.Ref(raw, "brand");
            Host = JsonRead.Str(raw, "host");
            Url = JsonRead.Str(raw, "url");
        }

        /// <summary>The article id.</summary>
        public string? Id { get; }

        /// <summary>The title in English.</summary>
        public string? TitleEn { get; }

        /// <summary>Publication time, ISO 8601.</summary>
        public string? PublishedAt { get; }

        /// <summary>ISO 639-1 language of the original article.</summary>
        public string? Language { get; }

        /// <summary>The studio or regulator the article belongs to, when known.</summary>
        public BrandRef? Brand { get; }

        /// <summary>The website host the article was published on.</summary>
        public string? Host { get; }

        /// <summary>The original article URL.</summary>
        public string? Url { get; }
    }
}
