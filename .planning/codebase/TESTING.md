# Testing Patterns

**Analysis Date:** 2026-08-11  
**Analysis Scope:** Apex Insurance UW Underwriting Workbench — Backend (xUnit), E2E (Playwright)

---

## Overview

This project uses two test frameworks:
1. **xUnit** — Backend unit tests (C# .NET 10.0)
2. **Playwright** — End-to-end browser tests (JavaScript/Node.js)

Coverage is currently thin on unit tests (2 "smoke test" files across 18 service modules) and stronger on E2E (10 spec files covering key user flows).

---

## Test Framework

### Backend: xUnit

**Framework:** xUnit 2.9.3  
**Test SDK:** Microsoft.NET.Test.Sdk 17.14.1  
**Coverage:** Coverlet.Collector 6.0.4 (code coverage analysis)  
**Runner (Visual Studio):** xunit.runner.visualstudio 3.1.4

**Run command:**
```bash
dotnet test tests/ApexInsurance.Api.Tests/
dotnet test tests/ApexInsurance.Services.Tests/
```

**View coverage report:**
```bash
# After running tests, coverage reports are generated in obj/
# Open ./obj/Debug/net10.0/coverage.json in tools like ReportGenerator
```

### Frontend: Playwright

**Framework:** @playwright/test ^1.49.1  
**Runtime:** Node.js (package.json in `tests/e2e/`)

**Run commands:**
```bash
cd tests/e2e
npm test                    # Run all tests
npm run test:smoke          # Run only @smoke-tagged tests
npm run test:ui             # Interactive mode
npm run report              # View HTML report
```

**Configuration:** `tests/e2e/playwright.config.js`
- **Base URL:** http://localhost:4200 (configurable via APEX_UI_URL)
- **API URL:** http://localhost:52840 (configurable via APEX_API_URL)
- **Timeout:** 60s per test, 15s per assertion
- **Browsers:** Chromium only
- **Parallel:** Disabled (fullyParallel: false, workers: 1)
- **Artifacts:** Traces on first retry, screenshots/videos on failure, HTML report

---

## Test File Organization

### Backend Test Files

**Location:**
- `tests/ApexInsurance.Api.Tests/` — API-layer smoke tests
- `tests/ApexInsurance.Services.Tests/` — Service/Security layer smoke tests

**File count:** 2 files total (smoke tests only)
- `tests/ApexInsurance.Api.Tests/UwStructureSmokeTests.cs` (4 test methods)
- `tests/ApexInsurance.Services.Tests/SecurityAndSharedSmokeTests.cs` (5 test methods)

**Note:** Thin coverage relative to the 18 service modules in production. No integration tests or repository-level tests currently included.

### Frontend E2E Test Files

**Location:** `tests/e2e/specs/` (10 spec files)

**File list:**
1. `auth.spec.js` — Authentication flows (login, logout, role-based nav)
2. `connect.spec.js` — API connectivity checks
3. `documents.spec.js` — Document upload/download workflows
4. `mi-policies-claims.spec.js` — Management information, policies, claims screens
5. `nav.spec.js` — Navigation between workbench sections
6. `openbox-support.spec.js` — OpenBox portal support workflows
7. `pipeline-and-risk.spec.js` — Pipeline workbench and risk submission (largest spec, 6k+ LOC)
8. `search.spec.js` — Cross-module search functionality
9. `tasks.spec.js` — Task management workflows
10. `uw-file.spec.js` — Underwriter file (submission) creation and editing

**Shared fixtures:** `tests/e2e/fixtures.js` (login, session management, API helpers)  
**Config:** `tests/e2e/playwright.config.js`

---

## Test Structure

### xUnit Test Structure

**Test class:** Public class with `[Fact]` or `[Theory]` attributes per test.  
**Test method:** Public void or Task; method name describes the scenario.

```csharp
// From tests/ApexInsurance.Api.Tests/UwStructureSmokeTests.cs
using Xunit;

namespace ApexInsurance.Api.Tests
{
    public class UwStructureSmokeTests
    {
        [Fact]
        public void ApiAssembly_ExposesPipelineAndSupportControllers()
        {
            var asm = typeof(ApexInsurance.Api.Controllers.PipelineController).Assembly;
            var names = asm.GetTypes().Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            Assert.Contains("PipelineController", names);
            Assert.Contains("UnderwriterFileController", names);
            Assert.Contains("SupportController", names);
        }

        [Fact]
        public void Contracts_ExposeWorkbenchInterfaces()
        {
            Assert.True(typeof(IPipelineService).IsInterface);
            Assert.True(typeof(IUnderwriterFileService).IsInterface);
            Assert.True(typeof(ISupportHealthService).IsInterface);
            Assert.True(typeof(IOpenBoxGateway).IsInterface);
        }

        [Fact]
        public void Ui_ViewModels_AreAvailable()
        {
            var vm = new PipelineWorkbenchViewModel
            {
                ActiveBucket = "upcoming",
                Page = 1,
                PageSize = 50
            };
            Assert.Equal("upcoming", vm.ActiveBucket);
            Assert.NotNull(typeof(UnderwriterFileViewModel));
            Assert.NotNull(typeof(SupportHealthViewModel));
        }

        [Fact]
        public void OpenBox_LocalGateway_ImplementsContract()
        {
            Assert.True(typeof(IOpenBoxGateway).IsAssignableFrom(typeof(LocalOpenBoxGateway)));
        }
    }
}
```

**Assertions:** xUnit Assert methods (`Assert.Equal`, `Assert.True`, `Assert.NotNull`, `Assert.Throws<>`, `Assert.Contains`, etc.)

### Playwright E2E Test Structure

**Test suite:** `test.describe('TC-NAME Description', () => { ... })`  
**Test case:** `test('TC-CODE-NN description @tag', async ({ fixtures }) => { ... })`  
**Assertions:** Playwright expect (`expect(locator).toBeVisible()`, `expect(page).toHaveURL()`, etc.)

```javascript
// From tests/e2e/specs/auth.spec.js
const { test, expect, USERS } = require('../fixtures');

test.describe('TC-AUTH Authentication', () => {
  test('TC-AUTH-01 valid login as uw1 @smoke', async ({ page, login }) => {
    await login(USERS.uw1);
    await expect(page.locator('.apex-topbar__username')).toBeVisible();
    await expect(page.locator('.apex-topbar__role')).toContainText(/Underwriter/i);
    await expect(page.locator('.apex-topbar__uw')).toHaveText('UW');
    await expect(page).toHaveURL(/pipeline/i);
  });

  test('TC-AUTH-02 invalid password stays on login @smoke', async ({ page }) => {
    await page.goto('/#!/login');
    await page.locator('#username').fill('uw1');
    await page.locator('#password').fill('WrongPassword!');
    await page.getByRole('button', { name: /sign in/i }).click();
    await expect(page.locator('.apex-alert--danger')).toBeVisible({ timeout: 10_000 });
    await expect(page.locator('.apex-chrome')).toHaveCount(0);
  });

  test('TC-AUTH-03 unauthenticated pipeline redirects to login @smoke', async ({ page, clearSession }) => {
    await clearSession();
    await page.goto('/#!/pipeline/upcoming');
    await expect(page).toHaveURL(/login/i);
  });

  test('TC-AUTH-04 demo role picker signs in', async ({ page }) => {
    await page.goto('/#!/login');
    await page.locator('.apex-login__demo-btn').filter({ hasText: /Underwriter/i }).first().click();
    await expect(page.locator('.apex-chrome')).toBeVisible({ timeout: 20_000 });
    await expect(page.locator('.apex-topbar__role')).toContainText(/Underwriter/i);
  });

  test('TC-AUTH-05 logout returns to login @smoke', async ({ page, login }) => {
    await login();
    await page.getByRole('button', { name: /log out/i }).click();
    await expect(page).toHaveURL(/login/i);
    await expect(page.locator('#username')).toBeVisible();
  });
});
```

**Selectors:** CSS selectors or `getByRole()` helper (best practice)  
**Waits:** `await expect(...).toBeVisible({ timeout: 20_000 })` for async state changes  
**Hooks:** `test.beforeEach()` for setup, `test.afterEach()` for cleanup (rarely used; fixtures handle it)

---

## Fixtures and Factories

### Playwright Test Fixtures

**File:** `tests/e2e/fixtures.js`

Fixtures extend the test context with reusable utilities. Factories and helpers are exported separately.

#### User Data

```javascript
const USERS = {
  uw1: { username: 'uw1', password: 'Password1!' },
  admin: { username: 'admin', password: 'Password1!' },
  mgr1: { username: 'mgr1', password: 'Password1!' },
  bro1: { username: 'bro1', password: 'Password1!' },
  cl1: { username: 'cl1', password: 'Password1!' }
};
```

#### Fixtures (Test Context Augmentation)

**`demo`**: Provides the default test user (USERS.uw1)
```javascript
demo: async ({}, use) => {
  await use(USERS.uw1);
}
// Usage in test:
test('...', async ({ demo }) => {
  // demo === USERS.uw1
});
```

**`users`**: Provides all user objects
```javascript
users: async ({}, use) => {
  await use(USERS);
}
// Usage:
test('...', async ({ users }) => {
  await login(users.admin);
});
```

**`apiURL`**: Provides the API base URL (configurable via environment)
```javascript
apiURL: async ({}, use) => {
  await use(API); // 'http://localhost:52840' or process.env.APEX_API_URL
}
```

**`login(user)`**: Async fixture for UI login via AngularJS shell
```javascript
login: async ({ page }, use) => {
  async function login(user = USERS.uw1) {
    await page.goto('/#!/login');
    await page.locator('#username').fill(user.username);
    await page.locator('#password').fill(user.password);
    await page.getByRole('button', { name: /sign in/i }).click();
    await expect(page.locator('.apex-chrome')).toBeVisible({ timeout: 20_000 });
  }
  await use(login);
}
// Usage:
test('...', async ({ page, login }) => {
  await login(USERS.admin);
  // Now authenticated, apex-chrome visible
});
```

**`clearSession()`**: Async fixture to clear cookies and localStorage
```javascript
clearSession: async ({ page, context }, use) => {
  async function clearSession() {
    await context.clearCookies();
    await page.goto('/#!/login');
    await page.evaluate(() => {
      localStorage.removeItem('apex_token');
      localStorage.removeItem('apex_user');
    });
  }
  await use(clearSession);
}
// Usage: test auth redirect flows
test('...', async ({ clearSession, page }) => {
  await clearSession();
  await page.goto('/#!/pipeline/upcoming');
  await expect(page).toHaveURL(/login/i);
});
```

**`apiLogin(user)`**: API-level login (returns token for direct API calls)
```javascript
apiLogin: async ({ request, apiURL }, use) => {
  async function apiLogin(user = USERS.uw1) {
    const res = await request.post(`${apiURL}/api/auth/login`, {
      data: { username: user.username, password: user.password }
    });
    expect(res.ok()).toBeTruthy();
    const body = await res.json();
    return body.token;
  }
  await use(apiLogin);
}
// Usage: for API-only tests (no UI)
```

#### Factories and Helpers

**`fillNewRiskViaAngular(page)`**: Direct scope manipulation for AngularJS forms
```javascript
async function fillNewRiskViaAngular(page) {
  await page.goto('/#!/submissions/new');
  await expect(page.getByRole('heading', { name: /new risk/i })).toBeVisible();
  await expect(page.locator('text=Loading brokers and insureds')).toHaveCount(0, { timeout: 20_000 });
  await page.evaluate(() => {
    // Access AngularJS scope directly (legacy interop)
    const scopeEl = document.querySelector('form[ng-submit="vm.submit()"]') || document.querySelector('[ng-view]');
    const scope = window.angular.element(scopeEl).scope();
    const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
    if (!vm) throw new Error('SubmissionCreateController scope not found');
    if (!vm.insureds || !vm.insureds.length) throw new Error('No insureds loaded');
    if (!vm.brokers || !vm.brokers.length) throw new Error('No brokers loaded');
    // Directly set form fields in the AngularJS model
    vm.draft.insuredId = vm.insureds[0].id;
    vm.draft.brokerId = vm.brokers[0].id;
    vm.draft.businessArea = 'LIAB';
    vm.draft.lineOfBusiness = 'Liability';
    if (!vm.draft.requestedEffectiveDate) {
      vm.draft.requestedEffectiveDate = new Date();
      vm.onInception();
    }
    if (!vm.draft.expiryDate) {
      const exp = new Date();
      exp.setFullYear(exp.getFullYear() + 1);
      vm.draft.expiryDate = exp;
    }
    scope.$apply(); // Trigger AngularJS digest cycle
  });
}
// Usage: from tests, e.g., in pipeline-and-risk.spec.js
const { test, expect, fillNewRiskViaAngular } = require('../fixtures');
test('...', async ({ page }) => {
  await fillNewRiskViaAngular(page);
  // Form is now pre-filled, ready to submit or interact further
});
```

**`makeTempUploadFile(ext, contents)`**: Factory for test file uploads
```javascript
function makeTempUploadFile(ext, contents) {
  const filePath = path.join(os.tmpdir(), `apex-e2e-${Date.now()}.${ext}`);
  fs.writeFileSync(filePath, contents);
  return filePath;
}
// Usage: when testing document upload
const filePath = makeTempUploadFile('pdf', 'test content');
await page.locator('input[type="file"]').setInputFiles(filePath);
```

**Exports (from fixtures.js):**
```javascript
module.exports = {
  test,          // Extended test object with fixtures
  expect,        // Playwright's expect assertion library
  USERS,         // User credentials object
  API,           // API base URL
  fillNewRiskViaAngular,  // Helper function
  makeTempUploadFile      // Helper function
};
```

---

## Coverage

### Code Coverage Analysis

**Backend Coverage:**
- **Tool:** Coverlet.Collector 6.0.4 (via `dotnet test`)
- **Reports:** Generated in `obj/Debug/net10.0/coverage.json` after running tests
- **Threshold:** No enforced minimum configured; check with team standards

**No .runsettings file detected** — coverage defaults apply (all assemblies, no exclusions)

### Frontend Coverage

**Status:** No code coverage analysis configured for E2E tests. Playwright covers user flows but doesn't report code coverage for Angular code.

**Recommendation:** If code coverage becomes a requirement, add a coverage tool (e.g., Istanbul/nyc for TypeScript) to the Angular 8 build.

---

## Test Types

### Unit Tests (xUnit)

**Current state:** 2 "smoke test" files with 9 total test methods across 18 service modules.

**Files:**
- `tests/ApexInsurance.Api.Tests/UwStructureSmokeTests.cs` — 4 tests
  - Verifies API assembly exposes required controllers
  - Checks that service contracts (interfaces) are present
  - Validates ViewModels can be instantiated
  - Confirms OpenBox gateway implements contract

- `tests/ApexInsurance.Services.Tests/SecurityAndSharedSmokeTests.cs` — 5 tests
  - DemoTokenService issues and validates tokens
  - DemoTokenService rejects invalid input
  - Guard.NotNull throws on null
  - Guard.NotBlank throws on whitespace
  - (Implicit): shared utility smoke test

**Note:** These are **smoke tests only** — they verify structure/dependencies exist, not business logic. No unit tests for individual service methods (CreateUser, GetUsers, etc.) exist yet.

**Test method example:**
```csharp
[Fact]
public void DemoTokenService_IssuesAndValidatesToken()
{
    var svc = new DemoTokenService();
    var user = new User { ... };
    var token = svc.IssueToken(user);
    Assert.False(string.IsNullOrWhiteSpace(token));
    Assert.True(svc.IsValid(token));
    var payload = svc.DecodeToken(token);
    Assert.NotNull(payload);
    Assert.Equal(42, payload.UserId);
}
```

### Integration Tests

**Status:** None currently present.

**Recommendation for future:** If adding integration tests:
- Create `tests/ApexInsurance.Integration.Tests/` folder
- Use TestServer or WebApplicationFactory for in-memory API testing
- Mock or use test database (e.g., LocalDB)

### End-to-End Tests (Playwright)

**Current state:** 10 spec files with ~50+ test cases covering major user workflows.

**Coverage by module:**
1. **Authentication** (auth.spec.js) — 7 tests
   - Valid login as different roles (uw1, admin)
   - Invalid password handling
   - Unauthenticated redirects
   - Demo role picker
   - Logout flow
   - Role-based nav visibility

2. **Navigation** (nav.spec.js) — Multiple tests
   - Cross-module navigation (Pipeline, Underwriter File, Documents, etc.)
   - Primary nav visibility
   - Breadcrumb trails

3. **Pipeline Workbench** (pipeline-and-risk.spec.js) — Largest spec
   - Bucket switching (upcoming, pipeline stages)
   - Column filtering and search
   - New risk submission workflow
   - Risk file data entry and persistence

4. **Underwriter File** (uw-file.spec.js)
   - File creation workflow
   - Data entry and validation
   - Document attachment

5. **Documents** (documents.spec.js)
   - Upload workflows
   - File retrieval
   - Attachment management

6. **Management Information** (mi-policies-claims.spec.js)
   - Policies list
   - Claims list
   - MI dashboards

7. **Search** (search.spec.js)
   - Cross-module search
   - Result navigation

8. **Tasks** (tasks.spec.js)
   - Task list views
   - Task actions

9. **OpenBox Support** (openbox-support.spec.js)
   - OpenBox portal workflows
   - Support request handling

10. **Connectivity** (connect.spec.js)
    - API availability checks
    - Base URL validation

**Test naming convention:**
```
TC-<MODULE>-<NUMBER> <description> [@tag]
```
Example: `TC-AUTH-01 valid login as uw1 @smoke`

**Tags:** `@smoke` marks tests to run in smoke test suite (`npm run test:smoke`)

---

## Common Patterns

### xUnit Test Pattern

1. **Arrange**: Set up test data/mocks
2. **Act**: Call the method under test
3. **Assert**: Verify the result

```csharp
[Fact]
public void Scenario_Behavior_ExpectedOutcome()
{
    // Arrange
    var service = new AdminService(mockUnitOfWork, mockAuditService);
    var request = new CreateUserRequest { Username = "newuser", ... };
    
    // Act
    var result = service.CreateUser(request);
    
    // Assert
    Assert.NotNull(result);
    Assert.Equal("newuser", result.Username);
}
```

**Exception testing:**
```csharp
[Fact]
public void CreateUser_WithNullRequest_ThrowsArgumentNullException()
{
    var service = new AdminService(unitOfWork, auditService);
    Assert.Throws<ArgumentNullException>(() => service.CreateUser(null));
}
```

### Playwright E2E Pattern

1. **Setup**: Use fixture to authenticate (login, clearSession, etc.)
2. **Navigate**: Go to the page under test
3. **Interact**: Fill forms, click buttons, perform actions
4. **Assert**: Verify UI state, navigation, content

```javascript
test('TC-PIPE-01 upcoming loads with grid @smoke', async ({ page, login }) => {
  // Setup: authenticate
  await login();
  
  // Navigate
  await page.goto('/#!/pipeline/upcoming');
  
  // Assert: page loaded
  await expect(page.getByRole('heading', { name: /Pipeline/i })).toBeVisible();
  await expect(page.locator('.apex-pipeline-rail')).toBeVisible();
  await expect(page.locator('.ag-root, .apex-pipe-grid, .apex-pipeline-main').first()).toBeVisible();
});
```

**Waiting for async UI:**
```javascript
test('TC-PIPE-02 bucket switch refreshes title @smoke', async ({ page, login }) => {
  await login();
  await page.goto('/#!/pipeline/upcoming');
  
  // Interact
  const railItem = page.locator('.apex-pipeline-rail__item')
    .filter({ hasNotText: /Upcoming/i })
    .first();
  const label = ((await railItem.locator('span').first().textContent()) || '').trim();
  await railItem.click();
  
  // Wait for async update
  await expect(page.locator('.apex-page-header h1')).toContainText(/Pipeline/i);
  if (label) {
    await expect(page.locator('.apex-page-header h1'))
      .toContainText(new RegExp(label.split(/\s+/)[0], 'i'));
  }
});
```

**Error state testing:**
```javascript
test('TC-AUTH-02 invalid password stays on login @smoke', async ({ page }) => {
  await page.goto('/#!/login');
  await page.locator('#username').fill('uw1');
  await page.locator('#password').fill('WrongPassword!');
  await page.getByRole('button', { name: /sign in/i }).click();
  
  // Expect error message and no chrome (still on login)
  await expect(page.locator('.apex-alert--danger')).toBeVisible({ timeout: 10_000 });
  await expect(page.locator('.apex-chrome')).toHaveCount(0);
});
```

### Async Testing

**xUnit async tests:**
```csharp
[Fact]
public async Task GetUsers_ReturnsUserDtos()
{
    var service = new AdminService(...);
    var users = await service.GetUsersAsync();
    Assert.NotEmpty(users);
}
```

**Playwright async/await (all tests are async):**
```javascript
test('...', async ({ page, login }) => {
  await login();                    // Await fixture
  await page.goto('/#!/pipeline');  // Await navigation
  await expect(...).toBeVisible();  // Await assertion
});
```

### Error and Exception Testing

**xUnit:**
```csharp
[Fact]
public void Guard_NotNull_ThrowsOnNull()
{
    Assert.Throws<ArgumentNullException>(() => Guard.NotNull<object>(null!, "x"));
}

[Fact]
public void Guard_NotBlank_ThrowsOnWhitespace()
{
    Assert.Throws<ArgumentException>(() => Guard.NotBlank("  ", "name"));
}
```

**Playwright:**
```javascript
test('TC-AUTH-02 invalid password stays on login @smoke', async ({ page }) => {
  // Attempt invalid action
  await page.locator('#password').fill('WrongPassword!');
  await page.getByRole('button', { name: /sign in/i }).click();
  
  // Verify error message appears
  await expect(page.locator('.apex-alert--danger')).toBeVisible({ timeout: 10_000 });
});
```

---

## Running Tests

### Backend Tests (xUnit)

```bash
# Run all backend tests
dotnet test

# Run specific test class
dotnet test --filter ClassName=UwStructureSmokeTests

# Run with verbose output
dotnet test -v detailed

# Run with code coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

### E2E Tests (Playwright)

```bash
cd tests/e2e

# Run all E2E tests
npm test

# Run smoke tests only
npm run test:smoke

# Run with UI (interactive mode)
npm run test:ui

# Run single spec
npx playwright test specs/auth.spec.js

# Run with debug
npx playwright test --debug

# Generate HTML report
npm run report
```

### Continuous Integration

**Recommended CI steps:**
```bash
# Backend
dotnet test tests/ApexInsurance.Api.Tests/
dotnet test tests/ApexInsurance.Services.Tests/

# E2E (requires running app)
npm run build --prefix web/apex-ng8
npm start &  # Start the app
sleep 5
npm test --prefix tests/e2e
```

---

## Summary Table

| Aspect | Backend (xUnit) | E2E (Playwright) |
|--------|---|---|
| **Framework** | xUnit 2.9.3 | @playwright/test ^1.49.1 |
| **Language** | C# (net10.0) | JavaScript (Node.js) |
| **Test file location** | tests/ApexInsurance.*.Tests/ | tests/e2e/specs/ |
| **File count** | 2 files | 10 files |
| **Test count** | 9 (smoke tests) | ~50+ (functional tests) |
| **Attributes/Markers** | [Fact], [Theory] | @tag (e.g., @smoke) |
| **Async support** | async Task | async / await |
| **Mocking** | None (smoke tests only) | Fixtures (login, apiURL, etc.) |
| **Assertions** | Assert.* methods | expect(*).toBe*() |
| **Scope** | Unit (structure/dependencies) | End-to-end (user workflows) |
| **Coverage tool** | Coverlet.Collector | None configured |
| **CI ready** | Yes | Yes (requires running app) |

---

## Gaps and Recommendations

### Current Gaps

1. **Unit test coverage:** Only 2 smoke test files for 18 service modules. No business logic tests.
2. **Integration tests:** None present. No database/EF Core interaction tests.
3. **Component tests (Angular 8):** No Jasmine/Karma tests for individual components.
4. **E2E coverage:** Good core flow coverage (@smoke tests), but edge cases untested.

### Recommended Next Steps

1. **Add unit tests** for AdminService, AuthService, and other core services (using Moq for mocking)
2. **Add integration tests** for data layer (EF Core queries, migrations)
3. **Add Angular unit tests** for complex components and services (Jasmine/Karma)
4. **Increase E2E coverage** for error paths, role-based access control, and data validation
5. **Enable code coverage reporting** in CI/CD pipeline with minimum threshold (e.g., 60%)

---

*Testing analysis: 2026-08-11*
*Last verified against real files:*
- `tests/ApexInsurance.Api.Tests/UwStructureSmokeTests.cs`
- `tests/ApexInsurance.Services.Tests/SecurityAndSharedSmokeTests.cs`
- `tests/e2e/fixtures.js`
- `tests/e2e/playwright.config.js`
- `tests/e2e/specs/auth.spec.js`
- `tests/e2e/specs/pipeline-and-risk.spec.js`
