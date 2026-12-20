# Instrucciones para GitHub Copilot

- Arquitectura: Híbrida (.NET 10 en `apps/api` y React + TypeScript en `apps/web`).
- Backend: Usar Minimal APIs, C# moderno con `async/await`, `CancellationToken` y `Microsoft.Extensions.AI`.
- Frontend: TypeScript estricto (sin `any`), componentes funcionales de React y consumo en streaming mediante `ReadableStream`.
- Contexto de Datos: La información pública proviene de `data/public-data.json`. La IA debe citar la fuente o indicar "No consta en los datos públicos" si no se encuentra.

