/* Offline preview checks. Set CHROMIUM_PATH / KAGEMUSHA_SCREENSHOT_DIR if needed. */
const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../../..');

(async () => {
  const browser = await chromium.launch({
    executablePath: process.env.CHROMIUM_PATH || '/usr/bin/chromium',
    headless: true, args: ['--no-sandbox'],
  });
  try {
    const page = await browser.newPage({ viewport: { width: 1200, height: 1100 } });
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    await page.setContent(fs.readFileSync(path.join(root, 'Docs/Characters/Kagemusha_Moveset_Preview.html'), 'utf8'));
    await page.waitForFunction(() => Object.values(images).every(im => im.complete && im.naturalWidth));
    await page.evaluate(() => {
      window.drawCalls = [];
      const original = drawSprite;
      drawSprite = (...args) => { window.drawCalls.push(args); original(...args); };
    });
    async function snapshot(time) {
      return page.evaluate(async time => {
        setPlaying(false);
        if (time !== null) { clock = time; travelClock = time; }
        await new Promise(requestAnimationFrame);
        window.drawCalls = [];
        await new Promise(requestAnimationFrame);
        return { phase, clock, playing, calls: window.drawCalls,
          clip: $('clipName').textContent, attack: $('attackState').textContent };
      }, time === undefined ? null : time);
    }
    async function hp(value) {
      await page.locator('#hp').fill(String(value));
      await page.locator('#hp').dispatchEvent('input');
    }
    const count = (s, name) => s.calls.filter(c => c[0] === name).length;
    for (const [value, expected] of [[100, 1], [50, 1], [49, 2], [20, 2], [19, 3], [0, 0]]) {
      await hp(value);
      const s = await snapshot(0);
      assert.equal(s.phase, expected);
      assert.equal(await page.locator('#decoyControls').isVisible(), expected === 2);
      if (value === 0) assert.equal(s.calls.length, 0);
    }
    await hp(100);
    await page.selectOption('#move', 'DuelCombo');
    assert.match((await snapshot(850)).attack, /101/);
    assert.match((await snapshot(3250)).attack, /103/);
    assert.doesNotMatch((await snapshot(3370)).attack, /103/);
    await page.selectOption('#move', 'HeavyCut1');
    assert.equal(count(await snapshot(829), 'TraceDown'), 0);
    assert.equal(count(await snapshot(830), 'TraceDown'), 1);
    assert.equal((await snapshot(850)).calls.find(c => c[0] === 'TraceDown')[1], 1);
    await page.locator('#flip').check();
    assert.equal((await snapshot(850)).calls.find(c => c[0] === 'TraceDown')[5], true);
    await page.locator('#flip').uncheck();
    await page.locator('#traces').uncheck();
    assert.equal(count(await snapshot(850), 'TraceDown'), 0);
    await page.locator('#traces').check();
    assert.equal(count(await snapshot(1010), 'TraceDown'), 0);
    await page.selectOption('#move', 'ArmoredIdle');
    assert.equal((await snapshot(0)).clip, 'ArmoredIdle');
    await page.selectOption('#move', 'LungeMiss');
    assert.match((await snapshot(1500)).attack, /Sơ hở/);
    await page.evaluate(() => { clock = totalTime() - 1; last = performance.now(); setPlaying(true); });
    await page.waitForFunction(() => !playing);
    const held = await snapshot();
    assert.equal(held.clock, 2740);
    await page.locator('#replay').click();
    assert.ok((await snapshot()).clock < 500);

    await hp(49);
    let s = await snapshot(1100);
    assert.equal(count(s, 'SmokeBomb'), 1);
    s = await snapshot(1200);
    assert.equal(count(s, 'SmokeBomb'), 3);
    assert.equal(count(s, 'FloorShadow'), 1);
    await page.selectOption('#decoyCount', '3');
    s = await snapshot(1700);
    assert.equal(count(s, 'ArmoredIdle'), 4);
    assert.equal(count(s, 'FloorShadow'), 1);
    assert.equal(new Set(s.calls.filter(c => c[0] === 'ArmoredIdle').map(c => c[1])).size, 1);
    // Hit a decoy through the actual canvas click handler, then advance its animation clock.
    const rect = await page.locator('#stage').boundingBox();
    await page.mouse.click(rect.x + 140 * rect.width / 1000, rect.y + 380 * rect.height / 480);
    s = await snapshot(1700);
    assert.equal(count(s, 'DecoyBurst'), 1);
    await page.evaluate(() => { bursts.set(0, 450); });
    s = await snapshot(1700);
    assert.equal(count(s, 'DecoyBurst'), 0);
    assert.equal(count(s, 'ArmoredIdle'), 3);
    await page.mouse.click(rect.x + 380 * rect.width / 1000, rect.y + 380 * rect.height / 480);
    assert.match(await page.locator('#message').textContent(), /Bản thật/);
    assert.equal(await page.evaluate(() => bursts.has(realIndex)), false);
    await page.selectOption('#move', 'HeavyCut1');
    await page.evaluate(() => bursts.clear());
    assert.equal(count(await snapshot(850), 'TraceDown'), 4);
    await page.selectOption('#move', 'SmokeAmbush');
    const screenshotDir = process.env.KAGEMUSHA_SCREENSHOT_DIR;
    if (screenshotDir) {
      fs.mkdirSync(screenshotDir, { recursive: true });
      await page.evaluate(() => bursts.clear());
      await snapshot(1700);
      await page.screenshot({ path: path.join(screenshotDir, 'kagemusha-phase2.png') });
    }
    await page.selectOption('#move', 'SmokeBomb');
    assert.equal(count(await snapshot(500), 'SmokeBomb'), 1);
    assert.equal(count(await snapshot(1200), 'SmokeBomb'), 4);

    await hp(19);
    assert.equal(await page.evaluate(() => bursts.size), 0);
    await page.selectOption('#move', 'ArmorBreak');
    assert.equal(count(await snapshot(600), 'LanternWarning'), 0);
    await page.selectOption('#move', 'RisingIai');
    assert.equal(count(await snapshot(0),'PowerAura'),1);
    assert.equal(count(await snapshot(1699),'WindSlash'),0);
    for (const [time, id, trace] of [[1700,301,'WindTraceDown'],[2160,302,'WindTraceUp'],[2620,303,'WindTraceSweep']]) {
      s = await snapshot(time);
      assert.match(s.attack,new RegExp(String(id)));
      assert.equal(count(s,'RisingIai'),1);
      assert.equal(count(s,trace),1);
      assert.ok(count(s,'WindSlash')>=1);
      assert.equal(count(s,'PowerAura'),1);
      assert.equal(count(s,'LanternWarning')+count(s,'FireLoop'),0);
    }
    for(const time of [1820,2280,2740]) assert.doesNotMatch((await snapshot(time)).attack,/301|302|303/);
    for(const [time,trace] of [[1840,'WindTraceDown'],[2300,'WindTraceUp'],[2760,'WindTraceSweep']]) assert.equal(count(await snapshot(time),trace),0);
    assert.equal(count(await snapshot(2840),'PowerAura'),0);
    const firstWind=(await snapshot(1700)).calls.find(c=>c[0]==='WindSlash');
    const movedWind=(await snapshot(1800)).calls.find(c=>c[0]==='WindSlash');
    assert.ok(movedWind[2]>firstWind[2]);
    await page.locator('#flip').check();
    const mirrored=(await snapshot(1800)).calls.find(c=>c[0]==='WindSlash');
    assert.equal(mirrored[5],true);
    assert.ok(Math.abs(mirrored[2]+movedWind[2]-1000)<0.01);
    assert.equal((await snapshot(1700)).calls.find(c=>c[0]==='WindTraceDown')[5],true);
    await page.locator('#flip').uncheck();
    await page.locator('#aura').uncheck();
    assert.equal(count(await snapshot(650),'PowerAura'),0);
    await page.locator('#aura').check();
    assert.ok(count(await snapshot(2500),'WindImpact')>=1);
    const finished=await snapshot(3840);
    for(const name of ['PowerAura','WindSlash','WindImpact','WindTraceDown','WindTraceUp','WindTraceSweep']) assert.equal(count(finished,name),0);
    await snapshot(1800);
    await page.selectOption('#move','UnarmoredIdle');
    for(const name of ['PowerAura','WindSlash','WindImpact']) assert.equal(count(await snapshot(0),name),0);
    await page.selectOption('#move','RisingIai');
    await snapshot(2160);
    await hp(0);
    assert.equal((await snapshot(2160)).calls.length,0);
    await hp(19);
    await page.selectOption('#move', 'UnarmoredIdle');
    assert.equal(count(await snapshot(0), 'LanternWarning'), 0);
    assert.equal(count(await snapshot(0), 'LanternWarning'), 0);
    assert.equal(count(await snapshot(0), 'FireLoop'), 0);
    assert.equal(await page.evaluate(() => ['LanternWarning','LanternDrop','FireIgnite','FireLoop','FireOut'].some(n => n in clips || n in images)), false);
    assert.equal(await page.locator('#move option').filter({hasText:'Lantern'}).count(), 0);
    if (screenshotDir) await page.screenshot({ path: path.join(screenshotDir, 'kagemusha-phase3.png') });
    // Locomotion phase availability, root motion demo and grounded impact.
    await hp(100);
    let options = await page.locator('#move option').evaluateAll(xs => xs.map(x => x.value));
    assert.ok(options.includes('ArmoredWalk') && options.includes('JumpStomp'));
    assert.ok(!options.includes('UnarmoredRun') && !options.includes('SmokeTeleport'));
    await page.selectOption('#move', 'ArmoredWalk');
    const walkStart = (await snapshot(0)).calls.find(c => c[0] === 'ArmoredWalk');
    const walkLater = (await snapshot(280)).calls.find(c => c[0] === 'ArmoredWalk');
    assert.ok(walkLater[2] > walkStart[2]);
    assert.equal(walkLater[3], walkStart[3]);
    await page.locator('#travel').uncheck();
    assert.equal((await snapshot(280)).calls.find(c => c[0] === 'ArmoredWalk')[2],450);
    await page.locator('#travel').check();
    await page.selectOption('#move', 'JumpStomp');
    s = await snapshot(1010);
    const airborne = s.calls.find(c => c[0] === 'JumpStompFall');
    assert.ok(airborne[3] < 300);
    assert.ok(s.calls.find(c => c[0] === 'FloorShadow')[3] > 430);
    assert.doesNotMatch(s.attack, /105/);
    assert.match((await snapshot(1420)).attack, /105/);
    assert.equal(count(await snapshot(1420), 'StompDust'),1);
    assert.doesNotMatch((await snapshot(1540)).attack, /105/);
    assert.equal(count(await snapshot(1860), 'StompDust'),0);
    await hp(49);
    await page.selectOption('#move', 'JumpStomp');
    s = await snapshot(1010);
    assert.equal(count(s, 'JumpStompFall'),4);
    assert.equal(count(s, 'FloorShadow'),1);
    for (const c of s.calls.filter(c => c[0] === 'JumpStompFall')) assert.ok(c[2] > 100 && c[2] < 900);
    await hp(19);
    options = await page.locator('#move option').evaluateAll(xs => xs.map(x => x.value));
    assert.ok(options.includes('UnarmoredWalk') && options.includes('UnarmoredRun') && options.includes('SmokeTeleport'));
    assert.ok(!options.includes('ArmoredWalk') && !options.includes('JumpStomp'));
    await page.selectOption('#move', 'UnarmoredRun');
    assert.equal((await snapshot(210)).clip,'UnarmoredRun');
    await page.selectOption('#move', 'SmokeTeleport');
    assert.equal(count(await snapshot(319),'FloorShadow'),1);
    assert.equal(count(await snapshot(320),'FloorShadow'),0);
    s = await snapshot(580);
    assert.equal(s.clip,'SmokeTeleportHidden');
    assert.equal(count(s,'FloorShadow'),0);
    assert.equal(s.calls.find(c => c[0] === 'SmokeTeleportHidden')[2],650);
    assert.equal(count(await snapshot(939),'FloorShadow'),0);
    assert.equal(count(await snapshot(940),'FloorShadow'),1);
    assert.equal((await snapshot(940)).calls.find(c => c[0] === 'TeleportSmoke')[1],3); // Faint wisps leave revealed body readable.
    assert.equal((await snapshot(940)).calls.find(c => c[0] === 'SmokeTeleportIn')[2],650);
    await page.locator('#flip').check();
    assert.equal((await snapshot(940)).calls.find(c => c[0] === 'SmokeTeleportIn')[2],350);
    await page.locator('#flip').uncheck();
    assert.equal(count(await snapshot(1160),'TeleportSmoke'),0);
    await hp(0);
    assert.equal((await snapshot(0)).calls.length, 0);
    assert.deepEqual(errors, []);
    console.log('PASS: HP boundaries, controls, attack windows, hold/replay, decoy identity/hits, phase cleanup, three-slash tempest/aura/projectile timing and no arena sprites in boss preview; movement phase filtering, grounded stomp preview, teleport visibility/reposition and no browser errors.');
  } finally {
    await browser.close();
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
