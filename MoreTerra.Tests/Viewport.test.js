const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');
const vm = require('node:vm');

const desktop = {};
vm.runInNewContext(readFileSync(path.join(__dirname, '..', 'WorldView', 'Desktop', 'Viewport.js'), 'utf8'), desktop);
const { viewport, spawnView, depthView, markerScale, tileAt } = desktop;
const { parseLocation, tileText, feetText, findLocations } = desktop;

function desktopHarness() {
  const elements = { dialog: { close() {}, addEventListener() {} }, rail: {}, picker: { focus() {} } };
  const node = { addEventListener() {}, setAttribute() {}, showModal() {} };
  const messages = [];
  const handlers = {};
  const context = vm.createContext({
    ...desktop, Path2D: class {}, Image: class {}, devicePixelRatio: 1,
    document: { ...node, addEventListener: (event, fn) => { handlers[event] = fn; },
      getElementById: (id) => elements[id] ?? node, querySelector: () => node,
      documentElement: { style: { setProperty() {} } } },
    window: { ...node, chrome: { webview: { ...node, postMessage: (m) => messages.push(m) } } },
    matchMedia: () => node, requestAnimationFrame() {},
  });
  const run = (script) => vm.runInContext(script, context);
  run(readFileSync(path.join(__dirname, '..', 'WorldView', 'Desktop', 'Desktop.js'), 'utf8'));
  return { context, run, messages, elements, handlers };
}

test('the coffee badge and divider follow the launch decision and require a deliberate click', () => {
  const { run, messages, elements, handlers } = desktopHarness();
  assert.deepEqual(messages.map(m => m.action), ['library']);
  assert.doesNotMatch(run('homeBar()'), /support|coffee/);
  run('catalog = () => {}; document.documentElement.classList = { toggle() {} }; world = {}; const init = pending; pending = null');
  run('init({ files: [], showCoffee: false })');
  assert.doesNotMatch(run('homeBar()'), /support|coffee/);
  elements.loading = { showModal: () => assert.fail('should not interrupt the map') };
  const target = { closest: () => ({ dataset: { action: 'coffee', url: 'not a destination' } }) };
  handlers.click({ target, preventDefault() {}, isTrusted: true });
  assert.equal(messages.length, 1);
  run('init({ files: [], showCoffee: true })');
  assert.match(run('homeBar()'), /class="support".*data-action="coffee"/);
  handlers.click({ target, preventDefault() {}, isTrusted: false });
  assert.equal(messages.length, 1);
  handlers.click({ target, preventDefault() {}, isTrusted: true });
  assert.deepEqual({ ...messages.at(-1) }, { action: 'coffee' });
});

test('refresh keeps a missing chest type in both selectors and exports no other chests', () => {
  const { context, run, messages, elements } = desktopHarness();
  run('render = () => {}; chestRows = () => {}; tab = 1;');
  const refresh = (names) => {
    const file = { path: 'fixture.wld', source: 'File' };
    const layers = names.map((name, x) => ({ name, group: 'Containers', markers: [{ x, y: 60, items: [{ name: 'Rope' }] }] }));
    context.load({ files: [file], selected: file, key: 'fixture', map: { width: 480, height: 420, surface: 90, crop: 0, layers },
      preferences: { layers: {}, pins: [], pre: 0 } });
    run("pending = null; s().rail = 1; rail(); s().format = 2; writeMap(s(), 'map.html')");
    for (const html of [context.overview(), elements.rail.innerHTML])
      assert.match(html, /<option selected>Gold Chest<\/option>/);
    return JSON.stringify(messages.at(-1).options.chests);
  };
  run("sessions.set('fixture', { type: 'Gold Chest', query: '', find: '', pins: [], mark: true })");
  assert.equal(refresh(['Chest', 'Gold Chest']), '[[1,60]]');
  assert.equal(refresh(['Chest']), '[]');
  assert.equal(refresh(['Chest', 'Gold Chest']), '[[1,60]]');
});

test('new marker names and groups are searchable, drawable and safe to persist and toggle', () => {
  const { context, run, messages, elements } = desktopHarness();
  run('render = () => {}; refreshPoint = () => {};');
  const file = { path: 'fixture.png', source: 'MoreTerra Enhanced PNG' };
  const layers = ['__proto__', 'constructor', '<b>Glow Bloom</b>'].map((name, x) => ({
    name, group: x === 0 ? 'Objects' : '<i>Plants</i>', icon: 'AA==', visible: true, markers: [{ x, y: 60, label: 'Meadow' }],
  }));
  context.load({ files: [file], selected: file, key: 'new', map: {
    width: 480, height: 420, surface: 90, crop: 0, layers, labels: true, size: 1, dim: 0,
  }, preferences: { layers: {}, pins: [], pre: 0 } });
  assert.equal(run('paintOrder.length'), 3);
  assert.equal(run('s().layers.every(v => v === true)'), true);
  assert.equal(run('findLocations("glow bloom", world, markers, []).matches[0].x'), 2);
  run('action("fold:5"); action("group:5"); remember()');
  assert.doesNotMatch(elements.rail.innerHTML, /<i>Plants|<b>Glow|undefined|class="markerKey"/);
  assert.match(elements.rail.innerHTML, /&#60;i&#62;Plants/);
  assert.match(elements.rail.innerHTML, /&#60;b&#62;Glow Bloom/);
  const choices = JSON.parse(JSON.stringify(messages.at(-1).state.layers));
  assert.equal(choices.__proto__, true);
  assert.equal(choices.constructor, false);
  assert.equal(choices['<b>Glow Bloom</b>'], false);
});

test('dresser names, codes and items locate hidden and empty inventories at the sprite center', () => {
  const keys = require('../WorldView/Desktop/MarkerKeys.json');
  const footprint = { w: 3, h: 2, topLeft: true };
  const dresser = (name, items) => ({ l: { name, code: keys[name], group: 'Containers', visible: false }, items, footprint });
  const pink = dresser('Pink Dungeon Dresser', [{ name: 'Life Crystal' }]);
  const obsidian = dresser('Obsidian Dresser', []);
  const find = (text) => findLocations(text, {}, [pink, obsidian], []).matches;
  assert.equal(find('dresser').length, 2);
  assert.equal(find('DOB')[0], obsidian);
  assert.equal(find('pink dungeon dresser')[0], pink);
  assert.equal(find('Life Crystal')[0], pink);
  assert.equal(obsidian.l.visible, false);
  assert.equal(desktop.markerOffset(footprint, 'w'), 1.5);
  assert.equal(desktop.markerOffset(footprint, 'h'), 1);
});

test('map search round trips full-world tiles and directional feet inside an asymmetric crop', () => {
  const world = { width: 4200, height: 1200, surface: 335.25, crop: 41 };
  for (const tile of [{ x: 41, y: 41 }, { x: 2100, y: 335 }, { x: 4157, y: 1157 }]) {
    for (const text of [tileText(tile), feetText(tile, world)]) {
      const result = parseLocation(text, world);
      assert.equal(result.x, tile.x);
      assert.equal(result.y, tile.y);
    }
  }
  assert.equal(parseLocation("120' West, 40' Underground", world).x, 2040);
  assert.equal(parseLocation('120 E 40 above', world).y, 315);
  for (const bad of ['40, 41', '41,1158', '4158,41', '4200,300', '-1,1', '123,', '12.5,20', '9000 E 4 below'])
    assert.ok(parseLocation(bad, world).error, bad);
});

test('numbered names take precedence over syntax hints but never override actual coordinate pairs', () => {
  const world = { width: 480, height: 420, surface: 90, crop: 24 };
  const pin = { name: '1. Base camp' };
  const chest = { label: '1. Base', l: { name: 'Chest' }, items: [] };
  const search = (text) => findLocations(text, world, [chest], [pin, { name: text }]);
  const result = findLocations('1. Base', world, [chest], [pin]);
  assert.equal(result.error, undefined);
  assert.equal(result.matches[0], pin);
  assert.equal(result.matches[1], chest);
  assert.match(findLocations('1. Missing', world, [chest], [pin]).error, /X,Y/);
  assert.equal(search('120, 80').matches[0].x, 120);
  assert.equal(search('120 E 40 below').matches[0].y, 110);
  assert.match(search('20, 80').error, /saved area/);
  assert.match(search('480, 80').error, /world bounds/);
});

test('map search ranks exact names, aliases and keys and includes hidden locations without modifying filters', () => {
  const chest = { l: { name: 'Chest' }, label: 'Spare', items: [{ name: 'Life Crystal' }, { name: 'Hermes Boots' }] };
  const heart = { l: { name: 'Heart', visible: false } };
  const gem = { l: { name: 'Amethyst', code: 'AMY' } };
  const ore = { l: { name: 'Gold', group: 'Ores' } };
  const guide = { l: { name: 'Guide' }, label: 'Brian' };
  const pin = { name: 'Home base' };
  const search = (text) => findLocations(text, {}, [chest, heart, ore, guide, gem], [pin]).matches;
  assert.equal(search('Life Crystal')[0], heart);
  assert.equal(search('Life Crystal')[1], chest);
  assert.equal(search('hermes boots')[0], chest);
  assert.equal(search('Gold Ore')[0], ore);
  assert.equal(search('Amy')[0], gem);
  assert.equal(search('brian')[0], guide);
  assert.equal(search('base')[0], pin);
  assert.equal(heart.l.visible, false);
});
const MarkerLabels = vm.runInNewContext(
  readFileSync(path.join(__dirname, '..', 'WorldView', 'Desktop', 'MarkerLabels.js'), 'utf8') + '\nMarkerLabels',
);

function drawLabels(labels, controls) {
  const boxes = [], text = [];
  labels.draw({
    canvas: { getBoundingClientRect: () => ({ left: 120, top: 60 }) },
    save() {}, restore() {}, beginPath() {}, moveTo() {}, lineTo() {}, stroke() {}, fill() {},
    roundRect(x, y, w, h) { boxes.push({ x, y, w, h }); },
    fillText(key) { text.push(key); },
  }, controls);
  return { boxes, text };
}

test('labels avoid open panels in canvas coordinates and disappear when no side fits', () => {
  const labels = new MarkerLabels(0, 0, 200, 100);
  labels.add('AMY', 100, 50, 8, 8);
  labels.add('AMB', 100, 10, 8, 8);
  const panel = { getBoundingClientRect: () => ({ left: 230, top: 60, width: 90, height: 100 }) };
  const { boxes } = drawLabels(labels, [panel]);
  assert.equal(boxes.length, 2);
  assert.ok(boxes.every(b => b.x + b.w < 110));
  const tiny = new MarkerLabels(0, 0, 32, 32);
  tiny.add('DIA', 16, 16, 8, 8);
  assert.deepEqual(drawLabels(tiny).text, []);
});

test('labels combine only nearby matching markers and never invent an anchor for a culled sprite', () => {
  const labels = new MarkerLabels(0, 0, 540, 300);
  labels.add('AMY', 94, 120, 9, 9);
  labels.add('AMY', 100, 124, 9, 9, false);
  labels.add('AMB', 115, 120, 9, 9);
  labels.add('AMY', 340, 100, 9, 9);
  labels.add('RUB', 440, 100, 9, 9, false);
  labels.add(undefined, 460, 200, 9, 9);
  assert.deepEqual(drawLabels(labels).text.sort(), ['AMB', 'AMY', 'AMY \u00d72']);
});

test('dense labels fit inside the visible map without covering icons or one another', () => {
  const labels = new MarkerLabels(40, 40, 660, 400);
  const icons = [];
  for (let y = 44; y < 400; y += 44) {
    for (let x = 44; x < 660; x += 68) {
      labels.add('TOP', x, y, 10, 10);
      icons.push({ x: x - 10, y: y - 10, w: 20, h: 20 });
    }
  }
  const { boxes } = drawLabels(labels);
  assert.ok(boxes.length > 10);
  for (const b of boxes) {
    assert.ok(b.x > 40 && b.y > 40 && b.x + b.w < 660 && b.y + b.h < 400);
    for (const a of icons) assert.ok(b.x + b.w <= a.x || a.x + a.w <= b.x || b.y + b.h <= a.y || a.y + a.h <= b.y);
    icons.push(b);
  }
});

test('map icon choices stay distinct and magnified sprites use whole physical pixels', () => {
  for (const d of [1, 1.25, 1.5, 1.75, 2]) {
    for (const target of [12, 16, 18, 24, 31, 48, 82]) {
      const sizes = [0, 1, 2].map((i) => markerScale(target * d / 16, i) * 16);
      assert.ok(sizes[0] < sizes[1] && sizes[1] < sizes[2]);
      assert.ok(sizes.every((n) => n <= 16 || n % 16 === 0));
    }
  }
});

test('spawn stays centered at 400% on wide and tall displays, with no blank margins at the edges', () => {
  for (const [W, H, d] of [[850, 790, 1], [1520, 420, 1.25], [430, 610, 1.5]]) {
    for (const spawn of [{ x: 1880, y: 312 }, { x: 0, y: 0 }, { x: 4199, y: 1199 }]) {
      const view = spawnView(spawn, 4200, 1200, 0, 330);
      const { z, ox, oy } = viewport(W, H, d, 4200, 1200, 0, view);
      assert.equal(z, 4 * Math.max(W / 4200, H / 1200));
      assert.ok(ox <= 0 && oy <= 0 && ox + z * 4200 >= W && oy + z * 1200 >= H);
      const x = ox + (spawn.x + 0.5) * z, y = oy + (spawn.y + 0.5) * z;
      assert.ok(x >= 0 && x < W && y >= 0 && y < H);
      if (spawn.x === 1880) {
        assert.ok(Math.abs(x - W / 2) <= 0.5 / d);
        assert.ok(Math.abs(y - H / 2) <= 0.5 / d);
      }
    }
  }
});

test('missing or trimmed spawn falls back inside the saved terrain', () => {
  for (const spawn of [undefined, { x: 40, y: 80 }, { x: 50, y: 1158 }]) {
    const view = spawnView(spawn, 4117, 1117, 41, 350);
    assert.equal(view.x, 2099.5);
    assert.equal(view.y, 350);
  }
  assert.equal(spawnView(null, 4117, 1117, 41, 0).y, 599.5);
});

test('depth navigation frames each actual band after resizing and keeps the panned longitude', () => {
  const bounds = [41, 192, 388, 510, 950, 1158];
  const pan = viewport(890, 760, 1, 4117, 1117, 41, { x: 1612, y: 310, r: 5 });
  for (let i = 0; i < 5; i++) {
    const band = depthView(i, bounds.slice(1, -1), pan, 1117);
    for (const [W, H] of [[880, 771], [480, 370]]) {
      const { z, ox, oy } = viewport(W, H, 1.25, 4117, 1117, 41, band, true);
      const top = oy + (bounds[i] - 41) * z;
      const bottom = oy + (bounds[i + 1] - 41) * z;
      assert.ok(top >= -0.01 && bottom <= H + 0.01);
      if (i === 1) {
        assert.ok(top >= 64 * z && bottom > H * 0.9);
        assert.ok(band.target > bounds[i] && band.target < bounds[i + 1]);
      } else assert.ok(bottom - top > H * 0.88 && bottom - top < H * 0.91);
      assert.ok(Math.abs((W / 2 - ox) / z + 41 - 1612) < 1);
    }
  }
});

test('fit keeps all four corners visible after resize and margins have no tile', () => {
  for (const [W, H] of [[2370, 435], [420, 910], [4100, 2000]]) {
    const g = viewport(W, H, 1.5, 4117, 1117, 41, { whole: true, x: 2099.5, y: 599.5 }, true);
    assert.ok(g.z < g.fit && g.ox > 0 && g.oy > 0);
    assert.ok(g.ox + g.z * 4117 < W && g.oy + g.z * 1117 < H);
    assert.equal(tileAt(g, g.ox, g.oy, 4117, 1117).x, 41);
    assert.equal(tileAt(g, g.ox - 0.01, g.oy, 4117, 1117), null);
    assert.equal(tileAt(g, g.ox, g.oy + g.z * 1117 + 0.01, 4117, 1117), null);
  }
});

test('exploration can overscroll each edge without losing the world', () => {
  for (const r of [0.1, 1, 8]) {
    for (const target of [-1e6, 1e6]) {
      const { ox, oy, z } = viewport(800, 600, 1, 4200, 1200, 0, { x: target, y: target, r }, true);
      assert.ok(ox < 800 && oy < 600 && ox + 4200 * z > 0 && oy + 1200 * z > 0);
      assert.ok(target < 0 ? ox > 0 && oy > 0 : ox + 4200 * z < 800 && oy + 1200 * z < 600);
    }
  }
});
