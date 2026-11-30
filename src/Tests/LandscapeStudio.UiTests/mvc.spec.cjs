const { test, expect } = require('@playwright/test');
const base = process.env.STUDIO_BASE_URL;
const user = process.env.STUDIO_TEST_USER;
const password = process.env.STUDIO_TEST_PASSWORD;

test('real MVC login, mobile records and antiforgery-protected create/edit', async ({page}) => {
    test.skip(!base || !user || !password, 'Requires an isolated, seeded Landscape Studio stack and test credentials.');
    test.setTimeout(120000);
    const url = path => new URL(path, base).href;
    await page.goto(url('/Auth/Login'));
    await page.locator('#UserName').fill(user);
    await page.locator('#Password').fill(password);
    await page.locator('form.form-stack button[type=submit]').click();
    await expect(page.locator('#screen-mode')).toBeVisible({timeout:30000});

    await page.goto(url('/Operations/Index?resource=positions'));
    await expect(page.locator('.page-content')).toHaveAttribute('data-page','Operations');
    await page.locator('#screen-mode').selectOption('normal');
    await page.setViewportSize({width:390,height:844});

    // Use real MVC-generated form, cookie, route and request validation.
    await page.goto(url('/Operations/Create?resource=positions'));
    const code = 'UIREG-' + Date.now().toString(36).toUpperCase();
    const title = 'UI regression ' + code;
    const form = page.locator('form.form-workspace');
    await expect(form.locator('input[name=__RequestVerificationToken]').first()).not.toHaveValue('');
    const action = await form.evaluate(el => el.action);
    const rejected = await page.request.post(action, {
        form: { Resource: 'positions', Code: code, Name: title, PositionRank: '50', Description: 'Missing token' },
        maxRedirects: 0
    });
    expect(rejected.status()).toBe(400);
    await form.locator('#Code').fill(code);
    await form.locator('#Name').fill(title);
    await form.locator('#PositionRank').fill('50');
    await form.locator('#Description').fill('A long description for the adaptive card layout. '.repeat(5));
    const submitted = page.waitForRequest(req => req.method()==='POST' && req.url()===action);
    await form.locator('button[type=submit]').click();
    const posted = new URLSearchParams((await submitted).postData());
    expect(posted.get('Code')).toBe(code);
    expect(posted.get('__RequestVerificationToken')).toBeTruthy();

    const record = page.locator('table tbody').filter({has:page.getByText(code,{exact:true})});
    await expect(record).toHaveCount(1,{timeout:30000});
    await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
    await expect(record.locator('.record-actions-row')).toBeVisible();
    await expect.poll(() => page.locator('.table-wrap').evaluate(el=>el.scrollWidth <= el.clientWidth + 2)).toBe(true);
    await record.locator('.record-actions-row a').click();
    const edit = page.locator('form.form-workspace');
    await expect(edit.locator('#Code')).toHaveValue(code);
    await expect(edit.locator('input[name=__RequestVerificationToken]').first()).not.toHaveValue('');
    const updated = title + ' updated';
    await edit.locator('#Name').fill(updated);
    await edit.locator('button[type=submit]').click();
    await expect(page.locator('table tbody').filter({has:page.getByText(code,{exact:true})})).toContainText(updated,{timeout:30000});
    await page.locator('#screen-mode').selectOption('tv');
    await expect(page.locator('html')).toHaveAttribute('data-screen','tv');
    await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
    await page.goto(url('/'));
    await expect(page.locator('.tv-launcher')).toBeVisible();
    await expect(page.locator('#screen-mode')).toHaveValue('tv');
});
