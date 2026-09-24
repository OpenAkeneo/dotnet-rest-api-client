using System.Globalization;
using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Facade P1 — the typed values layer: <see cref="Value"/> builders must serialise to the
/// instance-confirmed wire shapes (docs/api fragments), <see cref="AttributeValue"/> readers
/// must accept exactly those shapes, and the Get/SetValue extensions must respect
/// locale/scope matching on products AND product models.
/// </summary>
public class FacadeValuesTests
{
    private static string SerializedValues(IHasProductValues owner)
        => JsonSerializer.Serialize(((ProductUuid)owner));

    private static ProductUuid ProductWith(string attribute, ValueData data, string? locale = null, string? scope = null)
    {
        var product = new ProductUuid { Uuid = "u1" };
        product.SetValue(attribute, data, locale, scope);
        return product;
    }

    // -------------------------------------------------------------------------
    // Builders → wire shapes
    // -------------------------------------------------------------------------

    [Fact]
    public void Text_SerializesAsString()
        => Assert.Contains("""
            "name":[{"locale":null,"scope":null,"data":"Cap"}]
            """.Trim(), SerializedValues(ProductWith("name", Value.Text("Cap"))));

    [Fact]
    public void Boolean_SerializesAsBool()
        => Assert.Contains("\"data\":true", SerializedValues(ProductWith("active", Value.Boolean(true))));

    [Fact]
    public void Number_SerializesInvariantly_EvenUnderGermanCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var json = SerializedValues(ProductWith("weight_raw", Value.Number(12.5m)));
            Assert.Contains("\"data\":12.5", json);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Date_SerializesAs_yyyyMMdd()
        => Assert.Contains("\"data\":\"2026-07-06\"", SerializedValues(ProductWith("release", Value.Date(new DateOnly(2026, 7, 6)))));

    [Fact]
    public void Option_And_Options_SerializeAsCodeAndCodeList()
    {
        Assert.Contains("\"data\":\"red\"", SerializedValues(ProductWith("color", Value.Option("red"))));
        Assert.Contains("\"data\":[\"red\",\"blue\"]", SerializedValues(ProductWith("colors", Value.Options("red", "blue"))));
    }

    [Fact]
    public void Metric_SerializesAmountAsInvariantString()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var json = SerializedValues(ProductWith("weight", Value.Metric(12.5m, "KILOGRAM")));
            Assert.Contains("""{"amount":"12.5","unit":"KILOGRAM"}""", json);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Prices_SerializeAsAmountCurrencyPairs()
    {
        var json = SerializedValues(ProductWith("price", Value.Prices(("EUR", 42.00m), ("USD", 45.50m))));
        Assert.Contains("""{"amount":"42.00","currency":"EUR"}""", json);
        Assert.Contains("""{"amount":"45.50","currency":"USD"}""", json);
    }

    [Fact]
    public void MediaCode_And_Assets_SerializeAsStringShapes()
    {
        Assert.Contains("\"data\":\"3/b/photo.jpg\"", SerializedValues(ProductWith("picture", Value.MediaCode("3/b/photo.jpg"))));
        Assert.Contains("\"data\":[\"a1\",\"a2\"]", SerializedValues(ProductWith("gallery", Value.Assets("a1", "a2"))));
    }

    [Fact]
    public void Raw_PassesDataThroughUnchanged()
    {
        var json = SerializedValues(ProductWith("table", Value.Raw(new[] { new Dictionary<string, object?> { ["col"] = "x" } })));
        Assert.Contains("""{"col":"x"}""", json);
    }

    // -------------------------------------------------------------------------
    // SetValue semantics
    // -------------------------------------------------------------------------

    [Fact]
    public void SetValue_CreatesValuesDictionary_WhenNull()
    {
        var product = new ProductUuid();
        Assert.Null(product.Values);
        product.SetValue("name", Value.Text("Cap"));
        Assert.NotNull(product.Values);
        Assert.Single(product.Values!["name"]);
    }

    [Fact]
    public void SetValue_ReplacesMatchingLocaleScope_AndAddsDistinctOnes()
    {
        var product = new ProductUuid();
        product.SetValue("name", Value.Text("Cap"), locale: "en_US");
        product.SetValue("name", Value.Text("Mütze"), locale: "de_DE");
        product.SetValue("name", Value.Text("Better Cap"), locale: "en_US"); // replace, not add

        var entries = product.Values!["name"];
        Assert.Equal(2, entries.Count);
        Assert.Equal("Better Cap", product.GetString("name", locale: "en_US"));
        Assert.Equal("Mütze", product.GetString("name", locale: "de_DE"));
    }

    [Fact]
    public void SetValue_ScopeAndLocale_AreIndependentAxes()
    {
        var product = new ProductUuid();
        product.SetValue("desc", Value.Text("web"), locale: "en_US", scope: "ecommerce");
        product.SetValue("desc", Value.Text("print"), locale: "en_US", scope: "print");
        product.SetValue("desc", Value.Text("global"));

        Assert.Equal(3, product.Values!["desc"].Count);
        Assert.Equal("web", product.GetString("desc", "en_US", "ecommerce"));
        Assert.Equal("print", product.GetString("desc", "en_US", "print"));
        Assert.Equal("global", product.GetString("desc"));
    }

    [Fact]
    public void SetValue_WorksOnProductModels_ViaSharedInterface()
    {
        var model = new ProductModel { Code = "tshirt" };
        model.SetValue("name", Value.Text("T-Shirt"), locale: "en_US");
        Assert.Equal("T-Shirt", model.GetString("name", "en_US"));
    }

    // -------------------------------------------------------------------------
    // GetValue matching
    // -------------------------------------------------------------------------

    [Fact]
    public void GetValue_ReturnsNull_ForMissingAttribute_OrMissingLocaleScopePair()
    {
        var product = ProductWith("name", Value.Text("Cap"), locale: "en_US");

        Assert.Null(product.GetValue("missing"));
        Assert.Null(product.GetValue("name"));                    // null-locale entry does not exist
        Assert.Null(product.GetValue("name", "de_DE"));
        Assert.NotNull(product.GetValue("name", "en_US"));
    }

    [Fact]
    public void GetValue_ExposesLocaleScopeAndRaw()
    {
        var product = ProductWith("desc", Value.Text("web"), locale: "en_US", scope: "ecommerce");
        var value = product.GetValue("desc", "en_US", "ecommerce")!.Value;

        Assert.Equal("en_US", value.Locale);
        Assert.Equal("ecommerce", value.Scope);
        Assert.Same(product.Values!["desc"][0], value.Raw);
    }

    // -------------------------------------------------------------------------
    // AttributeValue readers — deserialized wire shapes
    // -------------------------------------------------------------------------

    private static AttributeValue Read(string dataJson)
    {
        var value = JsonSerializer.Deserialize<ProductValue>($$"""{"data":{{dataJson}}}""")!;
        return new AttributeValue(value);
    }

    [Fact]
    public void TryAsText_AcceptsStrings_RejectsOthers()
    {
        Assert.True(Read("\"hello\"").TryAsText(out var text));
        Assert.Equal("hello", text);
        Assert.False(Read("42").TryAsText(out _));
    }

    [Fact]
    public void TryAsBoolean_AcceptsBools_RejectsOthers()
    {
        Assert.True(Read("true").TryAsBoolean(out var b));
        Assert.True(b);
        Assert.False(Read("\"true\"").TryAsBoolean(out _));
    }

    [Theory]
    [InlineData("42", 42)]
    [InlineData("12.5", 12.5)]
    [InlineData("\"7.25\"", 7.25)] // number attributes sometimes arrive as strings
    public void TryAsNumber_AcceptsAllNumericRuntimeShapes(string dataJson, decimal expected)
    {
        Assert.True(Read(dataJson).TryAsNumber(out var value));
        Assert.Equal(expected, value);
    }

    [Fact]
    public void TryAsNumber_RejectsNonNumeric()
        => Assert.False(Read("\"abc\"").TryAsNumber(out _));

    [Fact]
    public void TryAsMetric_AcceptsMetricShape_RejectsOthers()
    {
        Assert.True(Read("""{"amount":"12.5000","unit":"KILOGRAM"}""").TryAsMetric(out var metric));
        Assert.Equal("KILOGRAM", metric.Unit);
        Assert.Equal("12.5000", metric.Amount);
        Assert.False(Read("\"12.5\"").TryAsMetric(out _));
        Assert.False(Read("null").TryAsMetric(out _));
    }

    [Fact]
    public void TryAsPrices_AcceptsPriceCollection_RejectsOthers()
    {
        Assert.True(Read("""[{"amount":"42.00","currency":"EUR"},{"amount":null,"currency":"USD"}]""").TryAsPrices(out var prices));
        Assert.Equal(2, prices.Count);
        Assert.Equal("EUR", prices[0].Currency);
        Assert.Null(prices[1].Amount);
        Assert.False(Read("\"x\"").TryAsPrices(out _));
    }

    [Fact]
    public void TryAsStrings_AcceptsStringLists_RejectsMixedLists()
    {
        Assert.True(Read("""["red","blue"]""").TryAsStrings(out var strings));
        Assert.Equal(["red", "blue"], strings);
        Assert.False(Read("""["red",42]""").TryAsStrings(out _));
        Assert.False(Read("\"red\"").TryAsStrings(out _));
    }

    // -------------------------------------------------------------------------
    // Full write → wire → read round-trip
    // -------------------------------------------------------------------------

    [Fact]
    public void Metric_RoundTrips_ThroughSerialization()
    {
        var product = ProductWith("weight", Value.Metric(12.5m, "KILOGRAM"));

        var back = JsonSerializer.Deserialize<ProductUuid>(JsonSerializer.Serialize(product))!;
        var value = back.GetValue("weight");

        Assert.NotNull(value);
        Assert.True(value!.Value.TryAsMetric(out var metric));
        Assert.Equal("12.5", metric.Amount);
        Assert.Equal("KILOGRAM", metric.Unit);
    }

    [Fact]
    public void Prices_RoundTrip_ThroughSerialization()
    {
        var product = ProductWith("price", Value.Prices(("EUR", 42.00m)));

        var back = JsonSerializer.Deserialize<ProductUuid>(JsonSerializer.Serialize(product))!;

        Assert.True(back.GetValue("price")!.Value.TryAsPrices(out var prices));
        Assert.Equal("42.00", Assert.Single(prices).Amount);
    }
}
