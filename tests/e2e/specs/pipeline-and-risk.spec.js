const { test, expect, fillNewRiskViaAngular } = require('../fixtures');

// JIRA-0002 (specs/003-persist-pipeline-filter-profiles) — legacy client-only storage key,
// kept here only so tests can seed/assert against it during the migration window.
const PIPELINE_PROFILE_LEGACY_KEY = 'apex_pipeline_profile';

// Reads the PipelineController's `vm` straight off the AngularJS scope so assertions can
// check filters/columnVisibility/pageSize precisely without depending on every column's
// DOM rendering (mirrors the existing scope-reach-in pattern already used by
// TC-RISK-02/04 below for SubmissionCreateController).
async function getPipelineVm(page) {
  return page.evaluate(() => {
    var el = document.querySelector('.apex-pipe-toolbar');
    var scope = window.angular.element(el).scope();
    var vm = scope.vm || scope.$parent.vm;
    return {
      filters: angular.copy(vm.filters),
      columnVisibility: angular.copy(vm.columnVisibility),
      pageSize: vm.pageSize
    };
  });
}

// AG Grid's pagination page-size control is a custom picker, not a plain <select>, so it's
// set directly on the controller (same rationale as above) rather than driven through a
// brittle AG Grid-internal UI interaction.
async function setPipelinePageSize(page, size) {
  await page.evaluate(function (n) {
    var el = document.querySelector('.apex-pipe-toolbar');
    var scope = window.angular.element(el).scope();
    var vm = scope.vm || scope.$parent.vm;
    vm.pageSize = n;
    scope.$apply();
  }, size);
}

async function apiListPipelineProfiles(request, apiURL, token) {
  const res = await request.get(`${apiURL}/api/saved-views`, {
    params: { viewType: 'PipelineProfile' },
    headers: { Authorization: `Bearer ${token}` }
  });
  if (!res.ok()) { return []; }
  return res.json();
}

// Ensures each JIRA-0002 test starts from a clean slate server-side (no leftover
// PipelineProfile row for the test user from a previous test in this file), since all
// tests in this suite run against the same real backend/user with workers:1.
async function resetServerPipelineProfile(request, apiURL, token) {
  const list = await apiListPipelineProfiles(request, apiURL, token);
  for (const item of list) {
    await request.delete(`${apiURL}/api/saved-views/${item.id}`, {
      headers: { Authorization: `Bearer ${token}` }
    });
  }
}

test.describe('TC-PIPE Pipeline', () => {
  test.beforeEach(async ({ login }) => {
    await login();
  });

  test('TC-PIPE-01 upcoming loads with grid @smoke', async ({ page }) => {
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.getByRole('heading', { name: /Pipeline/i })).toBeVisible();
    await expect(page.locator('.apex-pipeline-rail')).toBeVisible();
    await expect(page.locator('.ag-root, .apex-pipe-grid, .apex-pipeline-main').first()).toBeVisible();
  });

  test('TC-PIPE-02 bucket switch refreshes title @smoke', async ({ page }) => {
    await page.goto('/#!/pipeline/upcoming');
    const railItem = page.locator('.apex-pipeline-rail__item').filter({ hasNotText: /Upcoming/i }).first();
    const label = ((await railItem.locator('span').first().textContent()) || '').trim();
    await railItem.click();
    await expect(page.locator('.apex-page-header h1')).toContainText(/Pipeline/i);
    if (label) {
      await expect(page.locator('.apex-page-header h1')).toContainText(new RegExp(label.split(/\s+/)[0], 'i'));
    }
  });

  test('TC-PIPE-03 toolbar / column filters apply', async ({ page }) => {
    await page.goto('/#!/pipeline/upcoming');
    const search = page.locator('#pipe-search');
    if (await search.count()) {
      await search.fill('Acme');
      await page.keyboard.press('Enter');
      await page.waitForTimeout(500);
      await expect(page.locator('.apex-pipeline-main')).toBeVisible();
      await search.fill('');
      await page.keyboard.press('Enter');
    }
    const clear = page.getByRole('button', { name: /Clear col filters/i });
    if (await clear.count()) {
      await clear.click();
    }
    // AG Grid floating filter if present
    const floating = page.locator('.ag-floating-filter-input input, .ag-input-field-input').first();
    if (await floating.count()) {
      await floating.fill('a');
      await page.waitForTimeout(400);
      await floating.fill('');
    }
    await expect(page.locator('.apex-alert--danger')).toHaveCount(0);
  });

  test('TC-PIPE-04 paging controls when present', async ({ page }) => {
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();
    const pager = page.locator('.ag-paging-panel, .apex-pager');
    const rowSummary = page.getByText(/\d+\s+row/i);
    await expect(pager.or(rowSummary).first()).toBeVisible({ timeout: 10_000 });
    const next = page.locator('.ag-paging-button').filter({ has: page.locator('.ag-icon-next') }).first();
    if (await next.count()) {
      const disabled = await next.getAttribute('aria-disabled');
      if (disabled !== 'true') {
        await next.click();
        await page.waitForTimeout(400);
      }
    }
  });

  test('TC-PIPE-05 open UW File from row', async ({ page }) => {
    await page.goto('/#!/pipeline/upcoming');
    await page.waitForTimeout(800);
    const link = page.locator('a[href*="case-hub"], a[href*="/ng8/case-hub"]').first();
    if (await link.count()) {
      await link.click();
      await expect(page).toHaveURL(/case-hub/i);
      return;
    }
    // Fallback navigate to seeded file
    await page.goto('/ng8/case-hub/1');
    await expect(page.locator('.uw-layout, .uw-header, text=/not found/i').first()).toBeVisible({ timeout: 20_000 });
  });

  test('TC-PIPE-06 export excel triggers download or handler', async ({ page }) => {
    await page.goto('/#!/pipeline/upcoming');
    const downloadPromise = page.waitForEvent('download', { timeout: 5000 }).catch(() => null);
    await page.locator('.apex-pipeline-rail__link', { hasText: /Export to Excel/i }).click();
    const download = await downloadPromise;
    if (download) {
      expect(download.suggestedFilename().length).toBeGreaterThan(0);
    } else {
      // CSV may open in-page or alert — ensure no crash
      await expect(page.locator('.apex-pipeline-main')).toBeVisible();
    }
  });
});

// JIRA-0002 (specs/003-persist-pipeline-filter-profiles, Phase 1 — TDD red).
// These tests encode the target (server-side) behavior for the Pipeline "Save Profile"
// feature and are expected to FAIL against the current localStorage-only implementation
// in web/apex-shell/app/controllers/pipeline.controller.js (PROFILE_KEY /
// $window.localStorage). They will start passing once that controller is rewired to
// ApiService.savedViews (Phase 2 of the plan) — see search.controller.js's
// refreshSavedSearches()/persistNewSearch()/loadSaved() for the reference pattern.
//
// No shared beforeEach here (unlike the TC-PIPE Pipeline block above): each test needs to
// log in via API first (to clean up any leftover server-side PipelineProfile row from a
// previous test) before logging in via the UI, and TC-PIPE-07/11 need to log in a second
// time mid-test to simulate a fresh browser/device.
test.describe('TC-PIPE Pipeline Filter Profile persistence (JIRA-0002)', () => {

  test('TC-PIPE-07 saved profile survives cleared localStorage + re-login, proving it is read from the server', async ({ page, login, apiLogin, apiURL, request }) => {
    const token = await apiLogin();
    await resetServerPipelineProfile(request, apiURL, token);

    await login();
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();

    // Change a filter
    await page.locator('#pipe-area').selectOption('LIAB');

    // Change a column-visibility toggle
    await page.getByRole('button', { name: /Grid Display/i }).click();
    const referenceToggle = page.locator('.apex-pipe-chip', { hasText: 'Reference' }).locator('input[type="checkbox"]');
    await expect(referenceToggle).toBeChecked();
    await referenceToggle.uncheck();

    // Change page size too (default is already 25 — changing it makes "page size restored"
    // an assertion that actually proves something).
    await setPipelinePageSize(page, 50);

    await page.getByRole('button', { name: /Save Profile/i }).click();
    await expect(page.locator('.apex-alert--info')).toBeVisible();

    // Simulate opening Pipeline on a different browser/device as the same logged-in user:
    // wipe ALL client-side storage (this also clears the legacy apex_pipeline_profile key
    // and the auth token, so a real re-login is required — same as a genuinely new device)
    // then log back in and reload Pipeline.
    await page.evaluate(() => localStorage.clear());
    await login();
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();

    await expect(page.locator('#pipe-area')).toHaveValue('LIAB');

    await page.getByRole('button', { name: /Grid Display/i }).click();
    await expect(page.locator('.apex-pipe-chip', { hasText: 'Reference' }).locator('input[type="checkbox"]')).not.toBeChecked();

    const vmState = await getPipelineVm(page);
    expect(vmState.pageSize).toBe(50);

    // Never written this run, and localStorage was fully cleared above — confirms the
    // restored values above did not come from the old local key.
    const legacyValue = await page.evaluate((key) => localStorage.getItem(key), PIPELINE_PROFILE_LEGACY_KEY);
    expect(legacyValue).toBeNull();
  });

  test('TC-PIPE-08 first run with no server profile and no legacy localStorage applies system defaults', async ({ page, login, apiLogin, apiURL, request }) => {
    const token = await apiLogin();
    await resetServerPipelineProfile(request, apiURL, token);

    await login();
    await page.evaluate((key) => localStorage.removeItem(key), PIPELINE_PROFILE_LEGACY_KEY);

    const consoleErrors = [];
    page.on('console', (msg) => { if (msg.type() === 'error') { consoleErrors.push(msg.text()); } });
    page.on('pageerror', (err) => consoleErrors.push(err.message));

    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();

    await expect(page.locator('#pipe-area')).toHaveValue('');
    const vmState = await getPipelineVm(page);
    expect(vmState.pageSize).toBe(25);
    expect(vmState.filters.businessArea).toBe('');
    expect(vmState.filters.expiringRenewalsOnly).toBe(false);
    expect(vmState.filters.showNonRenewable).toBe(false);
    expect(vmState.columnVisibility.reference).toBe(true);

    await expect(page.locator('.apex-alert--danger')).toHaveCount(0);
    expect(consoleErrors).toEqual([]);
  });

  test('TC-PIPE-09 saving twice updates the existing profile in place, does not duplicate', async ({ page, login, apiLogin, apiURL, request }) => {
    const token = await apiLogin();
    await resetServerPipelineProfile(request, apiURL, token);

    await login();
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();

    // First save
    await page.locator('#pipe-area').selectOption('PROP');
    await page.getByRole('button', { name: /Save Profile/i }).click();
    await expect(page.locator('.apex-alert--info')).toBeVisible();

    // Change filters again and save a second time
    await page.locator('#pipe-area').selectOption('CARGO');
    await page.getByRole('button', { name: /Save Profile/i }).click();
    await expect(page.locator('.apex-alert--info')).toBeVisible();

    // Reload — only the second save's values should be present
    await page.reload();
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();
    await expect(page.locator('#pipe-area')).toHaveValue('CARGO');

    // Proves update-in-place rather than a second create: exactly one row server-side
    const list = await apiListPipelineProfiles(request, apiURL, token);
    expect(list.length).toBe(1);
  });

  test('TC-PIPE-10 save confirmation no longer claims the profile is saved "locally"', async ({ page, login, apiLogin, apiURL, request }) => {
    const token = await apiLogin();
    await resetServerPipelineProfile(request, apiURL, token);

    await login();
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();

    await page.getByRole('button', { name: /Save Profile/i }).click();
    const banner = page.locator('.apex-alert--info');
    await expect(banner).toBeVisible();
    await expect(banner).not.toContainText(/locally/i);
  });

  // T1.5 (optional/lower priority per tasks.md) — one-time silent import of the legacy
  // localStorage blob into the server, per plan.md Architecture Decision 4 (mirrors
  // search.controller.js's maybeImportLegacySavedSearches(), minus the window.confirm
  // gate since there's only one anonymous profile, nothing to name-collide against).
  test('TC-PIPE-11 (optional) legacy localStorage profile is imported once to the server, then cleared', async ({ page, login, apiLogin, apiURL, request }) => {
    const token = await apiLogin();
    await resetServerPipelineProfile(request, apiURL, token);

    await login();
    const legacyProfile = {
      filters: {
        search: '', businessArea: 'UPSEN', expiringRenewalsOnly: true, showNonRenewable: true,
        dateFromDays: -30, dateToDays: 60
      },
      columnVisibility: {
        badges: true, area: true, account: true, reference: false, sc1: true, mop: true,
        description: true, nr: true, uw: true, inception: true, expiry: true, status: true,
        net100: true, netShare: true, broker: true, contact: true, exposure: true
      },
      pageSize: 100
    };
    await page.evaluate(({ key, profile }) => {
      localStorage.setItem(key, JSON.stringify(profile));
    }, { key: PIPELINE_PROFILE_LEGACY_KEY, profile: legacyProfile });

    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();

    // Legacy values applied on first load
    await expect(page.locator('#pipe-area')).toHaveValue('UPSEN');
    let vmState = await getPipelineVm(page);
    expect(vmState.pageSize).toBe(100);

    // Legacy key cleared after the one-time import
    const legacyAfterImport = await page.evaluate((key) => localStorage.getItem(key), PIPELINE_PROFILE_LEGACY_KEY);
    expect(legacyAfterImport).toBeNull();

    // Second reload with localStorage cleared entirely (+ re-login, since the auth token
    // lives there too) — still restored, proving the import actually landed server-side
    await page.evaluate(() => localStorage.clear());
    await login();
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();
    await expect(page.locator('#pipe-area')).toHaveValue('UPSEN');
    vmState = await getPipelineVm(page);
    expect(vmState.pageSize).toBe(100);

    const list = await apiListPipelineProfiles(request, apiURL, token);
    expect(list.length).toBe(1);
  });

  // Code review (pre-ship, JIRA-0002) — confirms the vm.error/vm.profileError split fix in
  // pipeline.controller.js's vm.saveProfile() failure handler. Before the fix, a failed
  // profile save wrote to vm.error, which pipeline.html also uses to gate the AG Grid /
  // empty-state ng-if — so a failed *save* would incorrectly blank an already-rendered grid.
  // Intercepts the POST to /api/saved-views (the create() path, since resetServerPipelineProfile
  // guarantees no existing profile) and forces a 500 to exercise vm.saveProfile()'s catch path.
  test('TC-PIPE-12 a failed profile save shows its own error banner and does not hide the grid', async ({ page, login, apiLogin, apiURL, request }) => {
    const token = await apiLogin();
    await resetServerPipelineProfile(request, apiURL, token);

    await login();
    await page.goto('/#!/pipeline/upcoming');
    await expect(page.locator('.apex-pipeline-main')).toBeVisible();
    const gridOrEmpty = page.locator('.ag-root, .apex-pipe-grid, .apex-empty-state').first();
    await expect(gridOrEmpty).toBeVisible();

    await page.route(`${apiURL}/api/saved-views`, (route) => {
      if (route.request().method() === 'POST') {
        return route.fulfill({ status: 500, contentType: 'application/json', body: JSON.stringify({ message: 'Simulated save failure' }) });
      }
      return route.continue();
    });

    await page.getByRole('button', { name: /Save Profile/i }).click();

    // New, dedicated error banner appears...
    await expect(page.locator('.apex-alert--danger')).toContainText(/could not save filter profile|simulated save failure/i);
    // ...the unrelated "saved" confirmation does not...
    await expect(page.locator('.apex-alert--info')).toHaveCount(0);
    // ...and critically, the grid (or empty-state) is still shown — a failed profile save
    // must not fall through to vm.error and hide pipeline data that already rendered fine.
    await expect(gridOrEmpty).toBeVisible();

    await page.unroute(`${apiURL}/api/saved-views`);
  });
});

test.describe('TC-RISK New Risk', () => {
  test('TC-RISK-01 create wireframe risk @smoke', async ({ page, login }) => {
    await login();
    await fillNewRiskViaAngular(page);
    await page.getByRole('button', { name: /^Submit$/i }).click();
    await expect(page.locator('.apex-alert--danger')).toHaveCount(0, { timeout: 15_000 });
    await expect(page).toHaveURL(/submissions\/\d+|pipeline|case-hub|openbox/i, { timeout: 15_000 });
  });

  test('TC-RISK-02 required fields block empty submit @smoke', async ({ page, login }) => {
    await login();
    await page.goto('/#!/submissions/new');
    await expect(page.locator('text=Loading brokers and insureds')).toHaveCount(0, { timeout: 20_000 });
    await page.evaluate(() => {
      const scopeEl = document.querySelector('form[ng-submit="vm.submit()"]') || document.querySelector('[ng-view]');
      const scope = window.angular.element(scopeEl).scope();
      const vm = scope && (scope.vm || (scope.$parent && scope.$parent.vm));
      if (!vm) throw new Error('vm not found');
      vm.draft.insuredId = null;
      vm.draft.brokerId = null;
      scope.$apply();
    });
    await page.getByRole('button', { name: /^Submit$/i }).click();
    await expect(page).toHaveURL(/submissions\/new/);
    await expect(page.locator('.apex-alert--danger').first()).toBeVisible();
  });

  test('TC-RISK-03 broker and insured dropdowns populated', async ({ page, login }) => {
    await login();
    await page.goto('/#!/submissions/new');
    await expect(page.locator('text=Loading brokers and insureds')).toHaveCount(0, { timeout: 20_000 });
    const insuredOpts = page.locator('select').filter({ has: page.locator('option', { hasText: /Select insured/i }) }).locator('option');
    const brokerOpts = page.locator('select').filter({ has: page.locator('option', { hasText: /Select broker/i }) }).locator('option');
    await expect(insuredOpts).not.toHaveCount(1);
    await expect(brokerOpts).not.toHaveCount(1);
  });

  test('TC-RISK-04 business area and LOB retained on draft', async ({ page, login }) => {
    await login();
    await fillNewRiskViaAngular(page);
    const draft = await page.evaluate(() => {
      const scopeEl = document.querySelector('form[ng-submit="vm.submit()"]');
      const scope = window.angular.element(scopeEl).scope();
      const vm = scope.vm || scope.$parent.vm;
      return {
        businessArea: vm.draft.businessArea,
        lineOfBusiness: vm.draft.lineOfBusiness,
        insuredId: vm.draft.insuredId,
        brokerId: vm.draft.brokerId
      };
    });
    expect(draft.businessArea).toBe('LIAB');
    expect(draft.lineOfBusiness).toBe('Liability');
    expect(draft.insuredId).toBeTruthy();
    expect(draft.brokerId).toBeTruthy();
  });
});
