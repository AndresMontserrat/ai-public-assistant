# 🏢 ai-public-assistant

## Descripción

Chatbot que muestra información sobre posibles bonificaciones municipales en Betxí

## Arquitectura

Híbrida (.NET 10 en `apps/api` y React + TypeScript en `apps/web`).

## 📁 Estructura del Proyecto

```
ai-public-assistant/ 
├── data/ 
│     └── public-data.json            # Datos públicos locales (GVA, Castelló, Betxí) 
├── apps/ 
│     ├── api/                        # Web API en .NET 8/9 
│     └── web/                        # Frontend React + TypeScript (Vite) 
└── .github/ 
       └── copilot-instructions.md    # Reglas de contexto para GitHub Copilot

```

## :nut_and_bolt: Depuración

Para lanzar el API:

> dotnet run --project apps\api\api.csproj --launch-profile http

Para lanzar la WebAPP:

> npm.cmd run dev --prefix apps\web
