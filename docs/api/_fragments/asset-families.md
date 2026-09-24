**Resource notes:**
- Hierarchy: asset **family** → asset **attributes** → attribute **options** → **assets**:
  `client.AssetFamilies["packshots"].Assets["a1"]`. Families and attributes are not deletable
  via the API; assets are (`Assets[code].DeleteAsync()`).
- `AssetAttribute.Type` literals (instance-confirmed): `text`, `media_file`, `number`,
  `boolean`, `single_option`, `multiple_options`. `MediaType` literals (for `media_file`):
  `image`, `pdf`, `youtube`, `vimeo`, `other`.
- `AssetValue.Data` shapes by attribute type: `text`/`single_option` → `string`;
  `media_file` → `string` media-file code (plus `Links` download hrefs and `LinkedData` file
  metadata — both server-managed, never write them); `number` → `long`/`double`;
  `boolean` → `bool`; `multiple_options` → list of `string`.
- Server-managed on `Asset`: `Created`, `Updated` — returned on reads, omit from writes.
- Asset lists paginate by `search_after` cursor only (no page numbers).
- `MediaFiles.UploadAsync` needs no link target; attach the returned code to an asset value
  afterwards via `Assets.UpsertAsync`. The code round-trips byte-for-byte through
  `MediaFiles.DownloadAsync`/`OpenReadAsync`.
