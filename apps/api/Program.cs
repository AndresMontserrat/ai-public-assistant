using AiPublicAssistant.Models;
using AiPublicAssistant.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Cargar la clave de API de forma segura desde User Secrets 
var apiKey = builder.Configuration["AI:ApiKey"]; 
if (string.IsNullOrEmpty(apiKey)) { 
    throw new InvalidOperationException("Falta 'AI:ApiKey' en User Secrets. Ejecuta: dotnet user-secrets set \"AI: ApiKey\" \"TU_CLAVE\""); 
}

// 2. Inyectar el servicio de catálogo JSON de datos públicos 
builder.Services.AddSingleton(new JsonCatalogService("data/public-data.json"));

// 3. Registrar el cliente de IA usando la abstracción oficial Microsoft.Extensions.AI