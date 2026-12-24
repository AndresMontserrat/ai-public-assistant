# Public data

`public-data.json` contains the public information used by the assistant to
answer questions about municipal services, procedures, taxes, and regulations.
Each entry should be traceable to a reliable source so answers can be checked
and kept up to date.

## Record format

Every record includes:

| Property | Purpose |
| --- | --- |
| `id` | Stable, unique identifier for the record. |
| `municipio` | Municipality the information applies to. |
| `titulo` | Short name of the service, procedure, or subject. |
| `categoria` | Topic used to organize related information. |
| `descripcion` | Concise overview of the information. |
| `url_fuente` | Direct link to the official source supporting the entry. |
| `actualizado` | Year or date associated with the information. |

Records can also include:

| Property | Purpose |
| --- | --- |
| `tipo_fuente` | Source type, such as municipal page, ordinance, or official gazette. |
| `consultado_el` | Date the source was last checked, in `YYYY-MM-DD` format. |
| `vigencia` | Period for which the source says the information applies. |
| `hechos` | List of verifiable details, each with `texto` and optional `ubicacion`. |

Use `hechos` to represent details that need precise retrieval, such as amounts,
dates, eligibility conditions, exceptions, or procedural steps. Set
`ubicacion` to the relevant heading, table row, article, or document page when
available.

## Adding or updating information

1. Find the original source on the municipality's website, in the applicable
   ordinance, or in an official gazette. Prefer the current consolidated text
   and check for later amendments.
2. Extract document text while preserving headings and tables. For scanned
   documents, use OCR and verify figures against the original pages.
3. Add one `hechos` item for each independently verifiable detail. Preserve
   units, dates, tax years, conditions, and exceptions exactly as stated.
4. Link directly to the source that supports the entry and record when it was
   checked. Add a validity period only when the source establishes one.
5. If a detail cannot be confirmed in the source, leave it out rather than
   infer it from a summary or related procedure.

For annual calendars, include the year in the relevant facts and `vigencia`.
Review time-sensitive entries when the source publishes a new calendar or an
updated regulation.