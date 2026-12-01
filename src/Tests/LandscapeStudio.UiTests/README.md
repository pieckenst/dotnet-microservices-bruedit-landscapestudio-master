# Adaptive presentation regression checks

The fixture loads the real MVC CSS and JavaScript. It represents the dashboard, seven-column records, and a real HTML POST form with a fixture record ID/token. It uses representative, handcrafted HTML and does not render production MVC views or validate server-side anti-forgery enforcement.

Run locally:
```sh
cd src/Tests/LandscapeStudio.UiTests
npm install --no-package-lock
npx playwright install chromium
npm test
```

These tests verify viewport transitions, TV persistence and focus navigation, grouping of record actions, preservation of form data, dark/light button styling, and reduced motion. The existing solution CI verifies C# and Razor compilation and backend integration. This fixture does not test authentication or the real API, and it does not visually validate the Windows Forms client.

Manual acceptance: 390×844, 768×1024, 1280×800, 1920×1080, 2560×1440, 3840×2160; browser zoom 80%, 100%, 125%, 200%; English/Russian/Belarusian; light/dark/system. In the actual MVC app, check projects, estimates and line items, operations, assignments, purchase orders and deliveries, profile, audit, login. In the Windows client, check system/light/dark including all dialogs and disabled/hover/pressed buttons, selected record identity and updates, long columns and DPI 100–200%.

## Real MVC integration check

The solution CI runs `npm run test:mvc` against its disposable Compose stack after gateway smoke checks. Unlike the fixture, it uses actual Razor views, authentication, cookies and anti-forgery validation, creates and edits a unique position, checks mobile record grouping, and tests persisted TV mode on navigation. It explicitly verifies that a tokenless form POST is rejected. Only run this test against an isolated test database: it creates a real position record. Set `STUDIO_BASE_URL`, `STUDIO_TEST_USER` and `STUDIO_TEST_PASSWORD` to an authenticated test environment before running; the test skips when any are absent.

The live suite also checks Russian and Belarusian form headings, dynamic stock-grid headers and localized server-side validation. The TV fixture asserts that primary text spans the record card instead of being squeezed into a narrow metadata column.

The live suite now creates and edits all nine Operations resource types plus Projects, checks optional empty fields and fractional values in Russian, verifies the gateway Location header and 404 detail contracts. It also checks the gateway route configuration in the default fixture CI. Set STUDIO_GATEWAY_URL (e.g. http://localhost:8010) to enable the direct gateway scenario. All live tests require a disposable database; never run against course/demo data.

Additional workspace integration scenarios exercise estimate line quantities/prices in Belarusian, assignment creation, purchase-order submission and approval, delivery scheduling, profile validation draft retention and account address creation/editing.
