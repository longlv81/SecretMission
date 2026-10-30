// Optional browser regression check: npm-provided playwright + Chromium.
const assert = require('node:assert/strict');
const path = require('node:path');
const fs = require('node:fs');
const { chromium } = require('playwright');

(async () => {
    const browser = await chromium.launch({
        headless: true,
        ...(process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {}),
        args: ['--no-sandbox'],
    });
    try {
        const page = await browser.newPage({ viewport: { width: 1100, height: 1000 } });
        const errors = [];
        page.on('pageerror', e => errors.push(e.message));
        await page.clock.install();
        // The preview is self-contained; no file URL permissions or server needed.
        await page.setContent(fs.readFileSync(path.resolve(__dirname, '../../../Docs/Characters/Ashigaru_Preview.html'), 'utf8'));
        await page.waitForFunction(() => Object.values(images).every(i => i.complete && i.naturalWidth));
        assert.equal(await page.locator('#clip').inputValue(), 'Idle');
        assert.equal(await page.locator('#speed').inputValue(), '1');
        const pixels = async (y, height) => Buffer.from(await page.evaluate(
            ([y, height]) => Array.from(document.getElementById('canvas').getContext('2d').getImageData(0, y, 640, height).data), [y, height]));
        await page.locator('#frames button').nth(0).click();
        await page.clock.runFor(32);
        const feet = await pixels(300, 84), torso = await pixels(150, 150);
        await page.locator('#frames button').nth(2).click();
        await page.clock.runFor(32);
        assert.deepEqual(await pixels(300, 84), feet, 'Idle feet must remain identical on the rendered canvas');
        assert.notDeepEqual(await pixels(150, 150), torso, 'Breathing must remain visible');

        for (const [clip, duration] of Object.entries({Turn:480, Telegraph:640, Thrust:360, Recover:800, HurtLight:450, HurtHeavy:800, Death:1800, Cycle:1800})) {
            await page.selectOption('#clip', clip);
            await page.clock.runFor(duration + 100);
            assert.equal(await page.locator('#play').innerText(), 'Phát', clip);
            const end = await page.locator('#frame').innerText();
            await page.clock.runFor(800);
            assert.equal(await page.locator('#frame').innerText(), end, `${clip} must hold its final frame`);
        }
        await page.locator('#replay').click();
        await page.clock.runFor(100);
        assert.equal(await page.locator('#play').innerText(), 'Tạm dừng');
        await page.locator('#repeat').check();
        await page.clock.runFor(4000);
        assert.equal(await page.locator('#play').innerText(), 'Tạm dừng');
        await page.locator('#repeat').uncheck();

        await page.selectOption('#clip', 'Thrust');
        await page.locator('#hitbox').check();
        await page.locator('#frames button').nth(1).click();
        await page.clock.runFor(32);
        assert.equal(await page.locator('#window').innerText(), 'Đang đâm');
        await page.locator('#frames button').nth(3).click();
        await page.clock.runFor(32);
        assert.equal(await page.locator('#window').innerText(), '—');
        await page.selectOption('#clip', 'Idle');
        await page.locator('#frames button').nth(0).click();
        await page.clock.runFor(32);
        if (process.env.ASHIGARU_SCREENSHOT) await page.screenshot({ path: process.env.ASHIGARU_SCREENSHOT });
        assert.deepEqual(errors, []);
        console.log('Browser checks passed: planted idle feet, breathing, one-shot holds, replay/repeat, hitbox timing, no page errors.');
    } finally {
        await browser.close();
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
