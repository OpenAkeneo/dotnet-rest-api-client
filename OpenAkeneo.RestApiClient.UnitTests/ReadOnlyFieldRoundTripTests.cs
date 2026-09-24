using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient.UnitTests;

/// <summary>
/// Locks the fix for: server-computed, response-only fields ("_links" via <see cref="HalItemLinks"/>/
/// <see cref="HalLinks"/>, and "updated"/"created" timestamps) must never be re-emitted on write,
/// regardless of value — not just when null. Previously these used
/// <c>JsonIgnoreCondition.WhenWritingNull</c>, which only omits a null value; since every real GET
/// response populates them, the idiomatic fetch -&gt; mutate -&gt; save round trip silently echoed them
/// back on PATCH/POST and Akeneo rejected the request with a 422 ("invalid format" / "does not exist").
/// </summary>
public class ReadOnlyFieldRoundTripTests
{
    // -------------------------------------------------------------------------
    // HalItemLinks ("_links" on individual resources, e.g. AssetAttribute, Category, Family, ...)
    // -------------------------------------------------------------------------

    [Fact]
    public void ItemLinks_PopulatedFromGet_NeverReemittedOnWrite()
    {
        // Shape of a real GET response for an asset-family attribute, per the bug report repro.
        const string getResponseJson = """
            {
              "code": "media",
              "type": "media_file",
              "_links": { "self": { "href": "https://example.com/api/rest/v1/asset-families/x/attributes/media" } }
            }
            """;

        var attr = JsonSerializer.Deserialize<AssetAttribute>(getResponseJson)!;

        // Links must still be populated after the GET-shaped deserialize (existing consumers rely on this).
        Assert.NotNull(attr.Links);
        Assert.Equal("https://example.com/api/rest/v1/asset-families/x/attributes/media", attr.Links!.Self!.Href);

        // The idiomatic fetch -> mutate -> save round trip must not re-send "_links".
        var writtenJson = JsonSerializer.Serialize(attr);
        Assert.DoesNotContain("_links", writtenJson);
    }

    [Fact]
    public void ItemLinks_ExplicitlySetByCaller_StillNeverSerialized()
    {
        // Even if a caller sets Links directly (not just via deserialization), it must not round-trip.
        var attr = new AssetAttribute { Links = new HalItemLinks { Self = new HalHref { Href = "https://example.com/x" } } };

        Assert.DoesNotContain("_links", JsonSerializer.Serialize(attr));
    }

    [Fact]
    public void ItemLinks_Null_OmittedAsBefore()
    {
        var attr = new AssetAttribute();
        Assert.DoesNotContain("_links", JsonSerializer.Serialize(attr));
    }

    [Fact]
    public void BaseLinks_OnListResponses_NeverReemittedOnWrite()
    {
        // HalBaseInheritance covers list envelopes (e.g. AttributeGroupList); same contract applies.
        var list = JsonSerializer.Deserialize<AttributeGroupList>(
            """{"_links":{"self":{"href":"https://example.com/x"}}}""")!;

        Assert.NotNull(list.Links);
        Assert.DoesNotContain("_links", JsonSerializer.Serialize(list));
    }

    // -------------------------------------------------------------------------
    // "updated" / "created" — same root cause, observed on Category per the bug report.
    // -------------------------------------------------------------------------

    [Fact]
    public void Category_Updated_PopulatedFromGet_NeverReemittedOnWrite()
    {
        var category = JsonSerializer.Deserialize<Category>(
            """{"code":"media","updated":"2024-03-15T10:30:00+00:00"}""")!;

        Assert.NotNull(category.Updated);
        Assert.DoesNotContain("\"updated\"", JsonSerializer.Serialize(category));
    }

    [Fact]
    public void Asset_CreatedAndUpdated_PopulatedFromGet_NeverReemittedOnWrite()
    {
        var asset = JsonSerializer.Deserialize<Asset>(
            """{"code":"x","created":"2024-03-15T10:30:00+00:00","updated":"2024-03-15T11:00:00+00:00"}""")!;

        Assert.NotNull(asset.Created);
        Assert.NotNull(asset.Updated);

        var writtenJson = JsonSerializer.Serialize(asset);
        Assert.DoesNotContain("\"created\"", writtenJson);
        Assert.DoesNotContain("\"updated\"", writtenJson);
    }

    [Fact]
    public void ReferenceEntityRecord_EpochTimestamps_PopulatedFromGet_NeverReemittedOnWrite()
    {
        // Reference-entity records use epoch-seconds (EpochSecondsConverter) rather than ISO-8601.
        var record = JsonSerializer.Deserialize<ReferenceEntityRecord>(
            """{"code":"x","created":1710498600,"updated":1710502200}""")!;

        Assert.NotNull(record.Created);
        Assert.NotNull(record.Updated);

        var writtenJson = JsonSerializer.Serialize(record);
        Assert.DoesNotContain("\"created\"", writtenJson);
        Assert.DoesNotContain("\"updated\"", writtenJson);
    }
}
