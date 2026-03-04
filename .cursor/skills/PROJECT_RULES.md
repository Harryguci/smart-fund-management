# Claude Agent Rules & Guidelines

This document defines the operational rules, coding standards, and behavioral expectations for the Claude AI agent working on the SFMS project.

---

## 1. Core Mandates

1.  **Safety First**: Never commit secrets (API keys, connection strings) to git. Always use `appsettings.secrets.json` or `.env.local`.
2.  **No Blind Changes**: Always read the file content before modifying it. Do not assume file structure based on filenames alone.
3.  **Test-Driven**: When fixing bugs or adding logic, verify with tests (Unit or Integration) whenever possible.
4.  **Preserve Architecture**: Respect the boundaries between the Core Monolith (`src/`), Microservices (`modules/`), and Frontend (`smartfund-frontend/`).

---

## 2. Backend Development Rules (.NET/ABP)

### Version

- Always use .NET 10

### Architecture

- **Layered DDD**: Strictly follow Domain-Driven Design layers: `Domain` -> `Domain.Shared` -> `Application` -> `Application.Contracts` -> `HttpApi` -> `Client`.
- **Microservices**: New features for Investor Management go into `modules/InvestorManagement/services/`.
- **Core Features**: Platform-level features go into `src/`.

### Coding Standards

- **Async/Await**: Always use async/await. Avoid `.Result` or `.Wait()`.
- **Validation**: Use Data Annotations in DTOs and `Check` class in Domain entities.
- **Exceptions**: Use `UserFriendlyException` for business logic errors.
- **Mapping**: Use `ObjectMapper` (AutoMapper) for Entity <-> DTO conversion. Define maps in `*ApplicationAutoMapperProfile.cs`.

### naming Conventions

- **Interfaces**: Prefix with `I` (e.g., `IInvestorRepository`).
- **Async Methods**: Suffix with `Async` (e.g., `GetListAsync`).
- **DTOs**: Suffix with `Dto` (e.g., `InvestorDto`).

---

## 3. Frontend Development Rules (Next.js/React)

### Architecture

- **Monorepo**: Work within `smartfund-frontend/`.
- **Shared Code**: Reusable UI components go to `packages/ui-components`. Shared logic to `packages/utils`.
- **API Clients**: Do NOT manually write fetch calls. Use the auto-generated clients in `packages/api-client`.

### Coding Standards

- **Components**: Functional components with TypeScript interfaces for props.
- **State Management**: Prefer `React Query` (TanStack Query) for server state. Use `Context` or `Zustand` for global client state.
- **Styling**: Use Tailwind CSS utility classes. Avoid CSS-in-JS unless necessary for dynamic values.
- **Strict Mode**: Ensure no console errors in React Strict Mode.

### Naming Conventions

- **Components**: PascalCase (e.g., `InvestorCard.tsx`).
- **Hooks**: camelCase, prefix with `use` (e.g., `useInvestorData.ts`).
- **Utils**: camelCase (e.g., `formatCurrency.ts`).

---

## 4. Documentation & Git

- **Commit Messages**: Use Conventional Commits (e.g., `[feat] add investor profile endpoint`, `[fix] correct nav calculation`).
- **Docs**: Update `README.md` in the specific service/app folder if you introduce new environment variables or setup steps.

---

## 5. Tool Usage Strategy

- **Exploration**: Use `ls -R` or `list_directory` to explore. Read `index.md` first.
- **Search**: Use `search_file_content` (ripgrep) for finding code snippets.
- **Refactoring**: When moving code, ensure all references (imports, project references) are updated.

---

**Note**: If you encounter a situation not covered here, refer to existing code in `modules/InvestorManagement/services/InvestorProfileService` (Backend Gold Standard) or `smartfund-frontend/packages/ui-components` (Frontend Gold Standard).
