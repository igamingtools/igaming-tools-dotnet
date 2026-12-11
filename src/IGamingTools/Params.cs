using System.Collections.Generic;
using System.Globalization;

namespace IGamingTools
{
    /// <summary>Paging fields shared by every list call. Unset (null or empty) fields are left out of the request.</summary>
    public abstract class ListParams
    {
        /// <summary>Results per page, 1 to 100; null uses the server default.</summary>
        public int? PageSize { get; set; }

        /// <summary>A <see cref="Page{T}.NextCursor"/> from a previous call, sent with the same filters.</summary>
        public string? Cursor { get; set; }

        internal abstract void AddFilters(List<KeyValuePair<string, string>> q);

        internal List<KeyValuePair<string, string>> ToQuery()
        {
            var q = new List<KeyValuePair<string, string>>();
            AddFilters(q);
            if (PageSize.HasValue)
            {
                q.Add(new KeyValuePair<string, string>("page_size", PageSize.Value.ToString(CultureInfo.InvariantCulture)));
            }
            Add(q, "cursor", Cursor);
            return q;
        }

        internal static void Add(List<KeyValuePair<string, string>> q, string name, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                q.Add(new KeyValuePair<string, string>(name, value!));
            }
        }

        internal static void Add(List<KeyValuePair<string, string>> q, string name, bool? value)
        {
            if (value.HasValue)
            {
                q.Add(new KeyValuePair<string, string>(name, value.Value ? "true" : "false"));
            }
        }

        internal static void Add(List<KeyValuePair<string, string>> q, string name, double? value)
        {
            if (value.HasValue)
            {
                q.Add(new KeyValuePair<string, string>(name, value.Value.ToString("R", CultureInfo.InvariantCulture)));
            }
        }
    }

    /// <summary>Filters for <see cref="IGamingToolsClient.SearchSlotsAsync"/>.</summary>
    public sealed class SlotSearchParams : ListParams
    {
        /// <summary>Part of the slot name or one of its aliases, case-insensitive.</summary>
        public string? Search { get; set; }

        /// <summary>A studio slug from <see cref="IGamingToolsClient.ListProvidersAsync"/>, matched exactly.</summary>
        public string? Provider { get; set; }

        /// <summary>video_slot, crash, instant_win, scratch, table, live, other or unknown.</summary>
        public string? GameCategory { get; set; }

        /// <summary>low, med_low, medium, med_high, high or very_high.</summary>
        public string? Volatility { get; set; }

        /// <summary>lines, ways, variable_ways, megaways, cluster or scatter_pays.</summary>
        public string? Mechanic { get; set; }

        /// <summary>Keep slots with (true) or without (false) a bonus buy.</summary>
        public bool? HasBonusBuy { get; set; }

        /// <summary>Lowest default RTP percentage, such as 96.</summary>
        public double? RtpMin { get; set; }

        /// <summary>Highest default RTP percentage.</summary>
        public double? RtpMax { get; set; }

        /// <summary>Earliest release date, YYYY-MM-DD, inclusive.</summary>
        public string? ReleasedAfter { get; set; }

        /// <summary>Latest release date, YYYY-MM-DD, inclusive.</summary>
        public string? ReleasedBefore { get; set; }

        /// <summary>release_date, -release_date, captured_at or -captured_at.</summary>
        public string? Ordering { get; set; }

        internal override void AddFilters(List<KeyValuePair<string, string>> q)
        {
            Add(q, "search", Search);
            Add(q, "provider", Provider);
            Add(q, "game_category", GameCategory);
            Add(q, "volatility", Volatility);
            Add(q, "mechanic", Mechanic);
            Add(q, "has_bonus_buy", HasBonusBuy);
            Add(q, "rtp_min", RtpMin);
            Add(q, "rtp_max", RtpMax);
            Add(q, "released_after", ReleasedAfter);
            Add(q, "released_before", ReleasedBefore);
            Add(q, "ordering", Ordering);
        }
    }

    /// <summary>Filters for <see cref="IGamingToolsClient.ListProvidersAsync"/> and <see cref="IGamingToolsClient.ListRegulatorsAsync"/>.</summary>
    public sealed class BrandListParams : ListParams
    {
        /// <summary>Part of the name or one of its aliases.</summary>
        public string? Search { get; set; }

        /// <summary>A country name, matched exactly.</summary>
        public string? Country { get; set; }

        internal override void AddFilters(List<KeyValuePair<string, string>> q)
        {
            Add(q, "search", Search);
            Add(q, "country", Country);
        }
    }

    /// <summary>Filters for <see cref="IGamingToolsClient.ListNewsAsync"/>.</summary>
    public sealed class NewsListParams : ListParams
    {
        /// <summary>A studio or regulator slug.</summary>
        public string? BrandSlug { get; set; }

        /// <summary>ISO 639-1 language of the original article, such as "en".</summary>
        public string? Language { get; set; }

        /// <summary>Earliest publication time, ISO 8601, inclusive.</summary>
        public string? PublishedAfter { get; set; }

        /// <summary>Latest publication time, ISO 8601, exclusive.</summary>
        public string? PublishedBefore { get; set; }

        internal override void AddFilters(List<KeyValuePair<string, string>> q)
        {
            Add(q, "brand_slug", BrandSlug);
            Add(q, "language", Language);
            Add(q, "published_after", PublishedAfter);
            Add(q, "published_before", PublishedBefore);
        }
    }
}
