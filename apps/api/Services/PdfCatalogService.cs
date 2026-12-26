using AiPublicAssistant.Models;
using UglyToad.PdfPig;

namespace AiPublicAssistant.Services;

public sealed class PdfCatalogService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PdfCatalogService> _logger;

    /// <summary>
    /// Un semáforo para controlar el acceso concurrente al diccionario de caché, evitando condiciones de carrera al cargar documentos PDF oficiales.
    /// </summary>
    private readonly SemaphoreSlim _cacheLock = new(1, 1);

    /// <summary>
    /// Un diccionario para almacenar en caché los documentos PDF oficiales ya cargados, evitando solicitudes repetidas al mismo documento.
    /// </summary>
    private readonly Dictionary<string, PdfCatalogDocument> _cache = new(StringComparer.OrdinalIgnoreCase);

    public PdfCatalogService(HttpClient httpClient, ILogger<PdfCatalogService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Carga el contenido de los documentos PDF oficiales a partir de una colección de datos públicos en un dominio específico. 
    /// </summary>
    /// <param name="publicData"></param>
    /// <param name="scope"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<IReadOnlyList<PdfCatalogDocument>> LoadPdfContextAsync(
        IReadOnlyCollection<PublicDataEntry> publicData,
        string scope,
        CancellationToken cancellationToken)
    {
        var documents = new List<PdfCatalogDocument>();
        foreach (var entry in publicData)
        {
            // Filtra los documentos PDF oficiales por dominio y extensión de archivo
            if (!Uri.TryCreate(entry.UrlFuente, UriKind.Absolute, out var sourceUri) ||
                !(sourceUri.Host.Equals($"{scope}", StringComparison.OrdinalIgnoreCase) ||
                  sourceUri.Host.EndsWith($".{scope}", StringComparison.OrdinalIgnoreCase)) ||
                !sourceUri.AbsolutePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Carga el contenido del documento PDF oficial y extrae el texto
            var document = await LoadPdfAsync(sourceUri, entry.Titulo, cancellationToken);
            if (document is not null)
            {
                documents.Add(document);
            }
        }

        return documents;
    }

    /// <summary>
    /// Carga el contenido de un documento PDF oficial y extrae el texto. Utiliza un caché para evitar solicitudes repetidas al mismo documento.
    /// </summary>
    /// <param name="sourceUri"></param>
    /// <param name="title"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    private async Task<PdfCatalogDocument?> LoadPdfAsync(
        Uri sourceUri,
        string title,
        CancellationToken cancellationToken)
    {
        await _cacheLock.WaitAsync(cancellationToken);
        try
        {
            // Comprueba si el documento PDF ya está en caché
            if (_cache.TryGetValue(sourceUri.AbsoluteUri, out var cachedDocument))
            {
                return cachedDocument;
            }
        }
        finally
        {
            // Release the lock before making the HTTP request to avoid blocking other threads.
            _cacheLock.Release();
        }

        try
        {
            // Realiza la solicitud HTTP para obtener el documento PDF oficial
            using var response = await _httpClient.GetAsync(sourceUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "No se pudo leer el PDF {PdfUrl}: HTTP {StatusCode}.",
                    sourceUri,
                    (int)response.StatusCode);
                return null;
            }

            // Lee el contenido del documento PDF oficial en un MemoryStream para poder procesarlo con PdfPig
            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var pdfStream = new MemoryStream();
            await responseStream.CopyToAsync(pdfStream, cancellationToken);
            pdfStream.Position = 0;

            // Utiliza la biblioteca PdfPig para abrir el documento PDF y extraer el texto de cada página
            using var document = PdfDocument.Open(pdfStream);

            // Extrae el texto de cada página del documento PDF oficial y lo agrega a un StringWriter
            var text = new StringWriter();
            var pageCount = document.NumberOfPages;
            foreach (var page in document.GetPages())
            {
                text.WriteLine($"[Página {page.Number}]");
                text.WriteLine(page.Text);
            }

            var extractedText = text.ToString();
            // Limita el texto extraído a 30,000 caracteres para evitar problemas de memoria y rendimiento
            if (extractedText.Length > 30_000)
            {
                extractedText = extractedText[..30_000] + Environment.NewLine + "[Texto truncado]";
            }

            // Crea un objeto PdfCatalogDocument con el título, la URL, el número de páginas y el texto extraído del documento PDF oficial
            var pdfDocument = new PdfCatalogDocument(
                title,
                sourceUri.AbsoluteUri,
                pageCount,
                extractedText);

            // Almacena el documento PDF en caché para futuras solicitudes
            await _cacheLock.WaitAsync(cancellationToken);
            try
            {
                _cache[sourceUri.AbsoluteUri] = pdfDocument;
            }
            finally
            {
                _cacheLock.Release();
            }

            return pdfDocument;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "No se pudo extraer texto del PDF oficial {PdfUrl}.",
                sourceUri);
            return null;
        }
    }
}

/// <summary>
/// Representa un documento PDF oficial con su título, URL, número de páginas y texto extraído.
/// </summary>
/// <param name="Title"></param>
/// <param name="Url"></param>
/// <param name="PageCount"></param>
/// <param name="Text"></param>
public sealed record PdfCatalogDocument(
    string Title,
    string Url,
    int PageCount,
    string Text);
