namespace AiPublicAssistant.Models; 

/// <summary>
/// Represents a request to the chat API with a message from the user.
/// </summary>
/// <param name="Message"></param>
public record ChatRequest(string Message); 

/// <summary>
/// Represents a response from the chat API containing the answer, sources used, and a confidence note.
/// </summary>
/// <param name="Answer"></param>
/// <param name="SourcesUsed"></param>
/// <param name="ConfidenceNote"></param>
public record ChatResponse( 
    string Answer, 
    List<string> SourcesUsed, 
    string ConfidenceNote
);