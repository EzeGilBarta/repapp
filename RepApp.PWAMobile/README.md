# RepApp Mobile (PWA)

PWA offline-first para técnicos de servicio técnico. Permite gestionar Hojas de Ruta con soporte completo sin conexión.

## Stack

- React 18 + TypeScript
- Vite 5 + vite-plugin-pwa (Workbox)
- React Router v6
- IndexedDB via `idb`
- UUID via `uuid`

## Estructura

```
src/
├── components/   # Componentes React reutilizables
├── hooks/        # Custom React hooks
├── pages/        # Componentes de página/pantalla
├── services/     # Servicios (API, IndexedDB, sync)
├── stores/       # Estado global (Context/Zustand)
└── types/        # TypeScript type definitions
```

## Desarrollo

```bash
npm install
npm run dev
```

La app corre en http://localhost:5173

## Build

```bash
npm run build
npm run preview
```

## Configuración de conexión

La PWA soporta dos modos:
- **Local**: conexión directa al backend en la red local (configurable, default: `http://localhost:5282`)
- **Remote**: conexión via API Gateway (Cloudflare Workers)

La configuración se persiste en IndexedDB y se puede cambiar desde la pantalla de Configuración.

## Backend

El backend ASP.NET Core corre en:
- HTTP: `http://localhost:5282`
- HTTPS: `https://localhost:7221`
