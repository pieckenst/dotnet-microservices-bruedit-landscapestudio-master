const { test, expect } = require('@playwright/test');
const base = process.env.STUDIO_BASE_URL;
const user = process.env.STUDIO_TEST_USER;
const password = process.env.STUDIO_TEST_PASSWORD;

test('real MVC login, mobile records and antiforgery-protected create/edit', async ({page}) => {
    test.skip(!base || !user || !password, 'Requires an isolated, seeded Landscape Studio stack and test credentials.');
    test.setTimeout(180000);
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

    const record = page.locator('table tbody tr:not(.record-actions-row)').filter({has:page.getByText(code,{exact:true})});
    await expect(record).toHaveCount(1,{timeout:30000});
    await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
    await expect(record.locator('xpath=following-sibling::tr[1]')).toHaveClass(/record-actions-row/);
    await expect(record.locator('xpath=following-sibling::tr[1]')).toBeVisible();
    await expect.poll(() => page.locator('.table-wrap').evaluate(el=>el.scrollWidth <= el.clientWidth + 2)).toBe(true);
    await record.locator('xpath=following-sibling::tr[1]//a').click();
    const edit = page.locator('form.form-workspace');
    await expect(edit.locator('#Code')).toHaveValue(code);
    await expect(edit.locator('input[name=__RequestVerificationToken]').first()).not.toHaveValue('');
    const updated = title + ' updated';
    await edit.locator('#Name').fill(updated);
    await edit.locator('button[type=submit]').click();
    await expect(page.locator('table tbody tr:not(.record-actions-row)').filter({has:page.getByText(code,{exact:true})})).toContainText(updated,{timeout:30000});
    // Exercise employee creation and editing through MVC, not a mock API.
    await page.goto(url('/Operations/Create?resource=employees'));
    const employeeForm = page.locator('form.form-workspace');
    const employeeNumber = 'EMP-' + Date.now().toString(36).toUpperCase();
    await employeeForm.locator('#EmployeeNumber').fill(employeeNumber);
    const positionValue = await employeeForm.locator('#PositionId option').filter({hasText:code}).getAttribute('value');
    expect(positionValue).toBeTruthy();
    await employeeForm.locator('#PositionId').selectOption(positionValue);
    await employeeForm.locator('#FirstName').fill('Regression');
    await employeeForm.locator('#LastName').fill('Employee');
    await employeeForm.locator('#HireDate').fill('2020-03-15');
    await employeeForm.locator('button[type=submit]').click();
    const employeeRecord = page.locator('table tbody tr:not(.record-actions-row)').filter({has:page.getByText(employeeNumber,{exact:true})});
    await expect(employeeRecord).toHaveCount(1,{timeout:30000});
    await employeeRecord.locator('xpath=following-sibling::tr[1]//a').click();
    const employeeEdit = page.locator('form.form-workspace');
    await expect(employeeEdit.locator('#EmployeeNumber')).toHaveValue(employeeNumber);
    await expect(employeeEdit.locator('#PositionId')).toHaveValue(positionValue);
    await expect(employeeEdit.locator('#HireDate')).toHaveValue('2020-03-15');
    await employeeEdit.locator('#LastName').fill('Updated');
    await employeeEdit.locator('button[type=submit]').click();
    await expect(employeeRecord).toContainText('Updated',{timeout:30000});
    // Stock details and writes must both pass the gateway.
    await page.goto(url('/Operations/Create?resource=stock-items'));
    const stockForm = page.locator('form.form-workspace');
    const sku = 'STK-' + Date.now().toString(36).toUpperCase();
    await stockForm.locator('#Sku').fill(sku);
    await stockForm.locator('#Description').fill('Regression stock item');
    await stockForm.locator('#UnitSymbol').fill('pcs');
    await stockForm.locator('#StorageLocation').fill('Warehouse A');
    await stockForm.locator('#ReorderLevel').fill('10');
    await stockForm.locator('button[type=submit]').click();
    const stockRecord = page.locator('table tbody tr:not(.record-actions-row)').filter({has:page.getByText(sku,{exact:true})});
    await expect(stockRecord).toHaveCount(1,{timeout:30000});
    await stockRecord.locator('xpath=following-sibling::tr[1]//a').click();
    const stockEdit = page.locator('form.form-workspace');
    await expect(stockEdit.locator('#Sku')).toHaveValue(sku);
    await stockEdit.locator('#StorageLocation').fill('Warehouse B');
    await stockEdit.locator('button[type=submit]').click();
    await expect(stockRecord).toContainText('Warehouse B',{timeout:30000});
    await page.locator('#screen-mode').selectOption('tv');
    await expect(page.locator('html')).toHaveAttribute('data-screen','tv');
    await expect(page.locator('table')).toHaveAttribute('data-presentation','cards');
    await page.goto(url('/'));
    await expect(page.locator('.tv-launcher')).toBeVisible();
    await expect(page.locator('#screen-mode')).toHaveValue('tv');
});

test('real MVC forms and inventory headers are localized in Russian and Belarusian', async ({page,context}) => {
    test.skip(!base || !user || !password, 'Requires the isolated test stack.');
    test.setTimeout(120000);
    const url = path => new URL(path,base).href;
    await page.goto(url('/Auth/Login'));
    await page.locator('#UserName').fill(user);
    await page.locator('#Password').fill(password);
    await page.locator('form.form-stack button[type=submit]').click();
    await expect(page.locator('#screen-mode')).toBeVisible({timeout:30000});
    const locales = [
        {lang:'ru', client:'Данные клиента', position:'Описание должности', project:'Данные проекта',
         estimate:'Данные сметы', assignment:'Проект и исполнитель', order:'Данные заказа', delivery:'Данные поставки',
         stock:'Количество на складе', required:'Укажите имя клиента.'},
        {lang:'be', client:'Даныя кліента', position:'Апісанне пасады', project:'Даныя праекта',
         estimate:'Даныя каштарысу', assignment:'Праект і выканаўца', order:'Даныя заказу', delivery:'Даныя пастаўкі',
         stock:'Колькасць на складзе', required:'Пазначце імя кліента.'}
    ];
    for (const locale of locales) {
        await context.addCookies([{name:'.AspNetCore.Culture',value:encodeURIComponent('c='+locale.lang+'|uic='+locale.lang),url:base}]);
        for (const [route,heading] of [
            ['/Operations/Create?resource=clients',locale.client],
            ['/Operations/Create?resource=positions',locale.position],
            ['/Projects/Create',locale.project],
            ['/Estimates/Create',locale.estimate],
            ['/Organization/CreateAssignment',locale.assignment],
            ['/Procurement/CreateOrder',locale.order],
            ['/Procurement/CreateDelivery',locale.delivery]
        ]) {
            await page.goto(url(route));
            await expect(page.locator('html')).toHaveAttribute('lang',locale.lang);
            await expect(page.locator('.form-section-heading h2').first()).toHaveText(heading);
        }
        await page.goto(url('/Operations/Index?resource=stock-items'));
        await expect(page.locator('th[data-field="Quantity On Hand"]')).toHaveText(locale.stock);
        await page.goto(url('/Operations/Create?resource=clients'));
        const form=page.locator('form.form-workspace');
        const action=await form.evaluate(el=>el.action);
        const token=await form.locator('input[name=__RequestVerificationToken]').first().inputValue();
        const invalid=await page.request.post(action,{form:{Resource:'clients',Name:'',__RequestVerificationToken:token}});
        const html = await invalid.text();
        const rendered = await page.evaluate(source => new DOMParser().parseFromString(source,'text/html').body.textContent, html);
        expect(rendered).toContain(locale.required);
    }
});
