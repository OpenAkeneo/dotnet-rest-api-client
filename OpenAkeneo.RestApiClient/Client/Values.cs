using System.Globalization;
using System.Text.Json.Serialization;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>One price entry of a <c>pim_catalog_price_collection</c> value.</summary>
    public sealed record PriceValue(
        [property: JsonPropertyName("amount")] string? Amount,
        [property: JsonPropertyName("currency")] string? Currency);

    /// <summary>
    /// Typed builders for attribute value data — write values without hand-assembling
    /// dictionaries. Shapes follow the instance-confirmed tables in <c>docs/api/</c>.
    /// </summary>
    public static class Value
    {
        /// <summary>Text / textarea / identifier data.</summary>
        public static ValueData Text(string text) => new(text);

        /// <summary>Boolean data.</summary>
        public static ValueData Boolean(bool value) => new(value);

        /// <summary>Number data (serialised culture-invariantly).</summary>
        public static ValueData Number(decimal value) => new(value);

        /// <summary>Date data (<c>pim_catalog_date</c>), formatted <c>yyyy-MM-dd</c>.</summary>
        public static ValueData Date(DateOnly date) => new(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        /// <summary>Simple-select / reference-data option code.</summary>
        public static ValueData Option(string code) => new(code);

        /// <summary>Multi-select / reference-data option codes.</summary>
        public static ValueData Options(params string[] codes) => new(codes.ToList());

        /// <summary>Metric data, e.g. <c>Value.Metric(12.5m, "KILOGRAM")</c>.</summary>
        public static ValueData Metric(decimal amount, string unit) => new(new Dictionary<string, object?>
        {
            ["amount"] = amount.ToString(CultureInfo.InvariantCulture),
            ["unit"] = unit
        });

        /// <summary>Price-collection data, e.g. <c>Value.Prices(("EUR", 42.00m), ("USD", 45.00m))</c>.</summary>
        public static ValueData Prices(params (string Currency, decimal Amount)[] prices) => new(prices
            .Select(p => (object?)new Dictionary<string, object?>
            {
                ["amount"] = p.Amount.ToString(CultureInfo.InvariantCulture),
                ["currency"] = p.Currency
            })
            .ToList());

        /// <summary>A media-file code (image/file attributes).</summary>
        public static ValueData MediaCode(string code) => new(code);

        /// <summary>Asset codes for an asset_collection attribute.</summary>
        public static ValueData Assets(params string[] assetCodes) => new(assetCodes.ToList());

        /// <summary>Escape hatch: raw data serialised as-is.</summary>
        public static ValueData Raw(object? data) => new(data);
    }

    /// <summary>Opaque wrapper for value data produced by the <see cref="Value"/> builders.</summary>
    public readonly struct ValueData
    {
        internal ValueData(object? data) => Data = data;

        internal object? Data { get; }
    }

    /// <summary>
    /// A read view over one <see cref="ProductValue"/>: typed accessors over the polymorphic
    /// <c>Data</c> (no serializer round-trips for scalars).
    /// </summary>
    public readonly struct AttributeValue
    {
        internal AttributeValue(ProductValue raw) => Raw = raw;

        /// <summary>The underlying value (locale, scope, raw data, linked data).</summary>
        public ProductValue Raw { get; }

        /// <summary>Locale this value applies to, or <c>null</c>.</summary>
        public string? Locale => Raw.Locale;

        /// <summary>Channel scope this value applies to, or <c>null</c>.</summary>
        public string? Scope => Raw.Scope;

        /// <summary>Text-like data (<c>string</c>-shaped attribute types).</summary>
        public bool TryAsText(out string text)
        {
            if (Raw.Data is string s) { text = s; return true; }
            text = string.Empty;
            return false;
        }

        /// <summary>Boolean data.</summary>
        public bool TryAsBoolean(out bool value)
        {
            if (Raw.Data is bool b) { value = b; return true; }
            value = false;
            return false;
        }

        /// <summary>Numeric data (<c>long</c>/<c>double</c>/<c>decimal</c> runtime shapes).</summary>
        public bool TryAsNumber(out decimal value)
        {
            switch (Raw.Data)
            {
                case long l: value = l; return true;
                case double d: value = (decimal)d; return true;
                case decimal m: value = m; return true;
                case string s when decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed):
                    value = parsed; return true;
                default: value = 0; return false;
            }
        }

        /// <summary>Metric data (<c>{ amount, unit }</c>).</summary>
        public bool TryAsMetric(out MetricValue metric)
        {
            // Read amount/unit directly out of the already-parsed dictionary rather than
            // round-tripping the whole thing through GetData<MetricValue>: Akeneo does not
            // consistently send "amount" as a JSON string — a bare JSON number deserializes to
            // long/double here (see PolymorphicDataConverter), and MetricValue.Amount is a
            // string, so re-serializing and deserializing through JsonSerializer throws instead
            // of returning false. AsAmountString handles both shapes.
            if (Raw.Data is Dictionary<string, object?> dict
                && dict.TryGetValue("unit", out var unitObj) && unitObj is string unit
                && dict.TryGetValue("amount", out var amountObj) && AsAmountString(amountObj) is { } amount)
            {
                metric = new MetricValue { Amount = amount, Unit = unit };
                return true;
            }
            metric = new MetricValue();
            return false;
        }

        /// <summary>Price-collection data.</summary>
        public bool TryAsPrices(out IReadOnlyList<PriceValue> prices)
        {
            // Same reasoning as TryAsMetric: read each entry's fields directly rather than
            // round-tripping through GetData<List<PriceValue>>, which throws on a numeric amount.
            if (Raw.Data is List<object?> entries && entries.All(x => x is Dictionary<string, object?>))
            {
                var list = new List<PriceValue>(entries.Count);
                foreach (var entry in entries)
                {
                    var dict = (Dictionary<string, object?>)entry!;
                    dict.TryGetValue("currency", out var currencyObj);
                    var amount = dict.TryGetValue("amount", out var amountObj) ? AsAmountString(amountObj) : null;
                    list.Add(new PriceValue(amount, currencyObj as string));
                }
                prices = list;
                return true;
            }
            prices = Array.Empty<PriceValue>();
            return false;
        }

        /// <summary>
        /// Coerces a parsed "amount" field to the string form <see cref="MetricValue.Amount"/>/
        /// <see cref="PriceValue.Amount"/> expect, whether Akeneo sent it as a JSON string or a
        /// JSON number (long/double per <c>PolymorphicDataConverter</c>). Returns <c>null</c> for
        /// any other shape (e.g. missing, object, array) rather than throwing.
        /// </summary>
        private static string? AsAmountString(object? amount) => amount switch
        {
            string s => s,
            long l => l.ToString(CultureInfo.InvariantCulture),
            double d => d.ToString(CultureInfo.InvariantCulture),
            decimal m => m.ToString(CultureInfo.InvariantCulture),
            _ => null
        };

        /// <summary>List-of-strings data (multiselect, asset/record collections).</summary>
        public bool TryAsStrings(out IReadOnlyList<string> values)
        {
            if (Raw.Data is List<object?> list && list.All(x => x is string))
            {
                values = list.Cast<string>().ToList();
                return true;
            }
            values = Array.Empty<string>();
            return false;
        }

        /// <summary>Best-effort string projection (see <see cref="ProductValue.GetStringData"/>).</summary>
        public string? AsString() => Raw.GetStringData();
    }

    /// <summary>Typed value access for products and product models.</summary>
    public static class ProductValuesExtensions
    {
        /// <summary>Returns the value for <paramref name="attribute"/> matching the locale/scope pair, or <c>null</c>.</summary>
        public static AttributeValue? GetValue(this IHasProductValues owner, string attribute, string? locale = null, string? scope = null)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentException.ThrowIfNullOrEmpty(attribute);

            if (owner.Values is null || !owner.Values.TryGetValue(attribute, out var entries))
                return null;

            var match = entries.FirstOrDefault(v => v.Locale == locale && v.Scope == scope);
            return match is null ? null : new AttributeValue(match);
        }

        /// <summary>Shorthand for <c>GetValue(...)?.AsString()</c>.</summary>
        public static string? GetString(this IHasProductValues owner, string attribute, string? locale = null, string? scope = null)
            => owner.GetValue(attribute, locale, scope)?.AsString();

        /// <summary>
        /// Sets (replaces or adds) the value for <paramref name="attribute"/> at the locale/scope
        /// pair. Build <paramref name="data"/> with the <see cref="Value"/> builders.
        /// </summary>
        public static void SetValue(this IHasProductValues owner, string attribute, ValueData data, string? locale = null, string? scope = null)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentException.ThrowIfNullOrEmpty(attribute);

            owner.Values ??= new Dictionary<string, List<ProductValue>>();
            if (!owner.Values.TryGetValue(attribute, out var entries))
                owner.Values[attribute] = entries = new List<ProductValue>();

            var existing = entries.FirstOrDefault(v => v.Locale == locale && v.Scope == scope);
            if (existing is null)
                entries.Add(new ProductValue { Locale = locale, Scope = scope, Data = data.Data });
            else
                existing.Data = data.Data;
        }
    }
}
