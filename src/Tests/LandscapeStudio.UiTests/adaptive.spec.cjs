const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const assets = path.resolve(__dirname, '../../WebApps/LandscapeStudio.Web/wwwroot');
const fixture = fs.readFileSync(path.join(__dirname, 'fixture.html'), 'utf8');
test.beforeEach(async ({ page }) => {
    await page.route('http://studio.test/**', async route => {
        const pathname = new URL(route.request().url()).pathname;
        const map = {'/site.css': ['css/site.css','text/css'], '/adaptive.css': ['css/adaptive.css','text/css'], '/adaptive.js': ['js/adaptive.js','application/javascript'], '/page-loading.js': ['js/page-loading.js','application/javascript']};
        if (map[pathname]) {
            const [file, type] = map[pathname];
            return route.fulfill({ contentType:type, body:fs.readFileSync(path.join(assets,file),'utf8') });
        }
        if (pathname === '/edit') return route.fulfill({body:route.request().postData() || ''});
        return route.fulfill({contentType:'text/html; charset=utf-8',body:fixture});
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
        if(width <= 780) {
            await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
            await expect.poll(() => page.locator('.table-wrap').evaluate(el => el.scrollWidth <= el.clientWidth + 2)).toBe(true);
        } else await expect(page.locator('table')).toHaveAttribute('data-presentation','table');
        await expect(page.locator('table')).toContainText('Инженер-проектировщик');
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
    const posted = new URLSearchParams((await request).postData());
    expect(posted.get('id')).toBe('gardener');
    expect(posted.get('__RequestVerificationToken')).toBe('fixture-token');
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
    await expect(page.locator('.main-nav a.active')).toBeFocused();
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
    await expect.poll(() => edit.evaluate(el=>getComputedStyle(el).backgroundColor)).not.toEqual(light);
    const danger=page.getByRole('button',{name:'Archive'});
    expect(await danger.evaluate(el=>getComputedStyle(el).color)).not.toEqual(await edit.evaluate(el=>getComputedStyle(el).color));
    await page.emulateMedia({reducedMotion:'reduce'});
    await expect(page.locator('.page-content')).toHaveCSS('animation-name','none');
});
test('auto mode uses a large pointerless viewport', async ({page}) => {
    // Chromium does not expose a general pointer:none emulation. Override just
    // this media query before startup to test the auto-selection policy.
    await page.addInitScript(() => {
        const original = window.matchMedia.bind(window);
        window.matchMedia = query => query.includes('(pointer: none)')
            ? new Proxy(original(query), {get(target,key) {
                if (key === 'matches') return innerWidth >= 1600 && innerHeight >= 800;
                const value = Reflect.get(target,key,target);
                return typeof value === 'function' ? value.bind(target) : value;
            }})
            : original(query);
    });
    await page.setViewportSize({width:1920,height:1080});
    await page.reload();
    await expect(page.locator('#screen-mode')).toHaveValue('auto');
    await expect(page.locator('html')).toHaveAttribute('data-screen','tv');
    await page.setViewportSize({width:1280,height:800});
    await expect(page.locator('html')).toHaveAttribute('data-screen','normal');
});
test('blocked storage keeps selected mode and reports save failure', async ({page}) => {
    await page.evaluate(() => {
        Storage.prototype.setItem = () => { throw new DOMException('Storage blocked','SecurityError'); };
    });
    await page.locator('#screen-mode').selectOption('tv');
    await expect(page.locator('html')).toHaveAttribute('data-screen','tv');
    await expect(page.locator('#screen-mode-warning')).toBeVisible();
});

test('TV record titles and descriptions occupy the full card width', async ({page}) => {
    await page.setViewportSize({width:1920,height:1080});
    await page.locator('#screen-mode').selectOption('tv');
    const card = page.locator('table tbody').first();
    const title = card.locator('[data-label="Name"]');
    const description = card.locator('[data-label="Description"]');
    await expect(title).toHaveAttribute('data-card-span','full');
    await expect(description).toHaveAttribute('data-card-span','full');
    await expect.poll(async () => {
        const [c,d] = await Promise.all([card.boundingBox(),description.boundingBox()]);
        return d.width/c.width;
    }).toBeGreaterThan(.85);
    await expect(description).toHaveCSS('word-break','normal');
    await expect(description).toHaveCSS('overflow-wrap','break-word');
});

test('page entrance actually plays on full navigation in normal and TV modes', async ({page}) => {
    await page.emulateMedia({reducedMotion:'no-preference'});
    await page.addInitScript(() => {
        window.studioPageMotion = [];
        document.addEventListener('animationstart', event => {
            if (event.target.matches('.page-content')) window.studioPageMotion.push('start:' + event.animationName);
        });
        document.addEventListener('animationend', event => {
            if (event.target.matches('.page-content')) window.studioPageMotion.push('end:' + event.animationName);
        });
    });
    for (const mode of ['normal','tv']) {
        await page.locator('#screen-mode').selectOption(mode);
        // Exercise a new document rather than a resize or in-page hash change.
        await page.goto('http://studio.test/' + mode);
        await expect(page.locator('html')).toHaveAttribute('data-screen',mode);
        const content = page.locator('.page-content');
        await expect(content).toHaveCSS('animation-name','studio-enter');
        await expect(content).toHaveCSS('animation-duration','0.55s');
        await expect.poll(() => page.evaluate(() => window.studioPageMotion)).toEqual([
            'start:studio-enter','end:studio-enter'
        ]);
        await expect(content).toHaveCSS('opacity','1');
        await expect(content).toHaveCSS('transform','none');
    }
    await page.emulateMedia({reducedMotion:'reduce'});
    await page.reload();
    await expect(page.locator('.page-content')).toHaveCSS('animation-name','none');
    expect(await page.evaluate(() => window.studioPageMotion)).toEqual([]);
});

test('navigation overlay shows during real pending page loads and form submissions', async ({page}) => {
    await page.emulateMedia({reducedMotion:'no-preference'});
    const overlay = page.locator('#page-loading-overlay');
    await expect(overlay).toBeHidden();
    for (const [mode,method] of [['normal','GET'],['tv','POST']]) {
        await page.locator('#screen-mode').selectOption(mode);
        const destination = 'http://studio.test/slow-' + mode;
        let release;
        const gate = new Promise(resolve => { release = resolve; });
        await page.route(destination, async route => {
            await gate;
            await route.fulfill({contentType:'text/html; charset=utf-8',body:fixture});
        });
        try {
            await page.evaluate(({destination,method}) => {
                const el = document.createElement(method === 'GET' ? 'a' : 'form');
                el.id = 'slow-navigation';
                if (method === 'GET') {
                    el.href = destination; el.textContent = 'Open slow page';
                } else {
                    el.action = destination; el.method = 'post';
                    const button = document.createElement('button');
                    button.type = 'submit'; button.textContent = 'Submit slow request';
                    el.append(button);
                }
                document.querySelector('.page-content').prepend(el);
            }, {destination,method});
            const request = page.waitForRequest(r => r.url() === destination && r.method() === method);
            await page.locator(method === 'GET' ? '#slow-navigation' : '#slow-navigation button').click({noWaitAfter:true});
            await request;
            await expect(overlay).toBeVisible();
            await expect(overlay.locator('.page-loading-label')).toHaveText(method === 'GET' ? 'Loading page…' : 'Processing request…');
            await expect(overlay.locator('.page-loading-spinner')).toHaveCSS('animation-name','studio-loading-spin');
            await expect(page.locator('.page-content')).toHaveAttribute('aria-busy','true');
            release();
            await page.waitForURL(destination);
            await expect(page.locator('html')).toHaveAttribute('data-ui-ready','true');
            await expect(overlay).toBeHidden();
            await expect(page.locator('.page-content')).not.toHaveAttribute('aria-busy','true');
        } finally { release(); }
    }
});

test('navigation overlay ignores local UI actions, invalid forms and cancelled navigation', async ({page}) => {
    const overlay = page.locator('#page-loading-overlay');
    await page.evaluate(() => {
        document.querySelector('.page-content').insertAdjacentHTML('afterbegin',
            '<a id="local-action" href="#local">Local</a> <a id="skip-loading" href="/export" data-no-page-loading>Export</a> <a id="cancel-link" href="/cancelled">Cancel</a> <form id="invalid-form" action="/invalid" method="post"><input required><button>Save</button></form>');
        document.getElementById('skip-loading').addEventListener('click', event => event.preventDefault());
        document.getElementById('cancel-link').addEventListener('click', event => event.preventDefault());
    });
    for (const selector of ['#local-action','#skip-loading','#cancel-link','#invalid-form button']) {
        await page.locator(selector).click();
        await expect(overlay).toBeHidden();
    }
    await page.waitForTimeout(200);
    await expect(overlay).toBeHidden();
    await expect(page.locator('.page-content')).not.toHaveAttribute('aria-busy','true');
    await page.emulateMedia({reducedMotion:'reduce'});
    await page.evaluate(() => { document.getElementById('page-loading-overlay').hidden = false; });
    await expect(overlay.locator('.page-loading-spinner')).toHaveCSS('animation-name','none');
    await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pageshow',{persisted:true})));
    await expect(overlay).toBeHidden();
});
