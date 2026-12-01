const { test, expect } = require('@playwright/test');
const base = process.env.STUDIO_BASE_URL;
const user = process.env.STUDIO_TEST_USER;
const password = process.env.STUDIO_TEST_PASSWORD;
const gateway = process.env.STUDIO_GATEWAY_URL;
const url = path => new URL(path, base).href;

test('all remaining Operations and Projects forms create, reopen and persist edits', async ({page,context}) => {
    test.skip(!base || !user || !password, 'Requires an isolated seeded stack.');
    test.setTimeout(240000);
    await page.goto(url('/Auth/Login'));
    await page.locator('#UserName').fill(user);
    await page.locator('#Password').fill(password);
    await page.locator('form.form-stack button[type=submit]').click();
    await expect(page.locator('#screen-mode')).toBeVisible({timeout:30000});
    const stamp = Date.now().toString(36).toUpperCase();
    const pick = async selector => {
        const input = page.locator(selector);
        const value = await input.locator('option[value]:not([value=""])').first().getAttribute('value');
        expect(value).toBeTruthy();
        await input.selectOption(value);
        return value;
    };
    const field = (form, key) => form.locator('#' + key);
    const save = async form => {
        const action = await form.evaluate(el => el.action);
        const response = page.waitForResponse(r => r.url() === action && r.request().method() === 'POST');
        await form.locator('button[type=submit]').click();
        expect((await response).status(), 'POST must redirect after successful persistence').toBe(302);
    };
    // Exercise fractional values in the same localized UI used on the laptop.
    await context.addCookies([{name:'.AspNetCore.Culture',value:encodeURIComponent('c=ru|uic=ru'),url:base}]);
    const cases = [
        {resource:'clients', key:'Name', values:{Name:'Client '+stamp,Address:''}, change:'Name', updated:'Client updated '+stamp},
        {resource:'land-plots', key:'Name', values:{Name:'Plot '+stamp,Address:'Test address',AreaSquareMetres:'123.45'}, change:'AreaSquareMetres', updated:'234.56'},
        {resource:'plants', key:'Name', values:{Name:'Plant '+stamp,UnitPrice:'12.34',Description:''}, select:'MeasurementUnitId', change:'UnitPrice', updated:'23.45'},
        {resource:'materials', key:'Sku', values:{Name:'Material '+stamp,Sku:'MAT-'+stamp,UnitPrice:'12.34',Description:''}, select:'MeasurementUnitId', change:'UnitPrice', updated:'23.45'},
        {resource:'work-types', key:'Name', values:{Name:'Work '+stamp,BasePrice:'12.34',Description:''}, select:'MeasurementUnitId', change:'BasePrice', updated:'23.45'},
        {resource:'suppliers', key:'Code', values:{Code:'SUP-'+stamp,Name:'Supplier '+stamp,ContactName:'Contact',Address:'Test address'}, change:'Name', updated:'Supplier updated '+stamp}
    ];
    for (const c of cases) {
        await test.step(c.resource, async () => {
            await page.goto(url('/Operations/Create?resource='+c.resource));
            const form = page.locator('form.form-workspace');
            for (const [key,value] of Object.entries(c.values)) await field(form,key).fill(value);
            const selected = c.select ? await pick('#'+c.select) : null;
            await save(form);
            const row = page.locator('table tbody tr:not(.record-actions-row)').filter({has:page.getByText(c.values[c.key],{exact:true})});
            await expect(row).toHaveCount(1,{timeout:30000});
            await row.locator('xpath=following-sibling::tr[1]//a').click();
            const edit = page.locator('form.form-workspace');
            for (const [key,value] of Object.entries(c.values)) {
                if (/Price|AreaSquareMetres/.test(key))
                    expect(Number(await field(edit,key).inputValue())).toBe(Number(value));
                else await expect(field(edit,key)).toHaveValue(value);
            }
            if (c.select) await expect(field(edit,c.select)).toHaveValue(selected);
            await field(edit,c.change).fill(c.updated);
            await save(edit);
            const identity = c.key === c.change ? c.updated : c.values[c.key];
            const updatedRow = page.locator('table tbody tr:not(.record-actions-row)').filter({has:page.getByText(identity,{exact:true})});
            await expect(updatedRow).toHaveCount(1,{timeout:30000});
            await updatedRow.locator('xpath=following-sibling::tr[1]//a').click();
            if (/Price|AreaSquareMetres/.test(c.change))
                expect(Number(await field(page.locator('form.form-workspace'),c.change).inputValue())).toBe(Number(c.updated));
            else await expect(field(page.locator('form.form-workspace'),c.change)).toHaveValue(c.updated);
        });
    }
    await page.goto(url('/Projects/Create'));
    const form = page.locator('form.form-workspace');
    const number = 'PROJ-'+stamp;
    await field(form,'ProjectNumber').fill(number);
    await field(form,'Name').fill('Regression project');
    await field(form,'Description').fill('');
    const client = await pick('#ClientId');
    const plot = await pick('#LandPlotId');
    await save(form);
    const row = page.locator('table tbody tr:not(.record-actions-row)').filter({has:page.getByText(number,{exact:true})});
    await expect(row).toHaveCount(1,{timeout:30000});
    await row.locator('xpath=following-sibling::tr[1]//a').click();
    await expect(field(form,'ClientId')).toHaveValue(client);
    await expect(field(form,'LandPlotId')).toHaveValue(plot);
    await field(form,'Name').fill('Updated regression project');
    await save(form);
    await expect(row).toContainText('Updated regression project');
});

test('created resource Location works at the gateway and missing detail is 404', async ({request}) => {
    test.skip(!gateway || !user || !password, 'Requires the isolated authenticated gateway.');
    const at = path => new URL(path,gateway).href;
    const login = await request.post(at('/Auth/login'),{data:{userName:user,password}});
    expect(login.ok()).toBeTruthy();
    const token = (await login.json()).accessToken;
    expect(token).toMatch(/^[^.]+[.][^.]+[.][^.]+$/);
    const headers = {Authorization:'Bearer '+token};
    const code = 'LOC-'+Date.now().toString(36).toUpperCase();
    const response = await request.post(at('/Positions'),{headers,data:{code,title:'Location regression',description:'',rank:20}});
    expect(response.status()).toBe(201);
    const created = await response.json();
    const location = response.headers().location;
    expect(location).toBe('/api/v1/positions/'+created.id);
    const read = await request.get(at(location),{headers});
    expect(read.status()).toBe(200);
    expect((await read.json()).id).toBe(created.id);
    for(const root of ['/Employees','/Positions','/ProjectStages','/WorkAssignments','/Brigades','/Accounts/me/addresses']) {
        const missing = await request.get(at(root+'/00000000-0000-0000-0000-000000000001'),{headers});
        expect(missing.status(),root).toBe(404);
    }
});
