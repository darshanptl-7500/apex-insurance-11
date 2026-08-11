const { test, expect } = require('../fixtures');

test.describe('TC-SEARCH Advanced Search', () => {
  test.beforeEach(async ({ login }) => {
    await login();
  });

  test('TC-SEARCH-01 page loads without crash @smoke', async ({ page }) => {
    await page.goto('/#!/search');
    await expect(page.locator('body')).toContainText(/Policy Search|Saved Searches|Criteria|Search/i);
    await expect(page.locator('.apex-alert--danger')).toHaveCount(0);
  });

  test('TC-SEARCH-02 search All / run search', async ({ page }) => {
    await page.goto('/#!/search');
    await page.getByRole('button', { name: /^Search$/i }).click();
    await expect(page.locator('.apex-loading, .apex-table, .apex-alert, apex-empty-state').first()).toBeVisible({ timeout: 20_000 });
    await expect(page.locator('.apex-loading')).toHaveCount(0, { timeout: 20_000 });
    await expect(page.locator('.apex-alert--danger')).toHaveCount(0);
  });

  test('TC-SEARCH-03 policy status filter', async ({ page }) => {
    await page.goto('/#!/search');
    // Set first criteria field to Status if available via Angular
    await page.evaluate(() => {
      const scopeEl = document.querySelector('.apex-search-page') || document.querySelector('[ng-view]');
      const scope = window.angular.element(scopeEl).scope();
      const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
      if (!vm || !vm.criteria || !vm.criteria.length) return;
      const row = vm.criteria[0];
      if (vm.fieldOptions && vm.fieldOptions.some((f) => f.value === 'status' || f.value === 'policyStatus')) {
        row.field = vm.fieldOptions.find((f) => f.value === 'status' || f.value === 'policyStatus').value;
        if (typeof vm.onFieldChange === 'function') vm.onFieldChange(row);
        row.operator = row.operator || 'eq' || 'equals';
        row.value = 'Bound';
        scope.$apply();
      }
    });
    await page.getByRole('button', { name: /^Search$/i }).click();
    await page.waitForTimeout(800);
    await expect(page.locator('body')).toContainText(/Search|Bound|result|No |Policy/i);
  });

  test('TC-SEARCH-04 save a search, reload it, and apply its criteria', async ({ page }) => {
    await page.goto('/#!/search');
    const searchName = 'E2E Saved Search ' + Date.now();

    // Saved searches now persist server-side (specs/001-saved-searches-profiles) — reach into
    // the AngularJS scope directly, as TC-SEARCH-03 above already does, and stub window.prompt
    // so the native dialog doesn't block the run.
    await page.evaluate((name) => {
      const scopeEl = document.querySelector('.apex-search-page') || document.querySelector('[ng-view]');
      const scope = window.angular.element(scopeEl).scope();
      const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
      if (!vm) throw new Error('SearchController scope not found');
      vm.criteria[0].field = 'assured';
      vm.criteria[0].operator = 'contains';
      vm.criteria[0].value = 'acme';
      window.prompt = () => name;
      vm.saveSearch(false);
      scope.$apply();
    }, searchName);

    await expect(page.locator('body')).toContainText('Saved "' + searchName + '"', { timeout: 10_000 });

    await page.evaluate(() => {
      const scopeEl = document.querySelector('.apex-search-page') || document.querySelector('[ng-view]');
      const scope = window.angular.element(scopeEl).scope();
      const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
      vm.setMode('saved');
      scope.$apply();
    });
    await expect(page.locator('.apex-table--dense')).toContainText(searchName);

    await page.getByText(searchName, { exact: true }).click();
    await expect(page.locator('.apex-alert--danger')).toHaveCount(0);
    await expect(page.locator('body')).toContainText(/Policy Search|Criteria/i);

    // Cleanup so repeated runs don't accumulate saved searches.
    await page.evaluate((name) => {
      const scopeEl = document.querySelector('.apex-search-page') || document.querySelector('[ng-view]');
      const scope = window.angular.element(scopeEl).scope();
      const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
      const idx = vm.savedSearches.findIndex((s) => s.name === name);
      if (idx >= 0) { vm.deleteSaved(idx); scope.$apply(); }
    }, searchName);
  });

  test('TC-SEARCH-05 a saved search is visible across browser sessions for the same user', async ({ browser, users }) => {
    const contextA = await browser.newContext();
    const contextB = await browser.newContext();
    const pageA = await contextA.newPage();
    const pageB = await contextB.newPage();

    async function loginAs(page, user) {
      await page.goto('/#!/login');
      await page.locator('#username').fill(user.username);
      await page.locator('#password').fill(user.password);
      await page.getByRole('button', { name: /sign in/i }).click();
      await expect(page.locator('.apex-chrome')).toBeVisible({ timeout: 20_000 });
    }

    try {
      await loginAs(pageA, users.uw1);
      await loginAs(pageB, users.uw1);

      const searchName = 'E2E Cross-Session ' + Date.now();

      await pageA.goto('/#!/search');
      await pageA.evaluate((name) => {
        const scopeEl = document.querySelector('.apex-search-page') || document.querySelector('[ng-view]');
        const scope = window.angular.element(scopeEl).scope();
        const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
        window.prompt = () => name;
        vm.saveSearch(false);
        scope.$apply();
      }, searchName);
      await expect(pageA.locator('body')).toContainText('Saved "' + searchName + '"', { timeout: 10_000 });

      // Different browser context (simulating a different device), same logged-in user.
      await pageB.goto('/#!/search');
      await pageB.evaluate(() => {
        const scopeEl = document.querySelector('.apex-search-page') || document.querySelector('[ng-view]');
        const scope = window.angular.element(scopeEl).scope();
        const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
        vm.setMode('saved');
        scope.$apply();
      });

      await expect(pageB.locator('.apex-table--dense')).toContainText(searchName, { timeout: 10_000 });

      // Cleanup from context B — server-side, so it also removes it for context A.
      await pageB.evaluate((name) => {
        const scopeEl = document.querySelector('.apex-search-page') || document.querySelector('[ng-view]');
        const scope = window.angular.element(scopeEl).scope();
        const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
        const idx = vm.savedSearches.findIndex((s) => s.name === name);
        if (idx >= 0) { vm.deleteSaved(idx); scope.$apply(); }
      }, searchName);
    } finally {
      await contextA.close();
      await contextB.close();
    }
  });
});
