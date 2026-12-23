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
public sealed record PublicDataEntry(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("municipio")] string Municipio,
    [property: JsonPropertyName("titulo")] string Titulo,
    [property: JsonPropertyName("categoria")] string Categoria,
    [property: JsonPropertyName("descripcion")] string Descripcion,
    [property: JsonPropertyName("url_fuente")] string UrlFuente,
    [property: JsonPropertyName("actualizado")] string Actualizado);