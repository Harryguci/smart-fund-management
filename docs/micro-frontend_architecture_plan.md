# Multi-Team Next.js Frontend Architecture for SFMS

**Last Updated**: January 14, 2026
**Status**: Research Complete - Ready for Implementation

---

## Executive Summary

This document outlines the **recommended frontend architecture** for the SmartFund Management System (SFMS) to enable **2-3 teams to develop independently** while maintaining code quality and consistency.

**Final Recommendation**: **Monorepo with Turborepo + pnpm**

### Key Benefits
- ✅ Team independence with clear boundaries
- ✅ Shared components and design system
- ✅ Type-safe API clients auto-generated from backend
- ✅ Fast builds with intelligent caching
- ✅ Self-hosted Docker deployment ready
- ✅ 1-2 week migration timeline

---

## Table of Contents

1. [Context & Requirements](#context--requirements)
2. [Architecture Options Evaluated](#architecture-options-evaluated)
3. [Recommended Architecture](#recommended-architecture)
4. [Project Structure](#project-structure)
5. [Implementation Plan](#implementation-plan)
6. [Deployment Strategy](#deployment-strategy)
7. [Team Workflow](#team-workflow)
8. [Migration Path](#migration-path)

---

## Context & Requirements

### Current State

**Backend Architecture**:
- 8 microservices in InvestorManagement module
  - 5 ABP Framework services (Identity, InvestorProfile, eKYC, Compliance, Audit)
  - 3 Minimal API services (FundBalance, Payment, Notification)
- Database per service pattern
- RabbitMQ event bus
- YARP API Gateway
- All services expose OpenAPI/Swagger specs

**Frontend**:
- Single Next.js 16 app at `e:\final_project\SmartFund\nextapp`
- React 19, TypeScript 5
- TailwindCSS 4 + Radix UI
- NextAuth authentication
- React Query for data fetching

### Business Requirements

✅ **Team Structure**: 2-3 teams organized by domain
   - Team 1: Investor Management (InvestorProfile + eKYC)
   - Team 2: Compliance & Administration (Compliance + Audit + Identity)
   - Team 3: Portfolio & Transactions (FundBalance + Payment + Notification)

✅ **Deployment**: Self-hosted / On-premises
   - Docker containerization required
   - Kubernetes or Docker Swarm orchestration
   - GitHub Actions or Azure DevOps CI/CD

✅ **API Integration**: Type-safe clients from OpenAPI specs

✅ **Timeline**: Immediate implementation (1-2 weeks setup)

---

## Architecture Options Evaluated

### Research Methodology

Three architectural patterns were thoroughly researched based on industry best practices in 2026:

### 1. Monorepo (Turborepo + pnpm) ⭐ **RECOMMENDED**

**Description**: Single repository with multiple Next.js apps and shared packages, orchestrated by Turborepo for optimal build performance.

**Pros**:
- ✅ Shared dependencies (single React/Next.js version)
- ✅ Easy code reusability across teams
- ✅ Atomic commits for coordinated changes
- ✅ Excellent type safety with shared packages
- ✅ Fast builds with Turborepo caching (3-5x speedup)
- ✅ Best developer experience
- ✅ Industry standard for 2025/2026

**Cons**:
- ⚠️ Medium complexity (learning curve)
- ⚠️ Potential merge conflicts in shared packages
- ⚠️ All apps may rebuild when core dependencies change
- ⚠️ Repository size grows over time

**Best for**: 3-20 teams with moderate code sharing needs

**Technology Stack**:
- pnpm workspaces (60-80% disk space savings)
- Turborepo (parallel builds, remote caching)
- Changesets (semantic versioning)
- Full Next.js App Router support

---

### 2. Multi-Zones (Native Next.js)

**Description**: Multiple independent Next.js applications served under one domain through routing configuration.

**Pros**:
- ✅ True independence (completely separate apps)
- ✅ Independent deployments
- ✅ Different tech stacks possible per zone
- ✅ No runtime overhead
- ✅ Simple to understand
- ✅ Full App Router support

**Cons**:
- ❌ Hard navigation (full page reload between zones)
- ❌ Difficult code sharing (requires published NPM packages)
- ❌ Limited cross-zone state management
- ❌ Must maintain complex routing configuration

**Best for**: 5-15 teams with minimal code sharing, different release cycles

---

### 3. Module Federation (Advanced Micro-Frontends)

**Description**: Runtime module sharing using Webpack 5 Module Federation for dynamic component loading.

**Pros**:
- ✅ Runtime component integration (no page reloads)
- ✅ Component-level sharing
- ✅ Most scalable for very large team counts
- ✅ Independent deployments

**Cons**:
- ❌ **Does NOT support Next.js App Router** (Pages Router only)
- ❌ Very high complexity (Webpack expertise required)
- ❌ SSR limitations in 2026
- ❌ Complex testing and debugging
- ❌ Higher infrastructure costs

**Best for**: 20+ teams, can accept Pages Router limitation

---

### Comparison Matrix

| Criterion | Monorepo | Multi-Zones | Module Federation |
|-----------|----------|-------------|-------------------|
| **Team Independence** | Medium | High | Very High |
| **Code Sharing** | Easy | Difficult | Runtime |
| **SSR Support** | Full (App Router) | Full (App Router) | Pages Router only |
| **Complexity** | Medium | Low | Very High |
| **Learning Curve** | Medium | Low | High |
| **Developer Experience** | Excellent | Good | Complex |
| **Build Performance** | Excellent (cached) | N/A | Good |
| **Type Safety** | Excellent | Good | Medium |
| **Deployment** | Docker + K8s | Docker + K8s | Docker + K8s |
| **Infrastructure Cost** | Low | Medium | High |
| **Suitable Team Size** | 2-20 teams | 5-15 teams | 20+ teams |

---

## Recommended Architecture

### PRIMARY STRATEGY: Monorepo (Turborepo + pnpm)

Based on comprehensive research and your specific requirements, **Monorepo is the clear winner** because:

1. **Backend Alignment**: Mirrors your microservices architecture
2. **Team Scale**: Perfect for 2-3 teams (can scale to 10+)
3. **Type Safety**: Shared types from backend APIs work seamlessly
4. **Current Stack**: Leverages your existing Next.js 16 App Router
5. **Developer Experience**: Fastest path to productivity
6. **Proven Pattern**: Industry standard in 2025/2026 (used by Vercel, Google, Meta)
7. **Self-Hosted Ready**: Docker deployment fully supported

### Optional Future Enhancement: Multi-Zones

If teams grow beyond 10 or require maximum independence, Multi-Zones can be added later for specific domains without disrupting the core monorepo structure.

---

## Project Structure

### Monorepo Layout

```
smartfund-frontend/                     # New root directory
├── apps/                               # Team applications
│   ├── investor-portal/               # Team 1: Investor self-service
│   │   ├── src/
│   │   │   ├── app/                   # Next.js App Router
│   │   │   │   ├── (auth)/           # Auth routes
│   │   │   │   ├── profile/          # InvestorProfile features
│   │   │   │   ├── ekyc/             # eKYC features
│   │   │   │   └── layout.tsx
│   │   │   ├── components/           # App-specific components
│   │   │   └── lib/                  # App-specific utilities
│   │   ├── package.json
│   │   ├── next.config.ts
│   │   ├── tsconfig.json
│   │   └── Dockerfile
│   │
│   ├── compliance-dashboard/          # Team 2: Compliance & Admin
│   │   ├── src/
│   │   │   ├── app/
│   │   │   │   ├── compliance/       # Compliance workflows
│   │   │   │   ├── audit/            # Audit logs
│   │   │   │   ├── users/            # Identity management
│   │   │   │   └── layout.tsx
│   │   │   ├── components/
│   │   │   └── lib/
│   │   ├── package.json
│   │   ├── next.config.ts
│   │   └── Dockerfile
│   │
│   └── portfolio-management/          # Team 3: Portfolio & Transactions
│       ├── src/
│       │   ├── app/
│       │   │   ├── balances/         # Fund balances
│       │   │   ├── payments/         # Payment processing
│       │   │   ├── nav/              # NAV calculation
│       │   │   └── layout.tsx
│       │   ├── components/
│       │   └── lib/
│       ├── package.json
│       ├── next.config.ts
│       └── Dockerfile
│
├── packages/                          # Shared packages
│   ├── ui-components/                 # Design system
│   │   ├── src/
│   │   │   ├── components/           # Button, Input, Modal, etc.
│   │   │   │   ├── button.tsx
│   │   │   │   ├── input.tsx
│   │   │   │   ├── modal.tsx
│   │   │   │   └── ...
│   │   │   ├── layout/               # Header, Footer, Sidebar
│   │   │   │   ├── header.tsx
│   │   │   │   ├── footer.tsx
│   │   │   │   ├── sidebar.tsx
│   │   │   │   └── main-layout.tsx
│   │   │   ├── styles/               # Global styles
│   │   │   └── index.ts
│   │   ├── tailwind.config.ts        # Shared Tailwind config
│   │   ├── package.json
│   │   └── tsconfig.json
│   │
│   ├── api-client/                   # Auto-generated API clients
│   │   ├── scripts/
│   │   │   └── generate.sh           # OpenAPI code generation
│   │   ├── src/
│   │   │   ├── generated/            # Auto-generated (gitignored)
│   │   │   │   ├── identity/
│   │   │   │   ├── investor-profile/
│   │   │   │   ├── ekyc/
│   │   │   │   ├── compliance/
│   │   │   │   ├── audit/
│   │   │   │   ├── fund-balance/
│   │   │   │   ├── payment/
│   │   │   │   └── notification/
│   │   │   ├── clients/              # Wrapper classes
│   │   │   │   ├── identity-client.ts
│   │   │   │   ├── investor-client.ts
│   │   │   │   └── ...
│   │   │   ├── queries/              # React Query hooks
│   │   │   │   ├── investor-queries.ts
│   │   │   │   ├── ekyc-queries.ts
│   │   │   │   └── ...
│   │   │   └── index.ts
│   │   ├── package.json
│   │   └── tsconfig.json
│   │
│   ├── auth/                         # NextAuth configuration
│   │   ├── src/
│   │   │   ├── nextauth.config.ts    # Shared NextAuth config
│   │   │   ├── providers/            # Auth providers
│   │   │   ├── middleware.ts         # Auth middleware
│   │   │   ├── guards/               # AuthGuard, PermissionGuard
│   │   │   └── utils.ts              # Session helpers
│   │   ├── package.json
│   │   └── tsconfig.json
│   │
│   ├── types/                        # Shared TypeScript types
│   │   ├── src/
│   │   │   ├── investor.ts
│   │   │   ├── payment.ts
│   │   │   ├── common.ts
│   │   │   └── index.ts
│   │   └── package.json
│   │
│   ├── utils/                        # Common utilities
│   │   ├── src/
│   │   │   ├── date.ts               # Date formatters
│   │   │   ├── validation.ts         # Validators
│   │   │   ├── currency.ts           # Currency helpers
│   │   │   └── index.ts
│   │   └── package.json
│   │
│   ├── config-eslint/                # Shared ESLint config
│   │   ├── index.js
│   │   └── package.json
│   │
│   └── config-typescript/            # Shared TypeScript config
│       ├── base.json
│       ├── nextjs.json
│       └── package.json
│
├── .github/
│   └── workflows/
│       └── build-and-deploy.yml      # CI/CD pipeline
│
├── pnpm-workspace.yaml               # pnpm workspace config
├── turbo.json                        # Turborepo config
├── package.json                      # Root package.json
├── .changeset/                       # Changesets for versioning
├── docker-compose.frontend.yml       # Docker Compose for dev
├── .dockerignore
├── .gitignore
└── README.md
```

### Team Ownership Model

| Resource | Owner | Access |
|----------|-------|--------|
| **Apps** | Single team per app | Full control |
| **Packages** | Shared (CODEOWNERS) | All teams contribute |
| **UI Components** | Design system team | Maintain standards |
| **API Clients** | DevOps/Backend teams | Auto-generated |

---

## Implementation Plan

### Timeline: 2 Weeks

#### Week 1: Foundation & Migration

**Day 1-2: Initialize Monorepo**

```bash
# Create new directory structure
cd e:\final_project\SmartFund
mkdir smartfund-frontend
cd smartfund-frontend

# Initialize pnpm workspace
pnpm init

# Install core dependencies
pnpm add -Dw turbo @changesets/cli typescript @types/node

# Create workspace config
# Create turbo.json
# Create folder structure
mkdir -p apps packages
```

**Day 3-4: Migrate Existing App**

```bash
# Move current Next.js app
mv ../nextapp apps/dashboard

# Update package name
cd apps/dashboard
# Edit package.json: "name": "@sfms/dashboard"

# Configure for monorepo
# Update next.config.ts
# Update tsconfig.json

# Test
cd ../..
pnpm install
pnpm --filter dashboard dev
```

**Day 5: Extract Shared Packages**

Create 5 shared packages:
1. `packages/ui-components/` - Move UI components from dashboard
2. `packages/auth/` - Extract NextAuth configuration
3. `packages/types/` - Create shared TypeScript types
4. `packages/utils/` - Move common utilities
5. `packages/config-typescript/` - Shared TS config

**Day 6-7: API Client Generation**

```bash
# Install code generation tools
pnpm add -Dw openapi-typescript-codegen

# Create api-client package structure
mkdir -p packages/api-client/src/{generated,clients,queries}
mkdir -p packages/api-client/scripts

# Create generation script
# scripts/generate.sh
```

Generation script:
```bash
#!/bin/bash
# Fetch OpenAPI specs from backend
curl http://localhost:44366/swagger/v1/swagger.json > specs/investor-profile.json
curl http://localhost:44367/swagger/v1/swagger.json > specs/identity.json
curl http://localhost:44368/swagger/v1/swagger.json > specs/ekyc.json
curl http://localhost:44369/swagger/v1/swagger.json > specs/compliance.json
curl http://localhost:44370/swagger/v1/swagger.json > specs/audit.json
curl http://localhost:44371/swagger/v1/swagger.json > specs/fund-balance.json
curl http://localhost:44372/swagger/v1/swagger.json > specs/payment.json
curl http://localhost:44373/swagger/v1/swagger.json > specs/notification.json

# Generate TypeScript clients
for service in investor-profile identity ekyc compliance audit fund-balance payment notification; do
  openapi-typescript-codegen \
    --input specs/${service}.json \
    --output src/generated/${service} \
    --client axios
done
```

#### Week 2: Team Apps & Deployment

**Day 8-9: Create Team Apps**

```bash
cd apps

# Team 1: Investor Portal
pnpm create next-app investor-portal --typescript --tailwind --app
# Configure for monorepo

# Team 2: Compliance Dashboard
pnpm create next-app compliance-dashboard --typescript --tailwind --app
# Configure for monorepo

# Team 3: Portfolio Management
pnpm create next-app portfolio-management --typescript --tailwind --app
# Configure for monorepo
```

**Day 10-11: Docker Configuration**

Create Dockerfile for each app:

```dockerfile
# apps/investor-portal/Dockerfile
FROM node:20-alpine AS base
RUN npm install -g pnpm

FROM base AS dependencies
WORKDIR /app
COPY pnpm-workspace.yaml package.json pnpm-lock.yaml ./
COPY apps/investor-portal/package.json ./apps/investor-portal/
COPY packages/ ./packages/
RUN pnpm install --frozen-lockfile

FROM base AS build
WORKDIR /app
COPY --from=dependencies /app/node_modules ./node_modules
COPY . .
RUN pnpm --filter investor-portal build

FROM base AS runner
WORKDIR /app
ENV NODE_ENV=production
COPY --from=build /app/apps/investor-portal/.next ./apps/investor-portal/.next
COPY --from=build /app/apps/investor-portal/public ./apps/investor-portal/public
COPY --from=build /app/apps/investor-portal/package.json ./apps/investor-portal/
COPY --from=build /app/node_modules ./node_modules

EXPOSE 3000
CMD ["pnpm", "--filter", "investor-portal", "start"]
```

**Day 12-13: CI/CD Pipeline**

Create GitHub Actions workflow:

```yaml
# .github/workflows/build-and-deploy.yml
name: Build and Deploy Frontend Apps

on:
  push:
    branches: [main, develop]
  pull_request:
    branches: [main]

jobs:
  detect-changes:
    runs-on: ubuntu-latest
    outputs:
      apps: ${{ steps.filter.outputs.changes }}
    steps:
      - uses: actions/checkout@v4
      - uses: dorny/paths-filter@v2
        id: filter
        with:
          filters: |
            investor-portal:
              - 'apps/investor-portal/**'
              - 'packages/**'
            compliance-dashboard:
              - 'apps/compliance-dashboard/**'
              - 'packages/**'
            portfolio-management:
              - 'apps/portfolio-management/**'
              - 'packages/**'

  build-and-test:
    needs: detect-changes
    runs-on: ubuntu-latest
    strategy:
      matrix:
        app: ${{ fromJSON(needs.detect-changes.outputs.apps) }}
    steps:
      - uses: actions/checkout@v4

      - name: Setup pnpm
        uses: pnpm/action-setup@v2
        with:
          version: 9.15.0

      - name: Setup Node.js
        uses: actions/setup-node@v4
        with:
          node-version: '20'
          cache: 'pnpm'

      - name: Install dependencies
        run: pnpm install --frozen-lockfile

      - name: Run Turborepo build
        run: pnpm build --filter=${{ matrix.app }}

      - name: Run tests
        run: pnpm test --filter=${{ matrix.app }}

      - name: Build Docker image
        run: |
          docker build -f apps/${{ matrix.app }}/Dockerfile \
            -t sfms-registry/${{ matrix.app }}:${{ github.sha }} \
            -t sfms-registry/${{ matrix.app }}:latest \
            .

      - name: Push to registry
        if: github.ref == 'refs/heads/main'
        run: |
          echo "${{ secrets.REGISTRY_PASSWORD }}" | docker login sfms-registry -u ${{ secrets.REGISTRY_USERNAME }} --password-stdin
          docker push sfms-registry/${{ matrix.app }}:${{ github.sha }}
          docker push sfms-registry/${{ matrix.app }}:latest

      - name: Deploy to Kubernetes
        if: github.ref == 'refs/heads/main'
        run: |
          kubectl set image deployment/${{ matrix.app }} \
            ${{ matrix.app }}=sfms-registry/${{ matrix.app }}:${{ github.sha }} \
            -n sfms-frontend
```

**Day 14: Documentation & Testing**

1. Create documentation:
   - `CONTRIBUTING.md` - Contribution guidelines
   - `DEVELOPMENT.md` - Local development guide
   - `DEPLOYMENT.md` - Deployment instructions
   - `ARCHITECTURE.md` - Architecture overview

2. Set up Storybook:
```bash
cd packages/ui-components
pnpm dlx storybook@latest init
```

3. Write tests:
   - Unit tests for utils
   - Component tests for ui-components
   - Integration tests for API clients

---

## Deployment Strategy

### Self-Hosted Docker + Kubernetes

#### Docker Compose (Development)

```yaml
# docker-compose.frontend.yml
version: '3.8'

services:
  investor-portal:
    build:
      context: .
      dockerfile: apps/investor-portal/Dockerfile
    ports:
      - "3000:3000"
    environment:
      - NEXTAUTH_URL=http://localhost:3000
      - API_GATEWAY_URL=http://api-gateway:8080
    networks:
      - sfms-network

  compliance-dashboard:
    build:
      context: .
      dockerfile: apps/compliance-dashboard/Dockerfile
    ports:
      - "3001:3000"
    environment:
      - NEXTAUTH_URL=http://localhost:3001
      - API_GATEWAY_URL=http://api-gateway:8080
    networks:
      - sfms-network

  portfolio-management:
    build:
      context: .
      dockerfile: apps/portfolio-management/Dockerfile
    ports:
      - "3002:3000"
    environment:
      - NEXTAUTH_URL=http://localhost:3002
      - API_GATEWAY_URL=http://api-gateway:8080
    networks:
      - sfms-network

networks:
  sfms-network:
    external: true
```

#### Kubernetes (Production)

```yaml
# k8s/investor-portal-deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: investor-portal
  namespace: sfms-frontend
spec:
  replicas: 3
  selector:
    matchLabels:
      app: investor-portal
  template:
    metadata:
      labels:
        app: investor-portal
    spec:
      containers:
      - name: investor-portal
        image: sfms-registry/investor-portal:latest
        ports:
        - containerPort: 3000
        env:
        - name: NEXTAUTH_URL
          value: "https://investor.sfms.local"
        - name: API_GATEWAY_URL
          value: "https://api.sfms.local"
        resources:
          requests:
            memory: "256Mi"
            cpu: "250m"
          limits:
            memory: "512Mi"
            cpu: "500m"
---
apiVersion: v1
kind: Service
metadata:
  name: investor-portal-service
  namespace: sfms-frontend
spec:
  selector:
    app: investor-portal
  ports:
  - protocol: TCP
    port: 80
    targetPort: 3000
  type: ClusterIP
```

---

## Team Workflow

### Daily Development

```bash
# Install all dependencies (from root)
pnpm install

# Run specific app
pnpm --filter investor-portal dev

# Run all apps in parallel
pnpm dev

# Build with caching (instant second build!)
pnpm build

# Run tests for changed packages
pnpm test --filter=...[origin/main]
```

### Making Changes to Shared Packages

```bash
# Edit packages/ui-components/src/button.tsx
# All apps hot-reload automatically!

# Create changeset for tracking
pnpm changeset
# Select packages changed
# Describe changes
# Commit changeset file with code

git add .
git commit -m "feat: update button component"
git push
```

### Deployment

```bash
# Option 1: Deploy specific app
kubectl apply -f k8s/investor-portal-deployment.yaml

# Option 2: CI/CD auto-deploys on merge to main
git checkout main
git merge feature/new-investor-page
git push  # GitHub Actions triggers deployment
```

---

## Migration Path

### From Current Single App

#### Step 1: Backup

```bash
cd e:\final_project\SmartFund
git checkout -b feature/monorepo-migration
cp -r nextapp nextapp-backup
```

#### Step 2: Initialize Monorepo

```bash
mkdir smartfund-frontend
cd smartfund-frontend
pnpm init
```

Create `pnpm-workspace.yaml`:
```yaml
packages:
  - 'apps/*'
  - 'packages/*'
```

Create `turbo.json`:
```json
{
  "$schema": "https://turbo.build/schema.json",
  "pipeline": {
    "build": {
      "dependsOn": ["^build"],
      "outputs": [".next/**", "dist/**"]
    },
    "dev": {
      "cache": false,
      "persistent": true
    },
    "lint": { "outputs": [] },
    "type-check": { "outputs": [] },
    "test": { "outputs": ["coverage/**"] }
  }
}
```

#### Step 3: Move Current App

```bash
mv ../nextapp apps/dashboard
cd apps/dashboard
# Edit package.json: "name": "@sfms/dashboard"
```

#### Step 4: Extract Shared Code

Move components to packages:
- `apps/dashboard/src/components/ui/*` → `packages/ui-components/src/components/`
- `apps/dashboard/src/components/layout/*` → `packages/ui-components/src/layout/`
- NextAuth config → `packages/auth/src/`
- Common types → `packages/types/src/`

#### Step 5: Update Import Paths

```typescript
// Before
import { Button } from '@/components/ui/button'
import { useAuth } from '@/lib/auth'

// After
import { Button } from '@sfms/ui-components'
import { useAuth } from '@sfms/auth'
```

#### Step 6: Test Build

```bash
cd ../..  # Back to root
pnpm install
pnpm dev
pnpm build
```

#### Step 7: Update CI/CD

Update GitHub Actions to use monorepo structure.

---

## Configuration Files

### Root package.json

```json
{
  "name": "smartfund-frontend",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "dev": "turbo run dev",
    "build": "turbo run build",
    "lint": "turbo run lint",
    "test": "turbo run test",
    "type-check": "turbo run type-check",
    "changeset": "changeset",
    "version-packages": "changeset version",
    "release": "turbo run build && changeset publish"
  },
  "devDependencies": {
    "@changesets/cli": "^2.27.1",
    "turbo": "^2.3.3",
    "typescript": "^5",
    "@types/node": "^20"
  },
  "packageManager": "pnpm@9.15.0"
}
```

### App next.config.ts

```typescript
import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  transpilePackages: [
    "@sfms/ui-components",
    "@sfms/auth",
    "@sfms/api-client",
    "@sfms/types",
    "@sfms/utils"
  ],
  experimental: {
    externalDir: true,
  },
  output: 'standalone', // For Docker deployment
};

export default nextConfig;
```

### App tsconfig.json

```json
{
  "extends": "../../packages/config-typescript/nextjs.json",
  "compilerOptions": {
    "paths": {
      "@/*": ["./src/*"],
      "@sfms/ui-components": ["../../packages/ui-components/src"],
      "@sfms/auth": ["../../packages/auth/src"],
      "@sfms/api-client": ["../../packages/api-client/src"],
      "@sfms/types": ["../../packages/types/src"],
      "@sfms/utils": ["../../packages/utils/src"]
    }
  },
  "include": ["next-env.d.ts", "**/*.ts", "**/*.tsx"],
  "exclude": ["node_modules"]
}
```

---

## Verification Checklist

After implementation, verify:

### ✅ Build & Development

```bash
# 1. All apps build successfully
pnpm build

# 2. Second build uses cache (instant!)
pnpm build

# 3. Development mode runs all apps
pnpm dev

# 4. Type checking passes
pnpm type-check
```

### ✅ API Integration

```bash
# 5. Generate API clients from backend
pnpm --filter @sfms/api-client generate

# 6. Test API calls in apps
curl http://localhost:3000/api/investors
```

### ✅ Docker Deployment

```bash
# 7. Build Docker images
docker-compose -f docker-compose.frontend.yml build

# 8. Run containers
docker-compose -f docker-compose.frontend.yml up

# 9. Access apps
curl http://localhost:3000  # investor-portal
curl http://localhost:3001  # compliance-dashboard
curl http://localhost:3002  # portfolio-management
```

### ✅ Hot Reload

```bash
# 10. Edit packages/ui-components/src/button.tsx
# Verify all apps reload automatically
```

---

## Benefits Summary

### For Developers

✅ **Fast Builds**: Turborepo caching makes second builds instant
✅ **Type Safety**: Auto-generated API clients prevent runtime errors
✅ **Hot Reload**: Changes to shared packages reflect immediately
✅ **Clear Structure**: Easy to find code
✅ **Modern Stack**: Next.js 16, React 19, TypeScript 5

### For Teams

✅ **Independence**: Each team owns their app
✅ **Code Sharing**: Reuse components without duplication
✅ **Parallel Development**: No blocking between teams
✅ **Clear Boundaries**: CODEOWNERS defines ownership
✅ **Easy Onboarding**: Consistent structure across apps

### For Operations

✅ **Independent Deployment**: Deploy apps without affecting others
✅ **Docker Ready**: Containerization built-in
✅ **CI/CD Optimized**: Only builds changed apps
✅ **Self-Hosted**: Full control over infrastructure
✅ **Scalable**: Add new apps easily

---

## Technology Stack

### Core Tools
- **Package Manager**: pnpm 9.15.0
- **Build System**: Turborepo 2.3.3
- **Version Management**: Changesets
- **Container**: Docker + Kubernetes

### Frontend Stack
- **Framework**: Next.js 16 (App Router)
- **UI Library**: React 19
- **Language**: TypeScript 5
- **Styling**: TailwindCSS 4
- **Components**: Radix UI
- **Auth**: NextAuth
- **Data Fetching**: React Query

### Code Generation
- **API Clients**: openapi-typescript-codegen
- **Type Safety**: Auto-generated from OpenAPI specs

---

## Next Steps

1. ✅ **Review this document** with team leads
2. ✅ **Schedule kickoff meeting** (1 hour)
3. 🚀 **Start Phase 1** (Week 1: Foundation)
4. 🚀 **Complete Phase 2** (Week 2: Team Apps)
5. 📚 **Document workflow** for teams
6. 🎓 **Train developers** on monorepo patterns

---

## References

### Official Documentation
- [Turborepo Documentation](https://turbo.build/repo/docs)
- [pnpm Workspaces](https://pnpm.io/workspaces)
- [Next.js Monorepo Guide](https://nextjs.org/docs/app/guides/monorepos)
- [Changesets Guide](https://github.com/changesets/changesets)

### Research Sources
- [Module Federation in Next.js](https://medium.com/better-dev-nextjs-react/module-federation-in-next-js-micro-frontends-that-actually-work)
- [Turborepo: Making Monorepos Fast](https://rohitarya18.medium.com/turborepo-explained-making-monorepos-fast-scalable)
- [Top 5 Monorepo Tools for 2025](https://www.aviator.co/blog/monorepo-tools/)
- [Next.js Multi-Zones Guide](https://nextjs.org/docs/app/guides/multi-zones)

---

**Document Version**: 2.0
**Created**: January 14, 2026
**Author**: SFMS Development Team
**Status**: ✅ Ready for Implementation
