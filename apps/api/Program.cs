using System.ClientModel;
using System.Text;
using AiPublicAssistant.Models;
using AiPublicAssistant.Services;
using Microsoft.Extensions.AI;
using OpenAI;

var builder = WebApplication.CreateBuilder(args);

// 1. Cargar la clave de API de forma segura desde User Secrets 
var apiKey = builder.Configuration["AI:GeminiApiKey"]; 
if (string.IsNullOrEmpty(apiKey)) { 
    throw new InvalidOperationException("Falta 'AI:GeminiApiKey' en User Secrets. Ejecuta: dotnet user-secrets set \"AI: GeminiApiKey\" \"TU_CLAVE\""); 
}

// 2. Inyectar el servicio de catálogo JSON de datos públicos 
builder.Services.AddSingleton(new JsonCatalogService("data/public-data.json"));

// 3. Configurar el cliente de Google AI Studio mediante el endpoint compatible de OpenAI 
var openAiOptions = new OpenAIClientOptions { 
    Endpoint = new Uri("https://generativelanguage.googleapis.com/v1beta/openai/") 
};

var openAiClient = new OpenAIClient(new ApiKeyCredential(apiKey), openAiOptions);

// 4. Mapear Gemini Flash a la interfaz agnóstica IChatClient de Microsoft.Extensions.AI 
IChatClient chatClient = openAiClient.GetChatClient("gemini-2.0-flash").AsIChatClient(); 
builder.Services.AddSingleton(chatClient); 

var app = builder.Build();

// 5. Endpoint para manejar solicitudes de chat y devolver respuestas en streaming
app.MapPost("/api/chat/stream", 
    async ( ChatRequest request, IChatClient client, JsonCatalogService catalogService, CancellationToken ct) => {
        // Cargar solicitudes de chat desde el catálogo JSON
        var chatRequests = await catalogService.LoadChatRequestsAsync();

        // Agregar la solicitud actual al historial
        chatRequests.Add(request);

        // Crear un mensaje de sistema que incluya el historial de solicitudes
        var systemMessage = new ChatMessage(ChatRole.System, $"Historial de solicitudes: {string.Join(", ", chatRequests.Select(r => r.Message))}");

        // Crear un mensaje de usuario con la solicitud actual
        var userMessage = new ChatMessage(ChatRole.User, request.Message);

        // Enviar los mensajes al modelo Gemini Flash y obtener la respuesta
        var response = client.GetStreamingResponseAsync(new[] { systemMessage, userMessage }, cancellationToken: ct);

        // Leer la respuesta en streaming y construir la respuesta final
        var answerBuilder = new StringBuilder();
        await foreach (var update in response.WithCancellation(ct))
        {
            answerBuilder.Append(update.Text);
        }

        // Construir la respuesta final con fuentes y nota de confianza (simulada aquí)
        var chatResponse = new AiPublicAssistant.Models.ChatResponse(
            Answer: answerBuilder.ToString(),
            SourcesUsed: new List<string> { "Fuente 1", "Fuente 2" },
            ConfidenceNote: "Alta confianza"
        );

        return Results.Ok(chatResponse);
});

app.Run();