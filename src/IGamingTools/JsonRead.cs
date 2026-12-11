using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace IGamingTools
{
    /// <summary>Tolerant readers for typed properties: a missing, null or mistyped field gives null, never an exception.</summary>
    internal static class JsonRead
    {
        public static JsonElement? Prop(JsonElement obj, string name)
        {
            if (obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var v) &&
                v.ValueKind != JsonValueKind.Null && v.ValueKind != JsonValueKind.Undefined)
            {
                return v;
            }
            return null;
        }

        public static string? Str(JsonElement obj, string name)
        {
            var v = Prop(obj, name);
            if (v is null)
            {
                return null;
            }
            return v.Value.ValueKind switch
            {
                JsonValueKind.String => v.Value.GetString(),
                JsonValueKind.Number => v.Value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null,
            };
        }

        public static long? Long(JsonElement obj, string name)
        {
            var v = Prop(obj, name);
            if (v is null)
            {
                return null;
            }
            if (v.Value.ValueKind == JsonValueKind.Number && v.Value.TryGetInt64(out var n))
            {
                return n;
            }
            if (v.Value.ValueKind == JsonValueKind.String &&
                long.TryParse(v.Value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            {
                return n;
            }
            return null;
        }

        public static bool? Bool(JsonElement obj, string name)
        {
            var v = Prop(obj, name);
            return v?.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null,
            };
        }

        public static IReadOnlyList<string> Strings(JsonElement obj, string name)
        {
            var list = new List<string>();
            var v = Prop(obj, name);
            if (v?.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in v.Value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        list.Add(item.GetString()!);
                    }
                }
            }
            return list;
        }

        public static IReadOnlyList<T> Objects<T>(JsonElement obj, string name, System.Func<JsonElement, T> make)
        {
            var list = new List<T>();
            var v = Prop(obj, name);
            if (v?.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in v.Value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                    {
                        list.Add(make(item));
                    }
                }
            }
            return list;
        }

        public static BrandRef? Ref(JsonElement obj, string name)
        {
            var v = Prop(obj, name);
            return v?.ValueKind == JsonValueKind.Object ? new BrandRef(v.Value) : null;
        }

        /// <summary>Words any JSON value as text, the way the other clients do.</summary>
        public static string Text(JsonElement v) => v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? string.Empty,
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => "null",
            _ => v.GetRawText(),
        };
    }
}
