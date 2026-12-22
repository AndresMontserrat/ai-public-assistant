# Instrucciones del Monorrepo: ai-public-assistant para GitHub Copilot

- Arquitectura: Híbrida (.NET 10 en `apps/api` y React + TypeScript en `apps/web`).
- Backend: Usar Minimal APIs asíncronas en `apps/api` con C# moderno con `async/await`, `CancellationToken` y `Microsoft.Extensions.AI`.
- Frontend (React + TypeScript): Ubicado en `apps/web/`, con TypeScript estricto (sin `any`), componentes funcionales de React, consumo en streaming mediante `ReadableStream` y cancelables mediante `AbortController`. Manejo explícito de estados de UI (`idle | loading | streaming | error`).
- Contexto de Datos: La información pública proviene de `data/public-data.json`. La IA debe citar la fuente o indicar "No consta en los datos públicos" si no se encuentra.
