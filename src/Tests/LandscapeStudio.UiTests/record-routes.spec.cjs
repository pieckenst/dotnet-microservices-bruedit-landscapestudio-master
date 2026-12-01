const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

test('editable record routes allow authenticated GET and PUT through Ocelot', () => {
    const gateway = JSON.parse(fs.readFileSync(path.resolve(__dirname,
        '../../ApiGateways/OcelotApiGateway/ocelot.json'), 'utf8'));
    const routes = ["/Clients/{everything}","/LandPlots/{everything}","/Catalog/Plants/{id}","/Catalog/Materials/{id}","/Catalog/WorkTypes/{id}","/Suppliers/{id}","/StockItems/{id}","/Employees/{everything}","/Positions/{everything}","/Projects/{everything}"];
    for (const upstream of routes) {
        const route = gateway.Routes.find(item => item.UpstreamPathTemplate === upstream);
        expect(route, upstream).toBeTruthy();
        expect(route.UpstreamHttpMethod, upstream).toEqual(expect.arrayContaining(['GET', 'PUT']));
        expect(route.AuthenticationOptions.AuthenticationProviderKeys, upstream).toContain('GatewayJwt');
    }
});
