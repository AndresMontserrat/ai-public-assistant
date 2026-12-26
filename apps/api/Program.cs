using System.ClientModel;
using System.Text;
using AiPublicAssistant.Models;
using AiPublicAssistant.Services;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);

// Configurar CORS para permitir solicitudes desde el frontend en localhost:3000
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Cargar la clave de API de forma segura desde User Secrets 
var apiKey = builder.Configuration["AI:GeminiApiKey"]; 
if (string.IsNullOrWhiteSpace(apiKey))
{
    throw new InvalidOperationException("Falta 'AI:GeminiApiKey' en User Secrets. Ejecuta: dotnet user-secrets set \"AI: GeminiApiKey\" \"TU_CLAVE\""); 
}

// Inyectar el servicio de catálogo JSON de datos públicos 
builder.Services.AddSingleton(new JsonCatalogService(
    Path.Combine(AppContext.BaseDirectory, "data", "public-data.json")));
builder.Services.AddHttpClient<PdfCatalogService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ai-public-assistant/1.0");
});

// Configurar el cliente de Google AI Studio mediante el endpoint compatible de OpenAI 
var openAiOptions = new OpenAIClientOptions { 
    Endpoint = new Uri("https://generativelanguage.googleapis.com/v1beta/openai/") 
};
var openAiClient = new OpenAIClient(new ApiKeyCredential(apiKey), openAiOptions);
IChatClient geminiChatClient = openAiClient.GetChatClient("gemini-3.6-flash").AsIChatClient();

// Configurar el cliente de OpenRouter mediante el endpoint compatible de OpenAI 
var openRouterApiKey = builder.Configuration["AI:OpenRouterApiKey"];
IChatClient? openRouterChatClient = null;
if (!string.IsNullOrWhiteSpace(openRouterApiKey))
{
    var openRouterClient = new OpenAIClient(
        new ApiKeyCredential(openRouterApiKey),
        new OpenAIClientOptions { Endpoint = new Uri("https://openrouter.ai/api/v1") });
    openRouterChatClient = openRouterClient.GetChatClient("openrouter/free").AsIChatClient();
}

// Registrar los clientes de chat para inyección de dependencias
builder.Services.AddSingleton(new ChatClients(geminiChatClient, openRouterChatClient)); 

var app = builder.Build();

// Activar el middleware de CORS antes de definir los endpoints 
app.UseCors();

// Endpoint para manejar solicitudes de chat y devolver respuestas en streaming
app.MapPost("/api/chat/stream", 
    async (
        ChatRequest request, 
        ChatClients clients, 
        JsonCatalogService catalogService, 
        PdfCatalogService pdfCatalogService,
        HttpResponse httpResponse, 
        ILogger<Program> logger,
        CancellationToken ct) => {
        
         // Cargar los registros del catálogo público como contexto para el modelo
        var publicData = await catalogService.LoadPublicDataAsync(ct);
        var catalogContext = string.Join(
            Environment.NewLine,
            publicData.Select(entry =>
            {
                // Construir la evidencia a partir de los hechos o la descripción del registro
                var evidence = entry.Hechos is { Count: > 0 }
                    ? string.Join(" | ", entry.Hechos.Select(fact =>
                        string.IsNullOrWhiteSpace(fact.Ubicacion)
                            ? fact.Texto
                            : $"{fact.Ubicacion}: {fact.Texto}"))
                    : entry.Descripcion;

                // Construir la metadata a partir de los campos opcionales del registro
                var metadata = string.Join(
                    " | ",
                    new[]
                    {
                        entry.TipoFuente is null ? null : $"Tipo de fuente: {entry.TipoFuente}",
                        entry.ConsultadoEl is null ? null : $"Consultado el: {entry.ConsultadoEl}",
                        entry.Vigencia is null ? null : $"Vigencia: {entry.Vigencia}"
                    }.Where(value => value is not null));

                return $"{entry.Municipio} | {entry.Titulo} | {entry.Categoria} | {evidence} | Fuente: {entry.UrlFuente} | Actualizado: {entry.Actualizado} | {metadata}";
            })
        );
        //TO-DO: Crear objeto para almacenar municipios, sus variantes de nombre y sus dominios asociados, para poder filtrar los documentos PDF oficiales por municipio y dominio. Por ejemplo: Betxí, Betxí (Castelló), Betxí (Castellón) -> betxi.es, betxi.com, betxi.org, etc.
        string[] locations = new[] { "Betxí", "Betxí, Castellón", "Betxí (Castellón)", "Betxí (Castelló)", "Betxí, Castelló", "Betxí, España", "Betxí, Spain" };
        // Cargar el contenido de los documentos PDF oficiales a partir de la colección de datos públicos y filtrar por dominio "betxi.es"
        var pdfDocuments = await pdfCatalogService.LoadPdfContextAsync(publicData, "betxi.es", ct);
        if (pdfDocuments.Count > 0)
        {
            logger.LogInformation("Se cargaron {Count} documentos PDF oficiales desde el catálogo público.", pdfDocuments.Count);
        }
        else
        {
            logger.LogInformation("No se encontraron documentos PDF oficiales en el catálogo público para el dominio 'betxi.es'.");
        }
        var pdfContext = pdfDocuments.Count == 0
            ? "No se pudo cargar texto adicional de documentos PDF oficiales."
            : string.Join(
                Environment.NewLine,
                pdfDocuments.Select(document =>
                    $"""
                    Documento PDF oficial: {document.Title}
                    Fuente: {document.Url}
                    Páginas: {document.PageCount}
                    Texto extraído:
                    {document.Text}
                    """));
            
        // Crear un mensaje del sistema con el contexto del catálogo público
        var systemMessage = new Microsoft.Extensions.AI.ChatMessage(
            ChatRole.System,
            $"""
            Detecta el idioma principal de la pregunta y responde en ese mismo idioma: castellano, valencià (normativa valenciana) o inglés. Si la pregunta mezcla idiomas, responde en el idioma predominante.
            Mantén los nombres oficiales y las citas de las fuentes tal como aparecen, y redacta el resto de la respuesta en el idioma detectado.
            Responde con un tono natural, cercano y claro, evitando fórmulas repetitivas.
            Basa las afirmaciones sobre {string.Join(", ", locations)} únicamente en los datos públicos incluidos abajo.
            Cita las fuentes oficiales enlazándolas en Markdown con el título del registro y su URL.
            Cuando un registro incluya hechos estructurados, priorízalos sobre el resumen. Respeta su ubicación en la fuente y su vigencia; no presentes información anual como vigente fuera del año indicado.
            Usa Markdown estándar para el formato: escribe las listas con guiones al inicio de línea y aplica negrita con doble asterisco sin escapar esos caracteres. No envuelvas toda la respuesta en un bloque de código.
            No inventes ni infieras requisitos, importes, plazos o vigencia que no consten en los datos.
            Si la información solicitada no aparece en los datos, indícalo en el idioma detectado: "No consta en los datos públicos.", "No consta en les dades públiques." o "This information is not available in the public data."
            Indica la fecha de actualización cuando sea relevante y advierte si la ficha remite a un documento oficial para consultar detalles.
            Si se incluye texto extraído de documentos PDF oficiales, úsalo para responder detalles como tarifas, exenciones, requisitos, procedimiento o IBAN.
            Solo atribuye al documento datos que aparezcan literalmente en su texto extraído. No reconstruyas ni completes IBAN, cuentas bancarias, importes, cifras, artículos o fechas.
            Si el texto del PDF no contiene el dato solicitado, indícalo igual que con el resto del catálogo y remite a la fuente oficial. No afirmes que un documento contiene un dato si no fue cargado o no aparece en su texto.
            Datos públicos disponibles:
            {catalogContext}
            Texto adicional extraído de documentos PDF oficiales:
            {pdfContext}
            """);

        // Crear un mensaje de usuario con la solicitud actual
        var userMessage = new Microsoft.Extensions.AI.ChatMessage(ChatRole.User, request.Message);

        // Crear un arreglo de mensajes para enviar al modelo
        var messages = new[] { systemMessage, userMessage };

        httpResponse.ContentType = "text/plain; charset=utf-8";

        try
        {
            // Intentar transmitir la respuesta desde Gemini hasta 3 veces en caso de recibir HTTP 503
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                // Intentar transmitir la respuesta desde Gemini
                try {
                    logger.LogInformation("Attempting to stream response from Gemini (attempt {Attempt} of 3).", attempt);
                    await StreamResponseAsync(clients.Gemini, messages, httpResponse, ct);
                    logger.LogInformation("Gemini stream completed successfully on attempt {Attempt}.", attempt);
                    return;
                }
                // Manejar el caso de HTTP 503 de Gemini y reintentar hasta 3 veces
                catch (ClientResultException exception) when (exception.Status == StatusCodes.Status503ServiceUnavailable)
                {
                    if (httpResponse.HasStarted)
                    {
                        logger.LogWarning("Gemini stream failed with HTTP 503 after response output began; stopping without retry.");
                        httpResponse.HttpContext.Abort();
                        return;
                    }
                    logger.LogWarning("Gemini returned HTTP 503 on attempt {Attempt} of 3.", attempt);
                    if (attempt < 3)
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), ct);
                        logger.LogInformation("Retrying Gemini stream (attempt {NextAttempt} of 3).", attempt + 1);
                    }
                }
                // Manejar la cancelación de la solicitud por parte del cliente
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    logger.LogInformation("Request was canceled by the client; stopping Gemini stream.");
                    throw;
                }
                // Manejar cualquier otra excepción durante la transmisión desde Gemini
                catch (Exception exception)
                {
                    if (httpResponse.HasStarted)
                    {
                        logger.LogError("Gemini stream failed after response output began ({ExceptionType}); stopping the response.", exception.GetType().Name);
                        httpResponse.HttpContext.Abort();
                        return;
                    }
                    logger.LogError("Gemini stream failed ({ExceptionType}).", exception.GetType().Name);
                    httpResponse.StatusCode = StatusCodes.Status502BadGateway;
                    await httpResponse.WriteAsync("El proveedor Gemini no pudo completar la solicitud.", ct);
                    return;
                }
            }

            // Si Gemini falla con HTTP 503 en los tres intentos, intentar transmitir la respuesta desde OpenRouter si está configurado
            if (clients.OpenRouter is null)
            {
                logger.LogError("Gemini returned HTTP 503 on all three attempts; OpenRouter is not configured.");
                httpResponse.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await httpResponse.WriteAsync(
                    "Gemini devolvió HTTP 503 en los tres intentos. Configura AI:OpenRouterApiKey (User Secrets o variable de entorno) para habilitar el proveedor alternativo OpenRouter.",
                    ct);
                return;
            }

            // Intentar transmitir la respuesta desde OpenRouter
            try
            {
                logger.LogInformation("Attempting to stream response from OpenRouter as a fallback.");
                await StreamResponseAsync(clients.OpenRouter, messages, httpResponse, ct);
                logger.LogInformation("OpenRouter stream completed successfully.");
            }
            catch (Exception exception)
            {
                // Manejar la cancelación de la solicitud por parte del cliente
                if (ct.IsCancellationRequested && exception is OperationCanceledException)
                {
                    logger.LogInformation("Request was canceled by the client; stopping OpenRouter stream.");
                    return;
                }
                // Registrar el error y devolver un mensaje de error al cliente
                int? upstreamStatus = exception is ClientResultException clientException
                    ? clientException.Status
                    : exception is HttpRequestException { StatusCode: not null } requestException
                        ? (int)requestException.StatusCode.Value
                        : null;
                logger.LogError(
                    "OpenRouter stream failed with upstream status {StatusCode} ({ExceptionType}).",
                    upstreamStatus,
                    exception.GetType().Name);
                if (httpResponse.HasStarted)
                {
                    httpResponse.HttpContext.Abort();
                    return;
                }
                httpResponse.StatusCode = StatusCodes.Status502BadGateway;
                var failureMessage = upstreamStatus.HasValue
                    ? $"El proveedor alternativo OpenRouter falló con HTTP {upstreamStatus.Value}."
                    : "El proveedor alternativo OpenRouter no pudo completar la solicitud.";
                await httpResponse.WriteAsync(failureMessage, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            logger.LogInformation("Request was canceled by the client; stopping OpenRouter stream.");
            // The client cancelled the request; do not retry or switch providers.
        }
});

app.Run();

// Método auxiliar para manejar la transmisión de respuestas desde el cliente de chat
static async Task StreamResponseAsync(
    IChatClient client,
    IReadOnlyList<Microsoft.Extensions.AI.ChatMessage> messages,
    HttpResponse httpResponse,
    CancellationToken cancellationToken)
{
    var responseStream = client.GetStreamingResponseAsync(messages, cancellationToken: cancellationToken);
    await foreach (var update in responseStream.WithCancellation(cancellationToken))
    {
        if (!string.IsNullOrEmpty(update.Text))
        {
            await httpResponse.WriteAsync(update.Text, cancellationToken);
            await httpResponse.Body.FlushAsync(cancellationToken);
        }
    }
}

// Registro de los clientes de chat para inyección de dependencias
internal sealed record ChatClients(IChatClient Gemini, IChatClient? OpenRouter);