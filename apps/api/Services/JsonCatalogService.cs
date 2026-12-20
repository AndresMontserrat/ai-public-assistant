using System.Text.Json;
using AiPublicAssistant.Models;

namespace AiPublicAssistant.Services; 

public class JsonCatalogService
{
    private readonly string _jsonFilePath;

    public JsonCatalogService(string jsonFilePath)
    {
        _jsonFilePath = jsonFilePath;
    }

    public async Task<List<ChatRequest>> LoadChatRequestsAsync()
    {
        if (!File.Exists(_jsonFilePath))
        {
            throw new FileNotFoundException($"The JSON file at {_jsonFilePath} was not found.");
        }

        var jsonString = await File.ReadAllTextAsync(_jsonFilePath);
        return JsonSerializer.Deserialize<List<ChatRequest>>(jsonString) ?? new List<ChatRequest>();
    }
}