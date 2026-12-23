using System.ClientModel;
using System.Text;
using AiPublicAssistant.Models;
using AiPublicAssistant.Services;
using Microsoft.Extensions.AI;
using OpenAI;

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
if (string.IsNullOrEmpty(apiKey)) { 
    throw new InvalidOperationException("Falta 'AI:GeminiApiKey' en User Secrets. Ejecuta: dotnet user-secrets set \"AI: GeminiApiKey\" \"TU_CLAVE\""); 
}

// Inyectar el servicio de catálogo JSON de datos públicos 
builder.Services.AddSingleton(new JsonCatalogService(
    Path.Combine(AppContext.BaseDirectory, "data", "public-data.json")));

// Configurar el cliente de Google AI Studio mediante el endpoint compatible de OpenAI 
var openAiOptions = new OpenAIClientOptions { 
    Endpoint = new Uri("https://generativelanguage.googleapis.com/v1beta/openai/") 
};

var openAiClient = new OpenAIClient(new ApiKeyCredential(apiKey), openAiOptions);

// Mapear Gemini Flash a la interfaz agnóstica IChatClient de Microsoft.Extensions.AI 
IChatClient chatClient = openAiClient.GetChatClient("gemini-2.0-flash").AsIChatClient(); 
builder.Services.AddSingleton(chatClient); 

var app = builder.Build();

// Activar el middleware de CORS antes de definir los endpoints 
app.UseCors();

// Endpoint para manejar solicitudes de chat y devolver respuestas en streaming
app.MapPost("/api/chat/stream", 
    async (
        ChatRequest request, 
        IChatClient client, 
        JsonCatalogService catalogService, 
        HttpResponse httpResponse, 
        CancellationToken ct) => {
        
         // Cargar los registros del catálogo público como contexto para el modelo
        var publicData = await catalogService.LoadPublicDataAsync(ct);
        var catalogContext = string.Join(
            Environment.NewLine,
            publicData.Select(entry => $"{entry.Municipio} | {entry.Titulo} | {entry.Categoria} | {entry.Descripcion}"));
        
        // Crear un mensaje del sistema con el contexto del catálogo público
        var systemMessage = new ChatMessage(ChatRole.System, $"Datos públicos disponibles:\n{catalogContext}");

        // Crear un mensaje de usuario con la solicitud actual
        var userMessage = new ChatMessage(ChatRole.User, request.Message);

        // Enviar los mensajes al modelo Gemini Flash y transmitir cada fragmento al cliente
        httpResponse.ContentType = "text/plain; charset=utf-8";
        var responseStream = client.GetStreamingResponseAsync(new[] { systemMessage, userMessage }, cancellationToken: ct);

        await foreach (var update in responseStream.WithCancellation(ct))
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                await httpResponse.WriteAsync(update.Text, ct);
                await httpResponse.Body.FlushAsync(ct);
            }
        }
});

app.Run();