**Resource notes:**
- Options live under the attribute handle: `client.Attributes["color"].Options["red"]`.
  Attribute groups share this namespace: `client.Attributes.Groups["marketing"]`.
- `AkeneoAttribute.Type` literals (instance-confirmed): `pim_catalog_text`, `pim_catalog_textarea`,
  `pim_catalog_identifier`, `pim_catalog_number`, `pim_catalog_boolean`, `pim_catalog_date`,
  `pim_catalog_simpleselect`, `pim_catalog_multiselect`, `pim_catalog_price_collection`,
  `pim_catalog_metric`, `pim_catalog_file`, `pim_catalog_image`, `pim_catalog_asset_collection`,
  `pim_catalog_table`, `pim_reference_data_simpleselect`, `pim_reference_data_multiselect`.
- Metric attributes need `MetricFamily` + `DefaultMetricUnit` (e.g. `"Weight"`/`"KILOGRAM"`).
- Attributes, options and groups are not deletable via the API — plan codes accordingly.
