# Migrating from AkeneoContext to AkeneoClient — OpenAkeneo.RestApiClient

Since 0.10.0 the flat `AkeneoContext` surface is `[Obsolete]` and delegates into the
`AkeneoClient` facade; it is removed in 1.0.0. This table maps every flat method to its
replacement, generated from the compiled v0.10.0 `[Obsolete]` messages — do not edit by hand.

**How to migrate:**
1. Reach the facade from an existing context: `var client = context.Client;` (same connection,
   same token) — or construct/inject `AkeneoClient` directly and delete the context.
2. Replace call sites using the table below (the compiler shows the same replacement in each
   `[Obsolete]` warning).
3. Return-type changes to be aware of: HAL list wrappers (`ChannelList`, `ProductUuidList`, …)
   become `Page<T>` (`HasNext`/`GetNextAsync`) or `StreamAsync(...)`/`.ToListAsync()`;
   `List<BulkItemResult>` becomes `BulkResult` (`AllSucceeded`/`Failures`); media uploads take
   a typed `MediaTarget` instead of raw JSON strings; `Get*Async` on missing entities still
   throws — use `GetOrDefaultAsync` where you caught 404s before.

`Client` in the right-hand column is the `AkeneoContext.Client` bridge property or your own
`AkeneoClient` instance.

## Assets

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `GetAssetFamilyListFullAsync()` | `Client.AssetFamilies.StreamAsync().ToListAsync()` |
| `StreamAssetFamiliesAsync()` | `Client.AssetFamilies.StreamAsync()` |
| `GetAssetFamilyListAsync(string searchAfter)` | `Client.AssetFamilies.ListAsync() and Page.GetNextAsync()` |
| `GetAssetFamilyListAsync(Dictionary<string, string> queryParameters)` | `Client.AssetFamilies.ListAsync()` |
| `GetAssetFamilyAsync(string assetFamilyCode)` | `Client.AssetFamilies[assetFamilyCode].GetAsync()` |
| `CreateOrUpdateAssetFamilyAsync(AssetFamily assetFamily)` | `Client.AssetFamilies.UpsertAsync(assetFamily)` |
| `GetAssetAttributeListAsync(string assetFamilyCode)` | `Client.AssetFamilies[assetFamilyCode].Attributes.ListAsync()` |
| `GetAssetAttributeAsync(string assetFamilyCode, string assetAttributeCode)` | `Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].GetAsync()` |
| `CreateOrUpdateAssetAttributeAsync(string assetFamilyCode, AssetAttribute assetAttribute)` | `Client.AssetFamilies[assetFamilyCode].Attributes.UpsertAsync(attribute)` |
| `GetAssetAttributeOptionListAsync(string assetFamilyCode, string assetAttributeCode)` | `Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].Options.ListAsync()` |
| `GetAssetAttributeOptionAsync(string assetFamilyCode, string assetAttributeCode, string optionCode)` | `Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].Options.GetAsync(optionCode)` |
| `CreateOrUpdateAssetAttributeOptionAsync(string assetFamilyCode, string assetAttributeCode, AssetAttributeOption option)` | `Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].Options.UpsertAsync(option)` |
| `DownloadAssetMediaFileAsync(string mediaFileCode)` | `Client.AssetFamilies.MediaFiles.DownloadAsync(mediaFileCode)` |
| `DownloadAssetMediaFileStreamAsync(string mediaFileCode)` | `Client.AssetFamilies.MediaFiles.OpenReadAsync(mediaFileCode)` |
| `UploadAssetMediaFileAsync(byte[] fileBytes, string fileName, string contentType)` | `Client.AssetFamilies.MediaFiles.UploadAsync(fileBytes, fileName, contentType)` |
| `StreamAssetsAsync(string assetFamilyCode, string search, string searchAfter)` | `Client.AssetFamilies[assetFamilyCode].Assets.StreamAsync(new AssetQuery { ... })` |
| `GetAssetListFullAsync(string assetFamilyCode, string search, string searchAfter)` | `Client.AssetFamilies[assetFamilyCode].Assets.StreamAsync(new AssetQuery { ... }).ToListAsync()` |
| `GetAssetListAsync(string assetFamilyCode, Dictionary<string, string> queryParameters)` | `Client.AssetFamilies[assetFamilyCode].Assets.ListAsync(new AssetQuery { ... })` |
| `GetAssetListAsync(string assetFamilyCode, int limit, string search, string searchAfter)` | `Client.AssetFamilies[assetFamilyCode].Assets.ListAsync(new AssetQuery { ... })` |
| `GetAssetAsync(string assetFamilyCode, string code)` | `Client.AssetFamilies[assetFamilyCode].Assets[code].GetAsync()` |
| `CreateOrUpdateAssetAsync(string assetFamilyCode, Asset asset)` | `Client.AssetFamilies[assetFamilyCode].Assets.UpsertAsync(asset)` |
| `DeleteAssetAsync(string assetFamilyCode, string code)` | `Client.AssetFamilies[assetFamilyCode].Assets[code].DeleteAsync()` |

## Association Types

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamAssociationTypesAsync(bool withCount)` | `Client.AssociationTypes.StreamAsync(new ListQuery { WithCount = ... })` |
| `GetAssociationTypeListFullAsync(bool withCount)` | `Client.AssociationTypes.StreamAsync(new ListQuery { WithCount = ... }).ToListAsync()` |
| `GetAssociationTypeListAsync(Dictionary<string, string> queryParameters)` | `Client.AssociationTypes.ListAsync(new ListQuery { ... })` |
| `GetAssociationTypeListAsync(int page, int limit, bool withCount)` | `Client.AssociationTypes.ListAsync(new ListQuery { PageSize = ..., WithCount = ... })` |
| `GetAssociationTypeAsync(string code)` | `Client.AssociationTypes[code].GetAsync()` |
| `CreateOrUpdateAssociationTypeAsync(AssociationType associationType)` | `Client.AssociationTypes.UpsertAsync(associationType)` |
| `CreateAssociationTypeAsync(AssociationType associationType)` | `Client.AssociationTypes.CreateAsync(associationType)` |

## Attributes

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamAttributesAsync(string search, bool withCount, bool withTableSelectOptions)` | `Client.Attributes.StreamAsync(new AttributeQuery { ... })` |
| `GetAttributeListFullAsync(string search, bool withCount, bool withTableSelectOptions)` | `Client.Attributes.StreamAsync(new AttributeQuery { ... }).ToListAsync()` |
| `GetAttributeListAsync(Dictionary<string, string> queryParameters)` | `Client.Attributes.ListAsync(new AttributeQuery { ... })` |
| `GetAttributeListAsync(int page, int limit, string search, bool withCount, bool withTableSelectOptions)` | `Client.Attributes.ListAsync(new AttributeQuery { ... })` |
| `GetAttributeAsync(string attributeCode)` | `Client.Attributes[attributeCode].GetAsync()` |
| `CreateOrUpdateAttributeAsync(AkeneoAttribute attribute)` | `Client.Attributes.UpsertAsync(attribute)` |
| `CreateAttributeAsync(AkeneoAttribute attribute)` | `Client.Attributes.CreateAsync(attribute)` |
| `StreamAttributeOptionsAsync(string attributeCode, bool withCount)` | `Client.Attributes[attributeCode].Options.StreamAsync(new ListQuery { WithCount = ... })` |
| `GetAttributeOptionListFullAsync(string attributeCode, bool withCount)` | `Client.Attributes[attributeCode].Options.StreamAsync(new ListQuery { WithCount = ... }).ToListAsync()` |
| `GetAttributeOptionListAsync(string attributeCode, Dictionary<string, string> queryParameters)` | `Client.Attributes[attributeCode].Options.ListAsync(new ListQuery { ... })` |
| `GetAttributeOptionListAsync(string attributeCode, int page, int limit, bool withCount)` | `Client.Attributes[attributeCode].Options.ListAsync(new ListQuery { PageSize = ..., WithCount = ... })` |
| `GetAttributeOptionAsync(string attributeCode, string attributeOptionCode)` | `Client.Attributes[attributeCode].Options[attributeOptionCode].GetAsync()` |
| `CreateOrUpdateAttributeOptionAsync(string attributeCode, AttributeOption attributeOption)` | `Client.Attributes[attributeCode].Options.UpsertAsync(option)` |
| `CreateAttributeOptionAsync(string attributeCode, AttributeOption attributeOption)` | `Client.Attributes[attributeCode].Options.CreateAsync(option)` |
| `StreamAttributeGroupsAsync(string search, bool withCount)` | `Client.Attributes.Groups.StreamAsync(new SearchListQuery { ... })` |
| `GetAttributeGroupListFullAsync(string search, bool withCount)` | `Client.Attributes.Groups.StreamAsync(new SearchListQuery { ... }).ToListAsync()` |
| `GetAttributeGroupListAsync(Dictionary<string, string> queryParameters)` | `Client.Attributes.Groups.ListAsync(new SearchListQuery { ... })` |
| `GetAttributeGroupListAsync(int page, int limit, string search, bool withCount)` | `Client.Attributes.Groups.ListAsync(new SearchListQuery { ... })` |
| `GetAttributeGroupAsync(string code)` | `Client.Attributes.Groups[code].GetAsync()` |
| `CreateOrUpdateAttributeGroupAsync(AttributeGroup attributeGroup)` | `Client.Attributes.Groups.UpsertAsync(group)` |
| `CreateAttributeGroupAsync(AttributeGroup attributeGroup)` | `Client.Attributes.Groups.CreateAsync(group)` |

## Bulk

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `BulkCreateOrUpdateProductUuidsAsync(IEnumerable<ProductUuid> products)` | `Client.Products.UpsertManyAsync(products) (returns BulkResult)` |
| `BulkCreateOrUpdateProductIdentifiersAsync(IEnumerable<ProductIdentifier> products)` | `Client.Products.UpsertManyAsync(products) (returns BulkResult)` |
| `BulkCreateOrUpdateProductModelsAsync(IEnumerable<ProductModel> productModels)` | `Client.Products.Models.UpsertManyAsync(productModels) (returns BulkResult)` |
| `BulkCreateOrUpdateFamiliesAsync(IEnumerable<Family> families)` | `Client.Families.UpsertManyAsync(families) (returns BulkResult)` |
| `BulkCreateOrUpdateFamilyVariantsAsync(string familyCode, IEnumerable<FamilyVariant> variants)` | `Client.Families[familyCode].Variants.UpsertManyAsync(variants) (returns BulkResult)` |
| `BulkCreateOrUpdateAttributesAsync(IEnumerable<AkeneoAttribute> attributes)` | `Client.Attributes.UpsertManyAsync(attributes) (returns BulkResult)` |
| `BulkCreateOrUpdateAttributeOptionsAsync(string attributeCode, IEnumerable<AttributeOption> options)` | `Client.Attributes[attributeCode].Options.UpsertManyAsync(options) (returns BulkResult)` |
| `BulkCreateOrUpdateAttributeGroupsAsync(IEnumerable<AttributeGroup> attributeGroups)` | `Client.Attributes.Groups.UpsertManyAsync(groups) (returns BulkResult)` |
| `BulkCreateOrUpdateAssociationTypesAsync(IEnumerable<AssociationType> associationTypes)` | `Client.AssociationTypes.UpsertManyAsync(associationTypes) (returns BulkResult)` |
| `BulkCreateOrUpdateChannelsAsync(IEnumerable<Channel> channels)` | `Client.Channels.UpsertManyAsync(channels) (returns BulkResult)` |
| `BulkCreateOrUpdateCategoriesAsync(IEnumerable<Category> categories)` | `Client.Categories.UpsertManyAsync(categories) (returns BulkResult)` |
| `BulkCreateOrUpdateReferenceEntityRecordsAsync(string referenceEntityCode, IEnumerable<ReferenceEntityRecord> records)` | `Client.ReferenceEntities[referenceEntityCode].Records.UpsertManyAsync(records) (returns BulkResult)` |
| `BulkCreateOrUpdateAssetsAsync(string assetFamilyCode, IEnumerable<Asset> assets)` | `Client.AssetFamilies[assetFamilyCode].Assets.UpsertManyAsync(assets) (returns BulkResult)` |

## Catalogs

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `GetCatalogListAsync(int page, int limit)` | `Client.Catalogs.ListAsync(new ListQuery { PageSize = ... })` |
| `StreamCatalogsAsync()` | `Client.Catalogs.StreamAsync()` |
| `GetCatalogListFullAsync()` | `Client.Catalogs.StreamAsync().ToListAsync()` |
| `GetCatalogAsync(string id)` | `Client.Catalogs[id].GetAsync()` |
| `GetCatalogProductUuidListAsync(string catalogId, int limit, string searchAfter)` | `Client.Catalogs[catalogId].Products.ListUuidsAsync(pageSize)` |
| `GetCatalogProductListAsync(string catalogId, int limit, string searchAfter)` | `Client.Catalogs[catalogId].Products.ListAsync(pageSize)` |
| `StreamCatalogProductUuidsAsync(string catalogId)` | `Client.Catalogs[catalogId].Products.StreamUuidsAsync()` |
| `GetCatalogProductUuidListFullAsync(string catalogId)` | `Client.Catalogs[catalogId].Products.StreamUuidsAsync().ToListAsync()` |
| `StreamCatalogProductsAsync(string catalogId)` | `Client.Catalogs[catalogId].Products.StreamAsync()` |
| `GetCatalogProductListFullAsync(string catalogId)` | `Client.Catalogs[catalogId].Products.StreamAsync().ToListAsync()` |
| `GetCatalogProductAsync(string catalogId, string uuid)` | `Client.Catalogs[catalogId].Products.GetAsync(uuid)` |
| `GetCatalogMappedProductListAsync(string catalogId, int limit, string searchAfter)` | `Client.Catalogs[catalogId].Mapped.GetProductsRawAsync(pageSize, searchAfter)` |
| `GetCatalogMappedModelListAsync(string catalogId, int limit, string searchAfter)` | `Client.Catalogs[catalogId].Mapped.GetModelsRawAsync(pageSize, searchAfter)` |
| `GetCatalogMappedVariantListAsync(string catalogId, string modelCode, int limit, string searchAfter)` | `Client.Catalogs[catalogId].Mapped.GetModelVariantsRawAsync(modelCode, pageSize, searchAfter)` |
| `GetCatalogMappingSchemaAsync(string catalogId)` | `Client.Catalogs[catalogId].MappingSchema.GetAsync()` |
| `CreateCatalogAsync(Catalog catalog)` | `Client.Catalogs.CreateAsync(catalog)` |
| `UpdateCatalogAsync(string catalogId, Catalog catalog)` | `Client.Catalogs[catalogId].UpsertAsync(catalog)` |
| `DeleteCatalogAsync(string catalogId)` | `Client.Catalogs[catalogId].DeleteAsync()` |
| `DuplicateCatalogAsync(string catalogId)` | `Client.Catalogs[catalogId].DuplicateAsync()` |
| `SetCatalogMappingSchemaAsync(string catalogId, string schemaJson)` | `Client.Catalogs[catalogId].MappingSchema.SetAsync(schemaJson)` |
| `DeleteCatalogMappingSchemaAsync(string catalogId)` | `Client.Catalogs[catalogId].MappingSchema.DeleteAsync()` |

## Categories

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamCategoriesAsync(string search, bool withCount, bool withPosition, bool withEnrichedAttributes)` | `Client.Categories.StreamAsync(new CategoryQuery { ... })` |
| `GetCategoryListFullAsync(string search, bool withCount, bool withPosition, bool withEnrichedAttributes)` | `Client.Categories.StreamAsync(new CategoryQuery { ... }).ToListAsync()` |
| `GetCategoryListAsync(Dictionary<string, string> queryParameters)` | `Client.Categories.ListAsync(new CategoryQuery { ... })` |
| `GetCategoryListAsync(int page, int limit, string search, bool withCount, bool withPosition, bool withEnrichedAttributes)` | `Client.Categories.ListAsync(new CategoryQuery { ... })` |
| `GetCategoryAsync(string code, Dictionary<string, string> queryParameters)` | `Client.Categories[code].GetAsync(...)` |
| `GetCategoryAsync(string code, bool withPosition, bool withEnrichedAttributes)` | `Client.Categories[code].GetAsync(withPosition, withEnrichedAttributes)` |
| `DownloadCategoryMediaFileAsync(string filePath)` | `Client.Categories.MediaFiles.DownloadAsync(filePath)` |
| `DownloadCategoryMediaFileStreamAsync(string filePath)` | `Client.Categories.MediaFiles.OpenReadAsync(filePath)` |
| `CreateOrUpdateCategoryAsync(Category category)` | `Client.Categories.UpsertAsync(category)` |
| `CreateCategoryAsync(Category category)` | `Client.Categories.CreateAsync(category)` |
| `UploadCategoryMediaFileAsync(byte[] fileBytes, string fileName, string contentType, string categoryJson)` | `Client.Categories.MediaFiles.UploadAsync(bytes, fileName, contentType, MediaTarget.Category(...))` |

## Channels

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamChannelsAsync(bool withCount)` | `Client.Channels.StreamAsync(new ListQuery { WithCount = ... })` |
| `GetChannelListFullAsync(bool withCount)` | `Client.Channels.StreamAsync(new ListQuery { WithCount = ... }).ToListAsync()` |
| `GetChannelListAsync(Dictionary<string, string> queryParameters)` | `Client.Channels.ListAsync(new ListQuery { ... })` |
| `GetChannelListAsync(int page, int limit, bool withCount)` | `Client.Channels.ListAsync(new ListQuery { PageSize = ..., WithCount = ... })` |
| `GetChannelAsync(string channelCode)` | `Client.Channels[channelCode].GetAsync()` |
| `CreateOrUpdateChannelAsync(Channel channel)` | `Client.Channels.UpsertAsync(channel)` |
| `CreateChannelAsync(Channel channel)` | `Client.Channels.CreateAsync(channel)` |
| `StreamLocalesAsync(bool withCount)` | `Client.Locales.StreamAsync(new ListQuery { WithCount = ... })` |
| `GetLocaleListFullAsync(bool withCount)` | `Client.Locales.StreamAsync(new ListQuery { WithCount = ... }).ToListAsync()` |
| `GetLocaleListAsync(Dictionary<string, string> queryParameters)` | `Client.Locales.ListAsync(new ListQuery { ... })` |
| `GetLocaleListAsync(int page, int limit, bool withCount)` | `Client.Locales.ListAsync(new ListQuery { PageSize = ..., WithCount = ... })` |
| `GetLocaleAsync(string localeCode)` | `Client.Locales.GetAsync(localeCode)` |
| `StreamCurrenciesAsync(bool withCount)` | `Client.Currencies.StreamAsync(new ListQuery { WithCount = ... })` |
| `GetCurrencyListFullAsync(bool withCount)` | `Client.Currencies.StreamAsync(new ListQuery { WithCount = ... }).ToListAsync()` |
| `GetCurrencyListAsync(Dictionary<string, string> queryParameters)` | `Client.Currencies.ListAsync(new ListQuery { ... })` |
| `GetCurrencyListAsync(int page, int limit, bool withCount)` | `Client.Currencies.ListAsync(new ListQuery { PageSize = ..., WithCount = ... })` |
| `GetCurrencyAsync(string currencyCode)` | `Client.Currencies.GetAsync(currencyCode)` |
| `GetMeasurementFamilyListAsync()` | `Client.MeasurementFamilies.ListAsync()` |
| `CreateOrUpdateMeasurementFamiliesAsync(List<MeasurementFamily> measurementFamilies)` | `Client.MeasurementFamilies.UpsertManyAsync(families) for typed per-item results` |

## Families

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamFamiliesAsync(string search, bool withCount)` | `Client.Families.StreamAsync(new SearchListQuery { ... })` |
| `GetFamilyListFullAsync(string search, bool withCount)` | `Client.Families.StreamAsync(new SearchListQuery { ... }).ToListAsync()` |
| `GetFamilyListAsync(Dictionary<string, string> queryParameters)` | `Client.Families.ListAsync(new SearchListQuery { ... })` |
| `GetFamilyListAsync(int page, int limit, string search, bool withCount)` | `Client.Families.ListAsync(new SearchListQuery { ... })` |
| `GetFamilyAsync(string familyCode)` | `Client.Families[familyCode].GetAsync()` |
| `CreateOrUpdateFamilyAsync(Family family)` | `Client.Families.UpsertAsync(family)` |
| `CreateFamilyAsync(Family family)` | `Client.Families.CreateAsync(family)` |
| `StreamFamilyVariantsAsync(string familyCode, bool withCount)` | `Client.Families[familyCode].Variants.StreamAsync(new ListQuery { WithCount = ... })` |
| `GetFamilyVariantListFullAsync(string familyCode, bool withCount)` | `Client.Families[familyCode].Variants.StreamAsync(new ListQuery { WithCount = ... }).ToListAsync()` |
| `GetFamilyVariantListAsync(string familyCode, Dictionary<string, string> queryParameters)` | `Client.Families[familyCode].Variants.ListAsync(new ListQuery { ... })` |
| `GetFamilyVariantListAsync(string familyCode, int page, int limit, bool withCount)` | `Client.Families[familyCode].Variants.ListAsync(new ListQuery { PageSize = ..., WithCount = ... })` |
| `GetFamilyVariantAsync(string familyCode, string code)` | `Client.Families[familyCode].Variants[code].GetAsync()` |
| `CreateOrUpdateFamilyVariantAsync(string familyCode, FamilyVariant variant)` | `Client.Families[familyCode].Variants.UpsertAsync(variant)` |
| `CreateFamilyVariantAsync(string familyCode, FamilyVariant variant)` | `Client.Families[familyCode].Variants.CreateAsync(variant)` |

## Jobs

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `LaunchExportJobAsync(string code, bool isDryRun)` | `Client.Jobs.Exports(code).LaunchAsync(isDryRun)` |
| `LaunchImportJobAsync(string code, bool isDryRun, string importMode)` | `Client.Jobs.Imports(code).LaunchAsync(isDryRun, importMode)` |

## Products

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamProductUuidsAsync(string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.StreamAsync(new ProductQuery { ... })` |
| `GetProductUuidListFullAsync(string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.StreamAsync(new ProductQuery { ... }).ToListAsync()` |
| `GetProductUuidListAsync(Dictionary<string, string> queryParameters)` | `Client.Products.ListAsync(new ProductQuery { ... })` |
| `GetProductUuidListAsync(int page, int limit, string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.ListAsync(new ProductQuery { ... })` |
| `GetProductUuidAsync(string uuid)` | `Client.Products[uuid].GetAsync()` |
| `GetProductUuidDraftAsync(string uuid)` | `Client.Products[uuid].GetDraftAsync()` |
| `CreateOrUpdateProductUuidAsync(ProductUuid product)` | `Client.Products.UpsertAsync(product)` |
| `CreateProductUuidAsync(ProductUuid product)` | `Client.Products.CreateAsync(product)` |
| `DeleteProductUuidAsync(string uuid)` | `Client.Products[uuid].DeleteAsync()` |
| `SubmitProductUuidProposalAsync(string uuid)` | `Client.Products[uuid].SubmitProposalAsync()` |
| `SearchProductUuidsAsync(string searchBody)` | `Client.Products.SearchAsync(searchBody)` |
| `StreamProductIdentifiersAsync(string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.StreamAsync(new ProductQuery { ... }) (UUID payloads)` |
| `GetProductIdentifierListFullAsync(string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.StreamAsync(new ProductQuery { ... }).ToListAsync() (UUID payloads)` |
| `GetProductIdentifierListAsync(Dictionary<string, string> queryParameters)` | `Client.Products.ListAsync(new ProductQuery { ... }) (UUID payloads)` |
| `GetProductIdentifierListAsync(int page, int limit, string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.ListAsync(new ProductQuery { ... }) (UUID payloads)` |
| `GetProductIdentifierAsync(string identifier)` | `Client.Products.BySku(identifier).GetAsync()` |
| `GetProductIdentifierDraftAsync(string identifier)` | `Client.Products.BySku(identifier).GetDraftAsync()` |
| `CreateOrUpdateProductIdentifierAsync(ProductIdentifier product)` | `Client.Products.UpsertAsync(product)` |
| `CreateProductIdentifierAsync(ProductIdentifier product)` | `Client.Products.CreateAsync(product)` |
| `DeleteProductIdentifierAsync(string identifier)` | `Client.Products.BySku(identifier).DeleteAsync()` |
| `SubmitProductIdentifierProposalAsync(string identifier)` | `Client.Products.BySku(identifier).SubmitProposalAsync()` |
| `StreamProductModelsAsync(string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.Models.StreamAsync(new ProductQuery { ... })` |
| `GetProductModelListFullAsync(string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.Models.StreamAsync(new ProductQuery { ... }).ToListAsync()` |
| `GetProductModelListAsync(Dictionary<string, string> queryParameters)` | `Client.Products.Models.ListAsync(new ProductQuery { ... })` |
| `GetProductModelListAsync(int page, int limit, string search, string scope, string locales, bool withAssetShareLinks)` | `Client.Products.Models.ListAsync(new ProductQuery { ... })` |
| `GetProductModelAsync(string code)` | `Client.Products.Models[code].GetAsync()` |
| `GetProductModelDraftAsync(string code)` | `Client.Products.Models[code].GetDraftAsync()` |
| `CreateOrUpdateProductModelAsync(ProductModel productModel)` | `Client.Products.Models.UpsertAsync(productModel)` |
| `CreateProductModelAsync(ProductModel productModel)` | `Client.Products.Models.CreateAsync(productModel)` |
| `DeleteProductModelAsync(string code)` | `Client.Products.Models[code].DeleteAsync()` |
| `SubmitProductModelProposalAsync(string code)` | `Client.Products.Models[code].SubmitProposalAsync()` |
| `StreamProductMediaFilesAsync()` | `Client.Products.MediaFiles.StreamAsync()` |
| `GetProductMediaFileListFullAsync()` | `Client.Products.MediaFiles.StreamAsync().ToListAsync()` |
| `GetProductMediaFileListAsync(Dictionary<string, string> queryParameters)` | `Client.Products.MediaFiles.ListAsync(new MediaFileQuery { ... })` |
| `GetProductMediaFileListAsync(int page, int limit, bool withCount)` | `Client.Products.MediaFiles.ListAsync(new MediaFileQuery { ... })` |
| `GetProductMediaFileAsync(string code)` | `Client.Products.MediaFiles[code].GetAsync()` |
| `DownloadProductMediaFileAsync(string code)` | `Client.Products.MediaFiles[code].DownloadAsync()` |
| `DownloadProductMediaFileStreamAsync(string code)` | `Client.Products.MediaFiles[code].OpenReadAsync()` |
| `UploadProductMediaFileAsync(byte[] fileBytes, string fileName, string contentType, string productJson, string productModelJson)` | `Client.Products.MediaFiles.UploadAsync(bytes, fileName, contentType, MediaTarget.Product(...) or MediaTarget.ProductModel(...))` |

## Reference Entities

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `GetReferenceEntityListFullAsync()` | `Client.ReferenceEntities.StreamAsync().ToListAsync()` |
| `GetReferenceEntityListAsync(string searchAfter)` | `Client.ReferenceEntities.ListAsync() and Page.GetNextAsync()` |
| `GetReferenceEntityListAsync(Dictionary<string, string> queryParameters)` | `Client.ReferenceEntities.ListAsync()` |
| `GetReferenceEntityAsync(string referenceEntityCode)` | `Client.ReferenceEntities[referenceEntityCode].GetAsync()` |
| `CreateOrUpdateReferenceEntityAsync(ReferenceEntity referenceEntity)` | `Client.ReferenceEntities.UpsertAsync(referenceEntity)` |
| `GetReferenceEntityAttributeListAsync(string referenceEntityCode)` | `Client.ReferenceEntities[referenceEntityCode].Attributes.ListAsync()` |
| `GetReferenceEntityAttributeAsync(string referenceEntityCode, string attributeCode)` | `Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].GetAsync()` |
| `CreateOrUpdateReferenceEntityAttributeAsync(string referenceEntityCode, ReferenceEntityAttribute attribute)` | `Client.ReferenceEntities[referenceEntityCode].Attributes.UpsertAsync(attribute)` |
| `GetReferenceEntityAttributeOptionListAsync(string referenceEntityCode, string attributeCode)` | `Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].Options.ListAsync()` |
| `GetReferenceEntityAttributeOptionAsync(string referenceEntityCode, string attributeCode, string optionCode)` | `Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].Options.GetAsync(optionCode)` |
| `CreateOrUpdateReferenceEntityAttributeOptionAsync(string referenceEntityCode, string attributeCode, ReferenceEntityAttributeOption option)` | `Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].Options.UpsertAsync(option)` |
| `StreamReferenceEntityRecordsAsync(string referenceEntityCode, string search, string channel, string locales, string searchAfter)` | `Client.ReferenceEntities[referenceEntityCode].Records.StreamAsync(new RecordQuery { ... })` |
| `GetReferenceEntityRecordListFullAsync(string referenceEntityCode, string search, string channel, string locales, string searchAfter)` | `Client.ReferenceEntities[referenceEntityCode].Records.StreamAsync(new RecordQuery { ... }).ToListAsync()` |
| `GetReferenceEntityRecordListAsync(string referenceEntityCode, Dictionary<string, string> queryParameters)` | `Client.ReferenceEntities[referenceEntityCode].Records.ListAsync(new RecordQuery { ... })` |
| `GetReferenceEntityRecordListAsync(string referenceEntityCode, string search, string channel, string locales, string searchAfter)` | `Client.ReferenceEntities[referenceEntityCode].Records.ListAsync(new RecordQuery { ... })` |
| `GetReferenceEntityRecordAsync(string referenceEntityCode, string recordCode)` | `Client.ReferenceEntities[referenceEntityCode].Records[recordCode].GetAsync()` |
| `CreateOrUpdateReferenceEntityRecordAsync(string referenceEntityCode, ReferenceEntityRecord record)` | `Client.ReferenceEntities[referenceEntityCode].Records.UpsertAsync(record)` |
| `GetAllReferenceEntityRecordListAsync(Dictionary<string, string> queryParameters)` | `Client.ReferenceEntities.AllRecords.ListAsync(referenceEntity, new RecordQuery { ... })` |
| `StreamAllReferenceEntityRecordsAsync(string referenceEntity, string search)` | `Client.ReferenceEntities.AllRecords.StreamAsync(referenceEntity, new RecordQuery { ... })` |
| `DownloadReferenceEntityMediaFileAsync(string mediaFileCode)` | `Client.ReferenceEntities.MediaFiles.DownloadAsync(mediaFileCode)` |
| `DownloadReferenceEntityMediaFileStreamAsync(string mediaFileCode)` | `Client.ReferenceEntities.MediaFiles.OpenReadAsync(mediaFileCode)` |
| `UploadReferenceEntityMediaFileAsync(byte[] fileBytes, string fileName, string contentType)` | `Client.ReferenceEntities.MediaFiles.UploadAsync(fileBytes, fileName, contentType)` |

## Rules

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamRuleDefinitionsAsync()` | `Client.Rules.StreamAsync(new RuleQuery { ... })` |
| `GetRuleDefinitionListFullAsync()` | `Client.Rules.StreamAsync(new RuleQuery { ... }).ToListAsync()` |
| `GetRuleDefinitionListAsync(Dictionary<string, string> queryParameters)` | `Client.Rules.ListAsync(new RuleQuery { Codes = ..., Type = ..., ExecutionType = ..., Enabled = ... })` |
| `GetRuleDefinitionListAsync(int page, int limit, bool withCount)` | `Client.Rules.ListAsync(new RuleQuery { PageSize = ..., WithCount = ... })` |
| `GetRuleDefinitionAsync(string code)` | `Client.Rules[code].GetAsync()` |
| `CreateOrReplaceRuleDefinitionAsync(RuleDefinition rule)` | `Client.Rules.UpsertAsync(rule) (PUT-replace semantics)` |

## Utilities

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `GetSystemInformationAsync()` | `Client.System.GetInformationAsync()` |
| `GetUserChannelsPermissionsAsync(string userUuid)` | `Client.System.GetUserChannelPermissionsAsync(userUuid)` |
| `GetUserLocalesPermissionsAsync(string userUuid)` | `Client.System.GetUserLocalePermissionsAsync(userUuid)` |
| `GetApiOverviewAsync()` | `Client.System.GetOverviewAsync()` |
| `GetExtensionListAsync()` | `Client.UiExtensions.ListAsync()` |
| `CreateExtensionAsync(Extension extension)` | `Client.UiExtensions.CreateAsync(extension)` |
| `UpdateExtensionAsync(string uuid, Extension extension)` | `Client.UiExtensions[uuid].UpsertAsync(extension)` |
| `DeleteExtensionAsync(string uuid)` | `Client.UiExtensions[uuid].DeleteAsync()` |
| `UpdateExtensionWithFileAsync(string uuid, byte[] fileBytes, string fileName, IReadOnlyDictionary<string, string> fields, string contentType)` | `Client.UiExtensions[uuid].UpdateWithFileAsync(fileBytes, fileName, fields, contentType)` |
| `GetModelizationSuggestionListAsync(int page, int limit)` | `Client.DataArchitect.ListSuggestionsAsync(pageSize) and Page.GetNextAsync()` |
| `GetModelizationSuggestionAsync(string uuid)` | `Client.DataArchitect.GetSuggestionAsync(uuid)` |
| `SuggestModelizationAttributeAsync(string requestJson)` | `Client.DataArchitect.SuggestAttributeAsync(requestJson)` |
| `ApproveModelizationSuggestionAsync(string uuid, string overridesJson)` | `Client.DataArchitect.ApproveSuggestionAsync(uuid, overridesJson)` |
| `DeclineModelizationSuggestionAsync(string uuid)` | `Client.DataArchitect.DeclineSuggestionAsync(uuid)` |

## Workflows

| AkeneoContext (0.x, `[Obsolete]`) | AkeneoClient replacement (`Client` = `context.Client` or your `AkeneoClient`) |
|---|---|
| `StreamWorkflowsAsync()` | `Client.Workflows.StreamAsync()` |
| `GetWorkflowListFullAsync()` | `Client.Workflows.StreamAsync().ToListAsync()` |
| `GetWorkflowListAsync(Dictionary<string, string> queryParameters)` | `Client.Workflows.ListAsync(new ListQuery { ... })` |
| `GetWorkflowListAsync(int page, int limit)` | `Client.Workflows.ListAsync(new ListQuery { PageSize = ... })` |
| `GetWorkflowAsync(string uuid)` | `Client.Workflows[uuid].GetAsync()` |
| `StreamWorkflowStepAssigneesAsync(string stepUuid)` | `Client.Workflows.StepAssignees(stepUuid).StreamAsync()` |
| `GetWorkflowStepAssigneeListFullAsync(string stepUuid)` | `Client.Workflows.StepAssignees(stepUuid).StreamAsync().ToListAsync()` |
| `GetWorkflowStepAssigneeListAsync(string stepUuid, Dictionary<string, string> queryParameters)` | `Client.Workflows.StepAssignees(stepUuid).ListAsync(...)` |
| `GetWorkflowStepAssigneeListAsync(string stepUuid, int page, int limit)` | `Client.Workflows.StepAssignees(stepUuid).ListAsync(pageSize)` |
| `StreamWorkflowTasksAsync(string search, bool withAttributes)` | `Client.Workflows.Tasks.StreamAsync(new WorkflowTaskQuery { ... })` |
| `GetWorkflowTaskListFullAsync(string search, bool withAttributes)` | `Client.Workflows.Tasks.StreamAsync(new WorkflowTaskQuery { ... }).ToListAsync()` |
| `GetWorkflowTaskListAsync(Dictionary<string, string> queryParameters)` | `Client.Workflows.Tasks.ListAsync(new WorkflowTaskQuery { ... })` |
| `GetWorkflowTaskListAsync(int page, int limit, string search, bool withAttributes)` | `Client.Workflows.Tasks.ListAsync(new WorkflowTaskQuery { ... })` |
| `GetWorkflowTaskAsync(string uuid)` | `Client.Workflows.Tasks[uuid].GetAsync()` |
| `StartWorkflowExecutionsAsync(IEnumerable<WorkflowExecutionRequest> requests)` | `Client.Workflows.StartExecutionsAsync(requests)` |
| `CompleteWorkflowTaskAsync(string taskUuid)` | `Client.Workflows.Tasks[taskUuid].CompleteAsync()` |
| `ApproveWorkflowTaskAsync(string taskUuid)` | `Client.Workflows.Tasks[taskUuid].ApproveAsync()` |
| `RejectWorkflowTaskAsync(string taskUuid, string sendBackToStepUuid, string rejectedAttributesJson)` | `Client.Workflows.Tasks[taskUuid].RejectAsync(sendBackToStepUuid, rejectedAttributesJson)` |

