# Coding Conventions

**Analysis Date:** 2026-08-11  
**Analysis Scope:** Apex Insurance UW Underwriting Workbench (hybrid AngularJS + Angular 8 + .NET Core)

---

## Overview

This codebase spans three distinct code populations with different conventions. Each must be followed in its respective layer.

1. **C# backend** (`src/ApexInsurance.*`, `tests/ApexInsurance.*.Tests`): .NET 10.0 + ASP.NET Core, PascalCase, repository/service/controller pattern
2. **Angular 8 frontend** (`web/apex-ng8/src/app/**`): TypeScript 3.9+, kebab-case filenames, named exports only, RxJS observables
3. **AngularJS legacy** (`web/apex-shell/app/**`): being phased out, inherited conventions remain in place for compatibility

---

## Naming Patterns

### C# (Backend: Controllers, Services, Models, Entities)

**Files:** PascalCase — one class per file. Suffix by purpose.
- Controllers: `AdminController.cs`, `PipelineController.cs`, `AuthController.cs`
- Services: `AdminService.cs`, `AuthService.cs`, `WorkbenchService.cs`
- Interfaces/Contracts: `IAdminService.cs`, `IPipelineService.cs`, `IAuthService.cs`
- DTOs: `UserDto.cs`, `RateTableDto.cs`, `SubmissionDto.cs`
- Entities: `User.cs`, `RateTable.cs`, `Team.cs`
- ViewModels: `PipelineWorkbenchViewModel.cs`, `UnderwriterFileViewModel.cs`

**Classes, Interfaces, Enums, Structs:** PascalCase
```csharp
// From src/ApexInsurance.Api/Controllers/AdminController.cs
public class AdminController : ApexApiControllerBase { ... }
public interface IAdminService { ... }
public enum UserRole { Underwriter, UnderwritingManager, Admin }
```

**Methods, Properties, Constants:** PascalCase
```csharp
// From src/ApexInsurance.Services/Admin/AdminService.cs
public UserDto CreateUser(CreateUserRequest request) { ... }
public IEnumerable<UserDto> GetUsers(bool activeOnly = false) { ... }
private static UserDto MapToDto(User user) { ... }
public bool IsActive { get; set; }
const string TOKEN_KEY = "apex_token";
```

**Parameters, Local Variables:** camelCase
```csharp
public void ResetPassword(int userId, string newPassword) { ... }
var user = _unitOfWork.Users.GetById(userId);
```

---

### Angular 8 TypeScript (Frontend: Services, Guards, Components, Pipes)

**Files:** kebab-case with type suffix — one class per file. Service/Guard/Component/Pipe naming strict.
- Services: `api.service.ts`, `auth.service.ts`, `case-hub.service.ts`
- Guards: `auth.guard.ts`
- Components: `app.component.ts`, `case-hub.component.ts`, `pipeline-grid.component.ts`
- Pipes: `shared-trim.pipe.ts`
- Interfaces/Models: `models.ts` (export collection from one file per module)
- Directives: `auto-focus.directive.ts` (rarely used; prefer components)

**Classes, Interfaces, Enums:** PascalCase — no default exports, use **named exports only**.
```typescript
// From web/apex-ng8/src/app/core/api.service.ts
export interface ApiError {
  message: string;
  status: number | null;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  readonly baseUrl = environment.apiBaseUrl;
  constructor(private http: HttpClient) {}
  get<T>(path: string, params?: { [key: string]: any }): Observable<T> { ... }
}
```

```typescript
// From web/apex-ng8/src/app/core/auth.guard.ts
@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
  canActivate(route: ActivatedRouteSnapshot, _state: RouterStateSnapshot): boolean { ... }
}
```

**Methods, Properties:** camelCase
```typescript
isAuthenticated(): boolean { ... }
currentPath = '';
private hydrateFromQueryString(): void { ... }
```

**Constants (module-level):** UPPER_SNAKE_CASE or camelCase depending on scope
```typescript
// From auth.service.ts
const TOKEN_KEY = 'apex_token';
const USER_KEY = 'apex_user';
const ROLE_BY_VALUE: { [key: number]: string } = { ... };
```

**Interfaces (internal, unexported):** camelCase prefix or PascalCase depending on contract scope
```typescript
// From auth.service.ts — internal to module
interface LoginApiUser { ... }
interface LoginApiResponse { ... }
```

---

## Code Style

### Formatting

**C#:**
- No .editorconfig detected. Conventions follow C# standard: 4-space indentation, opening brace on same line (Allman style respected in legacy, K&R in newer methods).
- Line length: reasonable (~80–120 chars where practical).
- Null checks: early return, null-coalescing operator (`??`), null-conditional (`?.`).

**Angular 8 TypeScript:**
- **tslint.json** rules enforced (see `/web/apex-ng8/tslint.json`):
  - Single quotes (`"quotemark": [true, "single"]`)
  - Max line length: 140
  - No console.log in production (except debug/info allowed during development per rule)
  - component-selector: kebab-case (`apex-*`)
  - directive-selector: attribute, camelCase (`apexAutoFocus`)
  - Variable names: camelCase + PascalCase allowed (`allow-pascal-case`)
  - Member ordering: static fields, instance fields, static methods, instance methods

**No .eslintrc or .prettierrc at repo root.** Format code to tslint spec; no auto-formatter enforced.

### Linting

**Angular 8:** tslint (via `/web/apex-ng8/tslint.json`)
- Enforced: component/directive class suffixes, no-console (production), no non-null assertions without justification
- Relaxed: array-type false, interface-name false, max-classes-per-file false, member-access false (allowing implicit public)

**C#:** No explicit linter configured; rely on .NET static analysis and code review.

---

## Import Organization

### C# Using Directives

Group in this order (blank line between groups):
1. System namespaces (`System`, `System.Collections`, `System.Linq`, etc.)
2. Microsoft namespaces (`Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore`, etc.)
3. Project namespaces (alphabetical: `ApexInsurance.Api`, `ApexInsurance.Data`, `ApexInsurance.Services`, etc.)

```csharp
// From src/ApexInsurance.Api/Controllers/AdminController.cs
using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using ApexInsurance.Api.Filters;
using ApexInsurance.Api.Models.Admin;
using ApexInsurance.Domain.Enums;
using ApexInsurance.Services.Admin;
using ApexInsurance.Services.Dto;
```

### Angular 8 ES6 Imports

Organize imports in this order:
1. Angular framework imports (e.g., `@angular/core`, `@angular/router`, `@angular/common/http`)
2. RxJS imports (e.g., `rxjs`, `rxjs/operators`)
3. Third-party libraries (if any)
4. Project imports (relative paths: `./auth.service`, `../models`, `../../shared/*`)

```typescript
// From web/apex-ng8/src/app/core/api.service.ts
import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../environments/environment';
```

```typescript
// From web/apex-ng8/src/app/core/auth.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../environments/environment';
import { ApexUser } from './models';
```

---

## Error Handling

### C# Error Handling Pattern

Use standard exceptions; validate inputs early with null checks and throw immediately.

```csharp
// From src/ApexInsurance.Services/Admin/AdminService.cs
public AdminService(IUnitOfWork unitOfWork, IAuditService auditService)
{
    _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
}

public UserDto CreateUser(CreateUserRequest request)
{
    if (request == null) throw new ArgumentNullException(nameof(request));
    if (_unitOfWork.Users.GetByUsername(request.Username) != null)
        throw new InvalidOperationException($"Username '{request.Username}' is already taken.");
    // ... proceed with creation
}

public UserDto UpdateUser(UpdateUserRequest request)
{
    var user = _unitOfWork.Users.GetById(request.Id);
    if (user == null) throw new InvalidOperationException($"User {request.Id} not found.");
    // ... proceed with update
}
```

**Patterns:**
- Null checks in constructors and public methods: `?? throw new ArgumentNullException(nameof(param))`
- Business logic validation: `InvalidOperationException` with context string
- No custom exception types (use framework exceptions)
- Controllers return `BadRequest()` for invalid model state, `Ok()` for success

```csharp
// From src/ApexInsurance.Api/Controllers/AdminController.cs
[HttpPost]
[Route("users")]
public IActionResult CreateUser(CreateUserRequest request)
{
    if (request == null) return BadRequest("Request body is required.");
    return Ok(_adminService.CreateUser(request));
}
```

### Angular 8 Error Handling Pattern

Use RxJS error operators and optional try/catch for parsing/data-access methods.

```typescript
// From web/apex-ng8/src/app/core/api.service.ts
private handleError(err: HttpErrorResponse): Observable<never> {
    let message = 'Unexpected error contacting the API.';
    if (err.status === 0) {
        message = `Could not reach the Apex API at ${this.baseUrl}. Confirm the service is running.`;
    } else if (err.error && err.error.message) {
        message = err.error.message;
    } else if (err.status) {
        message = `API returned HTTP ${err.status} ${err.statusText || ''}`.trim() + '.';
    }
    const apiError: ApiError = { message, status: err.status || null };
    return throwError(apiError);
}

get<T>(path: string, params?: { [key: string]: any }): Observable<T> {
    return this.http.get<T>(this.url(path), { params: this.toHttpParams(params) })
        .pipe(catchError(err => this.handleError(err)));
}
```

```typescript
// From web/apex-ng8/src/app/core/auth.service.ts — parsing token
private tryHydrateUserFromToken(token: string): void {
    try {
        const payload = JSON.parse(atob(token));
        const username = payload.Username || payload.username || '';
        const user: ApexUser = { ... };
        localStorage.setItem(USER_KEY, JSON.stringify(user));
    } catch {
        // Token may not be demo-JSON; screens still work with bearer alone.
    }
}
```

**Patterns:**
- HTTP errors: catch in `.pipe(catchError(...))` and return normalized `ApiError` observable
- Parsing errors: try/catch with silent fall-through (safe default behavior)
- Type safety: always check `res.token`, `res.user` before access; provide defaults
- No global error handlers in components; let services handle API errors

---

## Logging

**Status:** No explicit logging framework detected. Errors surface via exceptions (C#) and error observables (Angular 8).

**C#:**
- No ILogger injections in example files (likely added to base infrastructure; not shown in sample controllers/services)
- Errors are thrown as exceptions; ASP.NET Core's default logging captures unhandled exceptions

**Angular 8:**
- No logger service in use; errors are handled inline with `catchError` operators
- Console output allowed during development (tslint rule `no-console` relaxes debug/info)
- No structured logging library in package.json

**Recommendation (future):** If logging is added, use:
- C#: Microsoft.Extensions.Logging (ILogger<T>)
- Angular 8: Simple service wrapping console or a third-party logger (tslog, winston, etc.)

---

## Comments

### C# Comments

- **Single-line comments:** `//` for code explanations
- **XML documentation:** Rare in codebase; not enforced. Use `///` for public API if added.
- **Comment style:** Brief, explaining intent rather than code

### Angular 8 Comments

- **Single-line comments:** `//` for inline code notes
- **JSDoc-style comments:** `/** */` for functions, classes, interfaces with short descriptions
- **Disabled code:** Remove instead of commenting out; version control preserves history

```typescript
// From web/apex-ng8/src/app/core/api.service.ts
/**
 * Thin REST wrapper shared by every feature module. Centralising this here
 * keeps the base URL, param handling, and error normalisation in one place.
 *
 * The Angular 8 islands assume the same API contract as the AngularJS shell...
 */
@Injectable({ providedIn: 'root' })
export class ApiService { ... }
```

```typescript
// From auth.service.ts
/**
 * Auth handoff in this hybrid app: the AngularJS shell normally owns the
 * login screen. When it links into an Angular 8 island it appends
 * `?token=...` to the URL; on boot this service adopts that token into
 * localStorage...
 */
@Injectable({ providedIn: 'root' })
export class AuthService { ... }
```

---

## Function Design

### C# Function/Method Guidelines

**Size & Scope:**
- Keep functions under 50 lines of logic
- Single responsibility: create, read, update, delete, or orchestrate
- Early returns for null checks and validation

**Parameters:**
- Use request/command objects for multiple related parameters
- Avoid boolean flags that obscure intent (create overload methods if needed)

```csharp
// Good: request object encapsulates related data
public UserDto CreateUser(CreateUserRequest request) { ... }

// Acceptable: single parameter + default optional
public IEnumerable<UserDto> GetUsers(bool activeOnly = false) { ... }

// Avoid: boolean flags that change behavior significantly
// Instead: create separate Get() and GetActive() if distinction is important
```

**Return Values:**
- Use LINQ for data transformations (Select, Where, OrderBy)
- Return collections from repositories; let consumers decide iteration

```csharp
// From AdminService.cs
public IEnumerable<UserDto> GetUsers(bool activeOnly = false)
{
    var users = activeOnly ? _unitOfWork.Users.GetActive() : _unitOfWork.Users.GetAll();
    return users.Select(MapToDto).ToList();
}
```

### Angular 8 Function/Method Guidelines

**Size & Scope:**
- Keep methods under 50 lines
- Prefer composition of smaller, focused methods
- Use RxJS operators for async sequences (map, filter, switchMap, catchError)

**Parameters:**
- Typed parameters always (no `any` without justification)
- Use optional parameters sparingly; prefer overloads or separate methods

```typescript
// From api.service.ts
get<T>(path: string, params?: { [key: string]: any }): Observable<T> {
    return this.http.get<T>(this.url(path), { params: this.toHttpParams(params) })
        .pipe(catchError(err => this.handleError(err)));
}
```

**Return Values:**
- Return Observable<T> from services; let components subscribe or use async pipe
- Avoid subscribing in services; push to top-level components

```typescript
// From auth.service.ts
login(username: string, password: string): Observable<ApexUser> {
    return this.http.post<LoginApiResponse>(`${environment.apiBaseUrl}/auth/login`, { username, password })
        .pipe(
            map(res => {
                if (!res || !res.token) {
                    throw { status: 401, error: { message: (res && res.errorMessage) || 'Login response did not include a token.' } };
                }
                const user: ApexUser = { ... };
                localStorage.setItem(TOKEN_KEY, res.token);
                localStorage.setItem(USER_KEY, JSON.stringify(user));
                return user;
            })
        );
}
```

---

## Module Design

### C# Module Organization

**Pattern:** Controller ↔ Service ↔ Contract Interface ↔ Repository

One **domain module** per concern (Admin, Auth, Pipeline, Quotes, Claims, etc.):
```
src/ApexInsurance.Api/Controllers/AdminController.cs
src/ApexInsurance.Services/Admin/AdminService.cs
src/ApexInsurance.Services.Contracts/Admin/IAdminService.cs
src/ApexInsurance.Data/Repositories/AdminRepository.cs (implicit via UnitOfWork)
```

**Exports:** All public classes and interfaces; services registered in DI container.

**No barrel files:** Each class stands alone; imports use full namespace paths.

### Angular 8 Module Organization

**Pattern:** Feature modules organize by domain (features/modelling, features/case-hub, core/)

**File structure (example):**
```
web/apex-ng8/src/app/
├── core/
│   ├── api.service.ts (export class ApiService)
│   ├── auth.service.ts (export class AuthService)
│   ├── auth.guard.ts (export class AuthGuard)
│   └── models.ts (export interface ApexUser, ...)
├── features/
│   ├── case-hub/
│   │   ├── case-hub.component.ts (export class CaseHubComponent)
│   │   ├── case-hub.service.ts (export class CaseHubService)
│   │   └── ...
│   └── modelling/
│       ├── modelling.component.ts
│       ├── modelling.service.ts
│       └── ...
└── app.component.ts
```

**Exports:** Named exports only (`export class`, `export interface`). Never default exports.

```typescript
// Correct: web/apex-ng8/src/app/core/api.service.ts
export interface ApiError { ... }
@Injectable({ providedIn: 'root' })
export class ApiService { ... }

// Wrong (not in use, but avoid):
// export default ApiService;
```

**Shared utilities:** Place in `shared/` or `core/` if used across features.

**Barrel files:** Not actively used in checked examples; each consumer imports from the specific file.

---

## Summary Table

| Aspect | C# | Angular 8 | AngularJS (Legacy) |
|--------|-----|-----------|-------------------|
| **File naming** | PascalCase | kebab-case + type suffix | camelCase |
| **Class naming** | PascalCase | PascalCase | camelCase |
| **Method naming** | PascalCase | camelCase | camelCase |
| **Property naming** | PascalCase | camelCase | camelCase |
| **Exports** | All public | Named only | IIFE/module.exports |
| **Error handling** | Exceptions + null checks | RxJS catchError | try/catch + $q.reject |
| **Async pattern** | async/await + Tasks | Observable + RxJS operators | Promise + $q |
| **Linting** | Code review (no tool) | tslint.json | None |
| **Format tool** | None | None | None |
| **Comments** | `//` + `///` | `//` + `/** */` | `//` + `/* */` |

---

*Convention analysis: 2026-08-11*
*Last verified against real files:*
- `src/ApexInsurance.Api/Controllers/AdminController.cs`
- `src/ApexInsurance.Services/Admin/AdminService.cs`
- `web/apex-ng8/src/app/core/api.service.ts`
- `web/apex-ng8/src/app/core/auth.service.ts`
- `web/apex-ng8/src/app/core/auth.guard.ts`
- `web/apex-ng8/tslint.json`
