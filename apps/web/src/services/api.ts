/*
* Streams a chat response from the API.
* @param message - The user's message.
* @param onToken - A function to handle each token in the stream.
* @param signal - An abort signal for canceling the request.
*/
export async function streamChat(
    message: string,
    onToken: (token: string) => void,
    signal: AbortSignal
): Promise<void> {
    const response = await fetch('http://localhost:5245/api/chat/stream', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
        },
        body: JSON.stringify({ message }),
        signal,
    });
    if (!response.ok || !response.body) { 
        throw new Error(`Error en la API: ${response.statusText}`); 
    }

    // Create a reader to read the response body as a stream
    const reader = response.body.getReader();
    // Create a TextDecoder to decode the stream into text
    const decoder = new TextDecoder('utf-8');
    // Read the stream in chunks and call onToken for each chunk
    while (true) {
        const { done, value } = await reader.read();
        if (done) break;
        const token = decoder.decode(value, { stream: true });
        onToken(token);
    }
}