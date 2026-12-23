using System.Text.Json;
using AiPublicAssistant.Models;

namespace AiPublicAssistant.Services; 

public class JsonCatalogService
{
    private readonly string _jsonFilePath;

    public JsonCatalogService(string jsonFilePath)
    {
        _jsonFilePath = Path.GetFullPath(jsonFilePath);
    }

/// <summary>
/// Loads public data entries from a JSON file and returns them as a list of PublicDataEntry objects.
/// </summary>
/// <returns></returns>
/// <exception cref="FileNotFoundException"></exception>
    public async Task<List<PublicDataEntry>> LoadPublicDataAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_jsonFilePath))
        {
            throw new FileNotFoundException($"The public data file was not found at '{_jsonFilePath}'.", _jsonFilePath);
        }

        await using var fileStream = File.OpenRead(_jsonFilePath);
        return await JsonSerializer.DeserializeAsync<List<PublicDataEntry>>(
                   fileStream,
                   cancellationToken: cancellationToken)
               ?? throw new JsonException($"The public data file at '{_jsonFilePath}' must contain a JSON array.");
    }
}