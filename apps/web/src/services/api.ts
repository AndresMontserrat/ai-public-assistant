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
    const response = await fetch('/api/chat/stream', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
        },
        body: JSON.stringify({ message }),
        signal,
    });
    if (!response.ok) {
        const errorMessage = (await response.text()).trim();
        throw new Error(
            `Error en la API (${response.status}): ${errorMessage || response.statusText}`
        );
    }
    if (!response.body) {
        throw new Error('Error en la API: la respuesta no contiene un flujo de datos.');
    }

    // Create a reader to read the response body as a stream
    const reader = response.body.getReader();
    // Create a TextDecoder to decode the stream into text
    const decoder = new TextDecoder('utf-8');
    try {
        // Read the stream in chunks and call onToken for each chunk
        while (true) {
            const { done, value } = await reader.read();
            if (done) break;
            const token = decoder.decode(value, { stream: true });
            if (token) {
                onToken(token);
            }
        }
        // Flush any remaining text in the decoder
        const finalToken = decoder.decode();
        if (finalToken) {
            onToken(finalToken);
        }
    } catch (error) {
        throw new Error(`Error al leer el flujo de datos: ${error}`);
    } finally {
        // Release the reader lock on the response body
        reader.releaseLock();
    }
}