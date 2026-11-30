const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const assets = path.resolve(__dirname, '../../WebApps/LandscapeStudio.Web/wwwroot');
const fixture = fs.readFileSync(path.join(__dirname, 'fixture.html'), 'utf8');
test.beforeEach(async ({ page }) => {
    await page.route('http://studio.test/**', async route => {
        const pathname = new URL(route.request().url()).pathname;
        const map = {'/site.css': ['css/site.css','text/css'], '/adaptive.css': ['css/adaptive.css','text/css'], '/adaptive.js': ['js/adaptive.js','application/javascript']};
        if (map[pathname]) {
            const [file, type] = map[pathname];
            return route.fulfill({ contentType:type, body:fs.readFileSync(path.join(assets,file),'utf8') });
        }
        if (pathname === '/edit') return route.fulfill({body:route.request().postData() || ''});
        return route.fulfill({contentType:'text/html',body:fixture});
    });
    await page.goto('http://studio.test/');
    await expect(page.locator('html')).toHaveAttribute('data-ui-ready','true');
});
test('desktop, phone, tablet and TV resize without page overflow or lost records', async ({page}) => {
    for (const [width,height] of [[1920,1080],[1280,800],[768,1024],[390,844],[2560,1440]]) {
        await page.setViewportSize({width,height});
        await expect(page.locator('table tbody')).toHaveCount(2);
        await expect(page.locator('table tbody').first().locator('.record-actions-row')).toHaveCount(1);
        await expect(page.locator('table tbody').first().locator('td[data-label="Description"]')).toContainText('must wrap');
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth + 2)).toBe(true);
        if(width <= 780) await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
        else await expect(page.locator('table')).toHaveAttribute('data-presentation','table');
    }
    await page.locator('#screen-mode').selectOption('tv');
    await expect(page.locator('html')).toHaveAttribute('data-screen','tv');
    await expect(page.locator('.tv-launcher')).toBeVisible();
    await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
    await page.reload();
    await expect(page.locator('#screen-mode')).toHaveValue('tv');
    await page.locator('#screen-mode').selectOption('normal');
    await expect(page.locator('.tv-launcher')).toBeHidden();
});
test('record forms survive responsive grouping and preserve their token and record ID', async ({page}) => {
    await page.setViewportSize({width:390,height:844});
    await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
    const form = page.locator('table tbody').first().locator('form');
    await expect(form.locator('input[name=id]')).toHaveValue('gardener');
    await expect(form.locator('input[name=__RequestVerificationToken]')).toHaveValue('fixture-token');
    const request = page.waitForRequest(r => r.url().endsWith('/edit') && r.method() === 'POST');
    await form.getByRole('button',{name:'Edit'}).click();
    expect((await request).postData()).toContain('id=gardener');
});
test('TV arrow focus and mobile navigation drawer isolate underlying data', async ({page}) => {
    await page.setViewportSize({width:1920,height:1080});
    await page.locator('#screen-mode').selectOption('tv');
    await page.locator('#tile1').focus();
    await page.keyboard.press('ArrowRight');
    await expect(page.locator('#tile2')).toBeFocused();
    const nav = page.locator('.navigation-toggle');
    await nav.click();
    await expect(nav).toHaveAttribute('aria-expanded','true');
    await expect(page.locator('.page-content')).toHaveAttribute('inert','');
    await page.keyboard.press('Escape');
    await expect(nav).toHaveAttribute('aria-expanded','false');
    await expect(nav).toBeFocused();
    await page.locator('#screen-mode').selectOption('normal');
    await page.setViewportSize({width:390,height:844});
    await nav.click();
    await expect(nav).toHaveAttribute('aria-expanded','true');
    await page.locator('.navigation-scrim').click({position:{x:375,y:30}});
    await expect(nav).toHaveAttribute('aria-expanded','false');
    await expect(page.locator('.page-content')).not.toHaveAttribute('inert','');
});
test('button palettes resolve in both themes and reduced motion disables animations',async ({page})=>{
    const edit = page.getByRole('button',{name:'Edit'});
    const light = await edit.evaluate(el=>getComputedStyle(el).backgroundColor);
    await page.evaluate(()=>document.documentElement.dataset.themeResolved='dark');
    const dark = await edit.evaluate(el=>getComputedStyle(el).backgroundColor);
    expect(dark).not.toEqual(light);
    const danger=page.getByRole('button',{name:'Archive'});
    expect(await danger.evaluate(el=>getComputedStyle(el).color)).not.toEqual(await edit.evaluate(el=>getComputedStyle(el).color));
    await page.emulateMedia({reducedMotion:'reduce'});
    await expect(page.locator('.page-content')).toHaveCSS('animation-name','none');
});