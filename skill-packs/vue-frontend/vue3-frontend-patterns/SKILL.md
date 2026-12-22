---
name: vue3-frontend-patterns
description: >-
  Guides modern Vue 3 + Vite + TypeScript frontend development using Composition API,
  `<script setup>`, Pinia state management, Vue Router, typed API services, and
  production-ready environment configuration. Use when building, scaffolding, or
  reviewing Vue 3 applications and components.
---

# Vue 3 Frontend Patterns

*(Custom starter skill — added because the upstream repositories focus mainly on React/Next.js.)*

## Core Conventions

1. **Always use `<script setup lang="ts">` and Composition API** — avoid Options API for new code.
2. **Feature-based structure**:
   ```text
   src/
   ├── api/            # HTTP client (fetch/axios) + typed API modules
   ├── components/     # Shared, reusable UI components
   ├── composables/    # Reusable stateful logic (useTodos.ts, useAuth.ts)
   ├── router/         # Vue Router routes + navigation guards
   ├── stores/         # Pinia stores (only for cross-page shared state)
   ├── types/          # Shared TypeScript interfaces/DTOs matching backend API
   └── views/          # Route-level page components
   ```
3. **Environment variables for dev vs production**:
   - Prefix client-exposed variables with `VITE_` (e.g., `VITE_API_BASE_URL`).
   - Never put secrets, database credentials, or private API keys in `VITE_*` variables.
   - Commit `.env.example`, never commit `.env` or `.env.production.local`.
4. **API integration**:
   - Centralize base URL, headers, auth token attachment, and error parsing in `src/api/client.ts`.
   - Always handle `loading`, `error`, and `empty` states explicitly in views (pair with `ui-states`).
   - Configure `vite.config.ts` dev proxy (`/api` → backend localhost port) for local dev, and configure CORS strictly on the backend for production origins.
5. **Production build verification**:
   - Run `npm run type-check` (or `vue-tsc --noEmit`) and `npm run build`.
   - For SPAs deployed on static hosts (Cloudflare Pages, Vercel, Firebase Hosting, Nginx), configure fallback rewrite so all client routes serve `/index.html`.
