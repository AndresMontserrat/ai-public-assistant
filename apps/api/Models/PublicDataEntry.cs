using System.Text.Json.Serialization;

namespace AiPublicAssistant.Models;

/// <summary>
/// Represents a public data entry with various properties such as Id, Municipio, Titulo, Categoria, Descripcion, UrlFuente, and Actualizado.
/// </summary>
/// <param name="Id"></param>
/// <param name="Municipio"></param>
/// <param name="Titulo"></param>
/// <param name="Categoria"></param>
/// <param name="Descripcion"></param>
/// <param name="UrlFuente"></param>
/// <param name="Actualizado"></param>
/// <param name="TipoFuente"></param>
/// <param name="ConsultadoEl"></param>
/// <param name="Vigencia"></param>
/// <param name="Hechos"></param>
public sealed record PublicDataEntry(
    /// <summary>
    /// The unique identifier for the public data entry.   
    /// </summary>
    /// <example>betxi-recaudacion-oficina-nules</example>
    [property: JsonPropertyName("id")] string Id,
    /// <summary>
    /// The municipality associated with the public data entry.
    /// </summary>
    /// <example>Betxí</example>
    [property: JsonPropertyName("municipio")] string Municipio,
    /// <summary>
    /// The title of the public data entry.
    /// </summary>
    /// <example>Recaudación Oficina Nules</example>
    [property: JsonPropertyName("titulo")] string Titulo,
    /// <summary>
    /// The category of the public data entry.
    /// </summary>
    [property: JsonPropertyName("categoria")] string Categoria,
    /// <summary>
    /// The description of the public data entry.
    /// </summary>
    /// <example>Recaudación Oficina Nules</example>
    [property: JsonPropertyName("descripcion")] string Descripcion,
    /// <summary>
    /// The source URL of the public data entry.
    /// </summary>
    /// <example>https://www.betxi.es/es/ayuntamiento/servicios-municipales/recaudacion-oficina-nules</example>
    [property: JsonPropertyName("url_fuente")] string UrlFuente,
    /// <summary>
    /// The date when the public data entry was last updated.
    /// </summary>
    /// <example>2024-06-05</example>
    [property: JsonPropertyName("actualizado")] string Actualizado,
    /// <summary>
    /// The type of the source for the public data entry.
    /// </summary>
    /// <example>web</example>
    [property: JsonPropertyName("tipo_fuente")] string? TipoFuente = null,
    /// <summary>
    /// The date when the public data entry was last consulted.
    /// </summary>
    /// <example>2024-06-05</example>
    [property: JsonPropertyName("consultado_el")] string? ConsultadoEl = null,
    /// <summary>
    /// The validity period of the public data entry.
    /// </summary>
    /// <example>2024-06-05</example>
    [property: JsonPropertyName("vigencia")] string? Vigencia = null,
    /// <summary>
    /// The list of facts associated with the public data entry.
    /// </summary>
    [property: JsonPropertyName("hechos")] List<PublicDataFact>? Hechos = null);

/// <summary>
/// Represents a fact associated with a public data entry, including the text of the fact and an optional location.
/// </summary>
public sealed record PublicDataFact(
    /// <summary>
    /// The text of the fact.     
    /// </summary>
    /// <example>Correo electrónico de la oficina de Nules: rnules@dipcas.es.</example>
    [property: JsonPropertyName("texto")] string Texto,
    /// <summary>
    /// The location associated with the fact, if applicable.
    /// </summary>
    /// <example>Oficina de Nules</example>   
    [property: JsonPropertyName("ubicacion")] string? Ubicacion = null);