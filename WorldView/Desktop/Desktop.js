const $ = (id) => document.getElementById(id),
  q = (s) => document.querySelector(s),
  esc = (s) => String(s).replace(/[&<>"']/g, (m) => '&#' + m.charCodeAt(0) + ';');
const paths = {
  menu: 'M3 5h18M3 12h18M3 19h18',
  folder: 'M3 18V5h7l2 3h8v3M2 19l3-8h17l-3 8Z',
  gear: 'M10.4 2h3.2l.5 2.4 1.8.75 2.04-1.35 2.26 2.26-1.35 2.04.75 1.8 2.4.5v3.2l-2.4.5-.75 1.8 1.35 2.04-2.26 2.26-2.04-1.35-1.8.75-.5 2.4h-3.2l-.5-2.4-1.8-.75-2.04 1.35-2.26-2.26 1.35-2.04-.75-1.8-2.4-.5v-3.2l2.4-.5.75-1.8L3.8 6.06 6.06 3.8 8.1 5.15l1.8-.75Z M15.5 12a3.5 3.5 0 1 1-7 0 3.5 3.5 0 1 1 7 0Z',
  help: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M9 9a3 3 0 1 1 4 3c-1 .4-1 1-1 2m0 3h.01',
  refresh: 'M20 6v5h-5M4 18v-5h5M20 11A8.2 8.2 0 0 0 5 7M4 13a8.2 8.2 0 0 0 15 4',
  search: 'M17 10a7 7 0 1 1-14 0 7 7 0 1 1 14 0m-2 5 6 6',
  filter: 'M3 5h18M6 12h12M9 19h6',
  local: 'M3 4h18v13H3ZM9 21h6m-3-4v4',
  steam: 'M6 19a5 5 0 0 1-1-10 7 7 0 0 1 13.5 1A4.5 4.5 0 0 1 18 19Z M8 13l3 3 5-5',
  backup: 'M3 4v6h6M3 10a9 9 0 1 1 2 8M12 7v6l4 2',
  map: 'M2 5l6-2 8 3 6-2v15l-6 2-8-3-6 2ZM8 3v15M16 6v15',
  layers: 'M2 7l10-5 10 5-10 5ZM2 12l10 5 10-5M2 17l10 5 10-5',
  star: 'M12 2l3.1 6.5 7 1-5.1 5 1.2 7L12 18l-6.2 3.5 1.2-7-5.1-5 7-1Z',
  file: 'M5 2h9l5 5v15H5ZM14 2v6h5M9 12h6M9 16h5',
  info: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M12 11v6m0-10h.01',
  expand: 'M3 9V3h6M15 3h6v6M21 15v6h-6M9 21H3v-6',
  plus: 'M5 12h14M12 5v14',
  minus: 'M5 12h14',
  book: 'M12 6Q7 3 2 5v14q5-2 10 1 5-3 10-1V5q-5-2-10 1v14',
  chest: 'M3 10V8a4 4 0 0 1 4-4h10a4 4 0 0 1 4 4v12H3ZM3 11h7m4 0h7M10 10h4v4h-4Z',
  copy: 'M9 8h12v13H9ZM5 16H3V3h12v2',
  sliders: 'M3 6h4m4 0h10M3 12h10m4 0h4M3 18h5m4 0h9M7 4h4v4H7Zm6 6h4v4h-4Zm-5 6h4v4H8Z',
  export: 'M12 3v12m-5-5 5 5 5-5M4 15v6h16v-6',
  back: 'M19 12H5m6-6-6 6 6 6',
  right: 'M9 6l6 6-6 6',
  close: 'M5 5l14 14M5 19 19 5',
  check: 'M4 12l5 5L20 6',
  shield: 'M12 2l8 3v7q0 6-8 10-8-4-8-10V5ZM8 12l3 3 5-6',
  alert: 'M12 3 1 21h22ZM12 9v5m0 3h.01',
  html: 'M8 7l-5 5 5 5M16 7l5 5-5 5M14 4l-4 16',
  image: 'M3 4h18v16H3ZM3 16l6-6 5 5 3-3 4 4M16 8h.2',
  pin: 'M5 9a7 7 0 1 1 14 0q0 5-7 13Q5 14 5 9M14 9a2 2 0 1 1-4 0 2 2 0 1 1 4 0',
  circle: 'M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0',
  chev: 'M6 9l6 6 6-6',
};
const pinIcon = '/*PIN_ICON*/';
const icon = (name, filled = false) =>
  `<svg viewBox="0 0 24 24" aria-hidden="true" ${filled ? 'class="star"' : ''} fill="${filled ? '#ffc44e' : 'none'}" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round"><path d="${paths[name]}"/></svg>`;
const btn = (a, text, ic = '', css = '', title = '') =>
  `<button data-action="${esc(a)}" class="${css}" ${title ? `title="${esc(title)}" aria-label="${esc(title)}"` : ''}>${ic ? icon(ic) : ''}${text}</button>`;
const png = (x) => 'data:image/png;base64,' + x;
const art = (i, size) => `<img class="pix" style="--size:${size}px" alt="" src="${png(i)}">`;
const opts = (a, v) => a.map((s, i) => `<option value="${i}" ${v === i ? 'selected' : ''}>${esc(s)}</option>`).join('');
const sources = ['Local', 'Steam synced', 'Backup', 'MoreTerra Enhanced PNG'],
  sourceIcons = ['local', 'steam', 'backup', 'layers'];
// Matches MapOutput.PinsLayer and cannot collide with a name in a saved map.
const pinsKey = '\0pins';
const presets = ['Explorer', 'Treasure hunt', 'Clean terrain', 'Everything'],
  palettes = ['World colors', 'Warm parchment', 'High contrast', 'Grayscale'],
  formats = ['Standard PNG', 'MoreTerra Enhanced PNG', 'Interactive HTML'];
const formatHelp = [
  'Any image viewer shows the terrain and selected markers as one flat image.',
  'View as an image or reopen in MoreTerra to filter chests and toggle layers.',
  'Explore the map, search items and toggle layers offline in a browser.',
];
const extension = ['.png', '.enhanced.png', '.html'];
let tab = 0,
  filterBy = 0,
  search = '',
  screen = 'library',
  dialog = $('dialog'),
  toastTimer,
  showCoffee = false,
  lastMapFormat = 0,
  defaultPreset = 0;
function applyPreset(s, i) {
  s.pre = i;
  s.layerChoices = Object.create(null);
  s.layerChoices[pinsKey] = i !== 2;
  s.layers = world.layers.map(
    (l) =>
      i === 3 ||
      (i === 0 && l.group !== 'Ores') ||
      (i === 1 && ['Containers', 'Gems', 'Ores'].includes(l.group)),
  );
  s.dim = [5, 45, 0, 20][i];
  s.size = i === 1 ? 2 : 1;
  s.mark = true;
  s.custom = false;
  s.saved = null;
  s.cats = { 0: true };
}
const s = () => current,
  name = () => source().name;
function notify(msg) {
  $('toast').textContent = msg;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => ($('toast').textContent = ''), 3100);
}
function modal(title, content, actions = '') {
  dialog.innerHTML = `<div class="bar"><h2 id="dialogTitle">${title}</h2><span class="sp"></span>${btn('dismiss', '', 'close', 'square', 'Close')}</div>${content}${actions ? `<div class="actions">${actions}</div>` : ''}`;
  if (!dialog.open) dialog.showModal();
  dialog.scrollTop = 0;
  dialog.querySelector('button')?.focus({ preventScroll: true });
}
function tabs(options, active, action) {
  return `<div class="tabs">${options.map(([label, ic], i) => btn(action + ':' + i, label, ic, active === i ? 'active' : '')).join('')}</div>`;
}
const row = (a, b) => `<div class="lineitem"><span class="muted">${a}</span><b>${b}</b></div>`;
function overview() {
  let w = source();
  if (tab === 1)
    return `<div class="tabcontent"><div class="bar wrap"><label class="search">${icon('search')}<input type="search" id="inventorySearch" aria-label="Search chest contents" value="${esc(s().query)}" placeholder="Item, name, region or tile"></label>${filterLine()}<select id="sort" aria-label="Sort by">${opts(['Sort by X', 'Sort by Y', 'Sort by type'], s().sort)}</select></div><div id="matches" class="summary">${chestList()}</div></div>`;
  return summary(w);
}
function preset() {
  const descriptions = [
    'Chests, people, objects and gems. Terrain dimmed 5%.',
    'Chests, gems and ores. Large icons and 45% dimming.',
    'No markers or dimming.',
    'All marker layers. Terrain dimmed 20%.',
    'Your own layer and appearance choices.',
  ];
  const i = s().custom ? 4 : s().pre;
  return `<div class="row presetrow"><label class="presetlabel" for="preset">Layer preset</label><select id="preset" title="${descriptions[i]} Choose a preset to change markers, dimming and icon size.">${opts([...presets, ...(s().custom ? ['Custom'] : [])], i)}</select></div>`;
}
const imgs = new Map(),
  image = (src) => {
    if (!imgs.has(src)) {
      const i = new Image();
      i.onload = schedulePaint;
      i.src = png(src);
      imgs.set(src, i);
    }
    return imgs.get(src);
  };
const allPins = () => s().pins.concat(world.pins ?? []);
const pinsVisible = () => s().mark && s().layerChoices[pinsKey];
function legendLayers(v) {
  const list = world.layers.map((l, k) => ({ ...l, k, visible: v.layers[k] }));
  const pins = allPins();
  if (pins.length) list.push({ name: 'Pins', group: 'Pins', k: 'pins', icon: pinIcon,
    visible: v.layerChoices[pinsKey], markers: pins });
  return list.filter(l => l.markers.length);
}
function setLayer(v, k, visible) {
  if (k === 'pins') v.layerChoices[pinsKey] = visible;
  else v.layers[k] = visible;
}
let selection;
function beginExport(v) {
  v.scope = 0;
  selection = {
    layers: legendLayers(v).map(l => ({ ...l, visible: v.mark && l.visible }))
      .sort((a, b) => markerCategory(a) - markerCategory(b)),
    chests: selectedChests(),
    personal: v.pins.slice(),
  };
}
function exportBounds(v) {
  const start = enhanced() ? edge : [0, 24, 41][v.crop];
  const end = start ? start + 1 : 0;
  return { start, end, width: world.width - start - end, height: world.height - start - end };
}
function sharing(v) {
  if (!v.format)
    return `<div class="notice safe">${icon('shield')}Only pixels, with a credit strip below the map. No inventories, sign text or pin names.</div>`;
  const { start, width, height } = exportBounds(v);
  const { layers, chests } = selection;
  const all = v.scope === 2;
  const counts = new Map();
  const details = new Set();
  if (v.scope !== 1) {
    for (const l of layers) {
      if (!all && !l.visible) continue;
      let count = 0;
      for (const m of l.markers) {
        if (m.x < start || m.y < start || m.x >= start + width || m.y >= start + height) continue;
        if (!all && m.items && chests && !chests.has(m)) continue;
        count++;
        if (m.items) details.add(m.footprint?.w === 3 ? 'dresser' : 'chest');
      }
      if (!count) continue;
      if (l.k === 'pins') details.add('pins');
      if (l.name === 'Sign') details.add('sign');
      const key = all ? categoryNames[markerCategory(l)] : legendName(l);
      counts.set(key, (counts.get(key) ?? 0) + count);
    }
  }
  const inventories = ['chest', 'dresser'].filter(t => details.has(t));
  const data = [inventories.length && `full ${inventories.join(' and ')} inventories`,
    details.has('sign') && 'sign text', details.has('pins') && 'pin names and locations'].filter(Boolean);
  const summary = (all ? categoryNames : [...counts.keys()]).filter(t => counts.has(t))
    .map(t => `${esc(t)}: ${counts.get(t).toLocaleString()}`).join(' &middot; ');
  const help = ['Uses the layers and chest filters active when you opened Export, regardless of zoom or search previews.',
    'Terrain only. No marker data is stored.', 'Stores every marker in the area, including hidden and filtered markers.'];
  return `<fieldset class="sharing"><legend>Which markers go in the file?<small>Recommended: Visible markers</small></legend>
    <div class="scopes">${[1, 0, 2].map(i => `<label><input type="radio" name="scope" value="${i}" ${v.scope === i ? 'checked' : ''}>${['Visible markers', 'No markers', 'All markers'][i]}</label>`).join('')}</div>
    <div aria-live="polite"><p>${!summary && v.scope !== 1 ? 'No matching markers in this area. Only terrain will be stored.' : help[v.scope]}</p>
    ${summary ? `<div class="notice${all ? '' : ' safe'}">${icon(all ? 'alert' : 'info')}<div><b>${summary}</b>${data.length ? `Includes ${new Intl.ListFormat('en').format(data)}.` : ''}</div></div>` : ''}</div></fieldset>`;
}
const viewOnly = (v) => v.format === 0 && studio() && v.currentView;
const pathKey = (v) => viewOnly(v) ? 'view' : v.format;
function outputPath(v) {
  if (v.paths[pathKey(v)] != null) return v.paths[pathKey(v)];
  const stem = v.editedBase || v.suggestedBase;
  if (viewOnly(v)) return stem + '.view.png';
  const copy = enhanced() && v.format !== 2 &&
    (!v.editedBase || (stem + extension[v.format]).toLowerCase() === source().path.toLowerCase());
  return stem + (copy ? ' copy' : '') + extension[v.format];
}
function editDestination(v, path) {
  v.paths[pathKey(v)] = path;
  v.editedBase = path.trim().replace(/\.(?:enhanced\.png|view\.png|png|html)$/i, '');
  $('destination').title = path;
  $('error').textContent = '';
}
function saveResult(label, path) {
  modal(
    'Export complete',
    `<div class="checkhero"><div class="checkicon">${icon('check')}</div><div><h3>${label} ready</h3><p class="sub" style="overflow-wrap:anywhere">${esc(path)}</p></div></div><div class="hint">${icon('info')}Your source file was not changed.</div>`,
    btn('dismiss', 'Keep editing', '', 'outline') + btn('home', 'Back to library', 'book', 'solid'),
  );
}
Object.assign(paths, {
  moon: 'M21 13A9 9 0 1 1 11 3a7 7 0 0 0 10 10Z',
  sun: 'M17 12a5 5 0 1 1-10 0 5 5 0 1 1 10 0M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.5 1.5m11 11L19 19M5 19l1.5-1.5m11-11L19 5',
  target: 'M20 12a8 8 0 1 1-16 0 8 8 0 1 1 16 0M12 1v5m0 12v5M1 12h5m12 0h5M10 12h4m-2-2v4',
  fit: 'M3 8V3h5m8 0h5v5m0 8v5h-5m-8 0H3v-5M8 8h8v8H8Z',
  left: 'M15 6l-6 6 6 6',
});
const studio = () => screen === 'map',
  dark = () => document.documentElement.classList.contains('dark');
const searching = () => !!s().query || s().type !== 'All chests' || !!s().saved;
const markerName = (m) => m.l ? layerName(m.l.name) : m.name || 'Map location';
const button = (a, ic, title, cls = 'square') => btn(a, '', ic, cls, title);
const themeButton = () =>
  button('theme', dark() ? 'sun' : 'moon', dark() ? 'Switch to light theme' : 'Switch to dark theme', 'square theme');
const themeChange = () => {
  document.documentElement.classList.toggle('dark');
  document.querySelectorAll('[data-action="theme"]').forEach((b) => (b.outerHTML = themeButton()));
  request('theme', { dark: dark() });
  paint();
};
const searchBox = () =>
  `<label class="search lookup">${icon('search')}<input id="mapSearch" type="search" value="${esc(s().find)}" placeholder="Find markers, items, pins or X,Y" title="Life Crystal, AMY, Gold Ore, 200,300 or 120 E 40 below. Enter: next. Shift+Enter: previous." aria-label="Find markers, items, pins or coordinates"><kbd>/</kbd></label>`;
const reduce = () => matchMedia('(prefers-reduced-motion: reduce)').matches;
const letters = {
  0: [14, 17, 19, 21, 25, 17, 14],
  1: [4, 12, 4, 4, 4, 4, 14],
  2: [14, 17, 1, 2, 4, 8, 31],
  3: [30, 1, 1, 14, 1, 1, 30],
  4: [2, 6, 10, 18, 31, 2, 2],
  5: [31, 16, 16, 30, 1, 1, 30],
  6: [14, 16, 16, 30, 17, 17, 14],
  7: [31, 1, 2, 4, 8, 8, 8],
  8: [14, 17, 17, 14, 17, 17, 14],
  9: [14, 17, 17, 15, 1, 1, 14],
  '-': [0, 0, 0, 31, 0, 0, 0],
  '.': [0, 0, 0, 0, 0, 4, 4],
  _: [0, 0, 0, 0, 0, 0, 31],
  "'": [4, 4, 8, 0, 0, 0, 0],
  A: [14, 17, 17, 31, 17, 17, 17],
  B: [30, 17, 17, 30, 17, 17, 30],
  C: [14, 17, 16, 16, 16, 17, 14],
  D: [30, 17, 17, 17, 17, 17, 30],
  E: [31, 16, 16, 30, 16, 16, 31],
  F: [31, 16, 16, 30, 16, 16, 16],
  G: [14, 17, 16, 23, 17, 17, 15],
  H: [17, 17, 17, 31, 17, 17, 17],
  I: [14, 4, 4, 4, 4, 4, 14],
  J: [7, 2, 2, 2, 2, 18, 12],
  K: [17, 18, 20, 24, 20, 18, 17],
  L: [16, 16, 16, 16, 16, 16, 31],
  M: [17, 27, 21, 21, 17, 17, 17],
  N: [17, 25, 21, 21, 19, 17, 17],
  O: [14, 17, 17, 17, 17, 17, 14],
  P: [30, 17, 17, 30, 16, 16, 16],
  Q: [14, 17, 17, 17, 21, 18, 13],
  R: [30, 17, 17, 30, 20, 18, 17],
  S: [15, 16, 16, 14, 1, 1, 30],
  T: [31, 4, 4, 4, 4, 4, 4],
  U: [17, 17, 17, 17, 17, 17, 14],
  V: [17, 17, 17, 17, 17, 10, 4],
  W: [17, 17, 17, 21, 21, 21, 10],
  X: [17, 17, 10, 4, 10, 17, 17],
  Y: [17, 17, 10, 4, 4, 4, 4],
  Z: [31, 1, 2, 4, 8, 16, 31],
  a: [0, 0, 14, 1, 15, 17, 15],
  b: [16, 16, 30, 17, 17, 17, 30],
  c: [0, 0, 15, 16, 16, 16, 15],
  d: [1, 1, 15, 17, 17, 17, 15],
  e: [0, 0, 14, 17, 31, 16, 15],
  f: [6, 8, 30, 8, 8, 8, 8],
  g: [0, 0, 15, 17, 17, 17, 15, 1, 14],
  h: [16, 16, 30, 17, 17, 17, 17],
  i: [4, 0, 12, 4, 4, 4, 14],
  j: [2, 0, 6, 2, 2, 2, 2, 18, 12],
  k: [16, 16, 18, 20, 24, 20, 18],
  l: [12, 4, 4, 4, 4, 4, 2],
  m: [0, 0, 26, 21, 21, 21, 21],
  n: [0, 0, 30, 17, 17, 17, 17],
  o: [0, 0, 14, 17, 17, 17, 14],
  p: [0, 0, 30, 17, 17, 17, 30, 16, 16],
  q: [0, 0, 15, 17, 17, 17, 15, 1, 1],
  r: [0, 0, 22, 25, 16, 16, 16],
  s: [0, 0, 15, 16, 14, 1, 30],
  t: [0, 8, 30, 8, 8, 8, 6],
  u: [0, 0, 17, 17, 17, 17, 15],
  v: [0, 0, 17, 17, 17, 10, 4],
  w: [0, 0, 17, 17, 21, 21, 10],
  x: [0, 0, 17, 10, 4, 10, 17],
  y: [0, 0, 17, 17, 17, 15, 1, 1, 14],
  z: [0, 0, 31, 2, 4, 8, 31],
};
function typeArt(text) {
  if (!text.trim() || text.length > 19) return esc(text || 'Untitled');
  let x = 0,
    d = '';
  for (const c of text) {
    if (c === ' ') {
      x += 3;
      continue;
    }
    const char = letters[c];
    if (!char) return esc(text);
    const cols = [0, 1, 2, 3, 4].filter((i) => char.some((n) => n & (16 >> i)));
    char.forEach((n, j) =>
      cols.forEach((i) => {
        if (n & (16 >> i)) d += `M${x + i - cols[0]} ${j}h1v1h-1z`;
      }),
    );
    x += cols.length + 1;
  }
  return `<svg role="img" aria-label="${esc(text)}" class="lettering" viewBox="0 0 ${x - 1} 9" shape-rendering="crispEdges" style="--wide:${x - 1}"><path fill="currentColor" d="${d}"/></svg>`;
}
const insignia = `<svg aria-hidden="true" viewBox="0 0 32 32" shape-rendering="crispEdges"><path fill="#17264a" d="M2 10H8V6H14V2H18V6H24V10H30V21H26V25H21V29H11V25H6V21H2Z"/><path fill="#99e6fc" d="M5 12H10V8H15V5H17V8H22V12H27V16H5Z"/><path fill="#4184dc" d="M9 14H13V11H17V8H20V11H23V13H27V16H9Z"/><path fill="#8db548" d="M4 15H28V18H4Z"/><path fill="#cf7553" d="M5 18H27V20H23V23H19V26H13V23H9V20H5Z"/><path fill="#713d67" d="M11 19H15V21H19V23H14V22H11Z"/><path fill="#ffce5e" d="M15 23H19V25H15Z"/></svg>`;
const depths = [
  ['Sky', 0, '', '#91daff', 'M2 9h2V6h3V4h6v2h2v2h3v5H2z|M2 11h16v2H2z|M5 8h2V6h5v2H8v1H5z'],
  [
    'Surface',
    0,
    '',
    '#94df92',
    'M2 7h16v5h-3v3h-3v2H7v-2H5v-3H2z|M9 7V3H6V1h4v3h2V2h4v2h-3v2h-2v2z|M2 7h16v2h-4v1h-3V9H7v2H5V9H2z',
  ],
  [
    'Underground',
    0,
    '',
    '#ffc784',
    'M3 15h2v-2h2v-2h2V9h2V7h2v2h-2v2H9v2H7v2H5v2H3z|M5 3h7v2h3v2h2v4h-2V9h-2V7H9V5H5z|M6 2h6v2H6zm7 3h2v2h-2z',
  ],
  [
    'Caverns',
    0,
    '',
    '#dfadff',
    'M5 6h2V4h2V2h3v2h2v2h2v7h-2v2h-2v2H8v-2H6v-3H5z|M10 5h3v6h-2v4H9V7h1z|M7 6h2v5H7zm2-2h2v2H9z',
  ],
  [
    'Underworld',
    0,
    '',
    '#ff997c',
    'M3 9h2V6h2v3h2V5h2V1h2v3h2v4h2v6h-2v2H5v-2H3z|M6 10h2v2h2V9h2V7h1v4h2v4h-2v2H7v-2H6z|M9 13h2v-2h1v5H9z',
  ],
];
function badgeArt(i) {
  const colors = [
    ['#eef9ff', '#71addb', '#fff'],
    ['#d7894b', '#85de85', '#a2ef68'],
    ['#cb8652', '#8eaac8', '#f5ecdb'],
    ['#7958c1', '#ca78ff', '#ffe4ff'],
    ['#ed523d', '#ff942c', '#ffed8e'],
  ][i];
  return `<svg viewBox="0 0 20 20" shape-rendering="crispEdges" aria-hidden="true">${depths[i][4]
    .split('|')
    .map((d, k) => `<path d="${d}" fill="${colors[k]}"/>`)
    .join('')}</svg>`;
}
function gauge() {
  return `<nav id="gauge" aria-label="Jump to depth"><div class="ticks"></div>${depths.map(([t, y, ft, c], i) => `<button class="depth" data-action="depth:${i}" style="--color:${c}" title="Explore ${t}, ${ft}" aria-label="Explore ${t}, ${ft}"><span>${badgeArt(i)}<b>${t}</b><small>${ft}</small></span></button>`).join('')}<i id="needle" hidden></i></nav>`;
}
function alignDepth(start, end, y, range, target) {
  const p = (n) => Math.max(0, Math.min(100, ((n - start) / (end - start)) * 100));
  const cuts = [0, ...bands.map(p), 100];
  const at = p(target ?? y);
  document.querySelectorAll('.depth').forEach((b, i) => {
    const h = cuts[i + 1] - cuts[i];
    b.style.top = cuts[i] + '%';
    b.style.height = h + '%';
    b.style.setProperty('--at', `${Math.min(55, Math.max(45, ((p(depths[i][1]) - cuts[i]) * 100) / h))}%`);
    const active = at >= cuts[i] && (at < cuts[i + 1] || i === 4);
    b.classList.toggle('here', active);
    if (active) b.setAttribute('aria-current', 'location');
    else b.removeAttribute('aria-current');
  });
  const pin = $('needle');
  pin.hidden = false;
  pin.style.top = p(y - range / 2) + '%';
  pin.style.height = p(y + range / 2) - p(y - range / 2) + '%';
}
function goDepth(i) {
  if (!geo) return;
  s().view = depthView(i, bands, geo, height);
  focusMarker(null);
  if (!studio()) openMap();
  else refreshPoint();
  q('#stage canvas').focus({ preventScroll: true });
  if (!reduce()) q('#stage canvas').animate([{ opacity: 0.58 }, { opacity: 1 }], { duration: 210, easing: 'ease-out' });
}
const dims = (w, h) => `${w.toLocaleString('en-US')} × ${h.toLocaleString('en-US')}`;
function glyph(k, w) {
  const tier = ['Journey', 'Classic', 'Expert', 'Master'].indexOf(w.mode),
    hard = w.stage === 'Hardmode',
    red = w.evil === 'Crimson';
  const svg = (c, d) => `<path fill="${c}" d="${d}"/>`;
  const inner =
    k === 'size'
      ? svg('#273757', 'M1 4h18v12H1z') +
        svg('#89dafa', 'M3 6h14v8H3z') +
        svg('#32845b', 'M3 12h2v-2h2V8h2v2h2v2h2v-2h2v2h2v2H3z') +
        svg('#ffe073', 'M13 6h3v3h-3z')
      : k === 'difficulty'
        ? svg('#273757', 'M2 3h5V1h6v2h5v9h-2v3h-3v2h-2v2H9v-2H7v-2H4v-3H2z') +
          svg(['#6ecb99', '#79c4ef', '#eba447', '#ed6c68'][tier], 'M4 5h4V3h4v2h4v6h-2v3h-3v2H9v-2H6v-3H4z') +
          svg('#fff4d0', 'M5 5h2v5H5z') +
          Array.from({ length: tier + 1 }, (_, i) => svg('#3d344e', `M${9 - tier * 1.5 + i * 3} 7h2v5h-2z`)).join('')
        : k === 'evil'
          ? svg('#292040', 'M5 2h10v2h2v2h2v8h-2v2h-2v2H5v-2H3v-2H1V6h2V4h2z') +
            svg(red ? '#ba314e' : '#7b4bb8', 'M5 4h10v2h2v7h-3v3H6v-3H3V6h2z') +
            svg(red ? '#ff9482' : '#e5c2ff', 'M5 6h5v2H7v3H5z') +
            svg(red ? '#ff5b4d' : '#b281e8', red ? 'M9 12h3v3H9z' : 'M13 9h2v3h-2z')
          : svg('#293457', 'M1 4h3v2h3V3h2V1h2v2h2v3h3V4h3v9h-2v4H3v-4H1z') +
            svg(hard ? '#d56b30' : '#56849e', 'M3 7h3v2h2V6h4v3h2V7h3v5H3zm2 7h10v1H5z') +
            svg(hard ? '#ffe276' : '#a4e6ff', 'M9 7h2v4H9zm-5 3h2v2H4zm10 0h2v2h-2z');
  return `<svg viewBox="0 0 20 20" aria-hidden="true" shape-rendering="crispEdges">${inner}</svg>`;
}
function meta(w) {
  const values =
    w.kind === 3
      ? [['size', 'Saved image', dims(w.width, w.height) + ' px']]
      : [
          ['size', 'World size', dims(w.width, w.height) + ' tiles'],
          ['difficulty', 'Difficulty', w.mode],
          ['evil', 'World evil', w.evil],
          ['stage', 'Progression', w.stage],
        ];
  return values
    .filter(([, key, v]) => v && w.width)
    .map(
      ([k, key, value]) =>
        `<span class="metric" title="${key}: ${esc(value)}" aria-label="${key}: ${esc(value)}">${glyph(k, w)}<span>${esc(value)}</span></span>`,
    )
    .join('');
}
function pickRow(w) {
  const current = w.path === source()?.path;
  const attrs = esc(w.path);
  return `<button class="pickrow ${current ? 'current' : ''}" data-action="select:${w.id}" aria-current="${current}" title="${attrs}">${thumb(w)}<span class="pickinfo"><span class="pickname"><b>${esc(w.name)}</b>${w.fav ? icon('star', true) : ''}<span class="origin">${icon(sourceIcons[w.kind])}${esc(w.origin)}</span>${current ? icon('check') : ''}</span><span class="metrics">${meta(w)}</span><small class="pathname"><bdi>${attrs}</bdi></small></span><span class="times"><span><small>Opened</small> ${w.opened}</span><span><small>Modified</small> ${w.modified}</span></span></button>`;
}
function positionPicker() {
  const anchor = $('picker').getBoundingClientRect();
  dialog.style.setProperty('--anchor', Math.max(6, Math.min(anchor.x, innerWidth - dialog.offsetWidth - 6)) + 'px');
  dialog.style.setProperty('--drop', anchor.bottom + 5 + 'px');
}
function catalog(pathFocus = false) {
  const title = 'Worlds &amp; recent files';
  const content = `<div id="catalog">
    <div class="recentbar"><label class="search">${icon('search')}<input type="search" id="filesearch" placeholder="Search by name, folder or difficulty" aria-label="Search worlds and recent files" value="${esc(search)}"></label><select id="sourceFilter" aria-label="Filter sources">${opts(['All sources', ...sources, 'Favorites'], filterBy)}</select></div>
    <div class="bar sub"><span id="fileCount" role="status"></span><i class="sp"></i>Steam shows locally synced copies.</div>
    <div id="files"></div>
    <p id="pathResult" aria-live="polite"></p>
    <div class="manual">
      <div class="bar">${btn('browse', 'Browse...', 'folder', 'outline')}
        <button data-action="path" class="link" aria-expanded="false" aria-controls="manualPath" aria-keyshortcuts="Control+o">Paste path <span class="shortcut">Ctrl+O</span>${icon('chev')}</button>
      </div>
      <div id="manualPath" hidden>
        <div class="pathbar"><div class="pathinput">${icon('folder')}<input type="text" id="openPath" placeholder="Paste a Windows file path" autocomplete="off" spellcheck="false" aria-label="Windows file path" aria-describedby="pathHint pathResult"></div>${btn('openPath', 'Open', '', 'solid')}</div>
        <p id="pathHint">Terraria worlds (.wld), backups (.wld.bak, .wld.bak2, ...) and MoreTerra Enhanced PNGs.</p>
      </div>
    </div></div>`;
  if (world) {
    modal(title, content);
    positionPicker();
    $('picker').setAttribute('aria-expanded', 'true');
  } else {
    $('page').innerHTML = `<section class="start"><div class="bar"><h1>${title}</h1><i class="sp"></i>${btn('open', 'Refresh', '', 'link')}</div>${content}</section>`;
  }
  fileList();
  if (pathFocus || !library.length) showPath(true);
  else $('filesearch').focus();
}
function showPath(open) {
  $('manualPath').hidden = !open;
  const toggle = q('#catalog [data-action=path]');
  toggle.setAttribute('aria-expanded', open);
  if (open) {
    $('openPath').focus();
    $('openPath').select();
  } else toggle.focus();
}
document.addEventListener('keydown', (e) => {
  if (pending) return;
  if (e.ctrlKey && !e.shiftKey && !e.altKey && e.key.toLowerCase() === 'o') {
    e.preventDefault();
    if (world && !dialog.open) refreshCatalog(true);
    else if ((dialog.open ? dialog : $('page')).querySelector('#catalog')) showPath(true);
  } else if (e.target.id === 'openPath' && e.key === 'Enter') {
    e.preventDefault();
    action('openPath');
  } else if (e.target.id === 'filesearch' && e.key === 'Enter' && !e.isComposing) {
    e.preventDefault();
    q('#files .pickrow')?.click();
  }
});
dialog.addEventListener('click', (e) => {
  if (!e.target.closest('#dialog > *') && dialog.querySelector('#catalog')) {
    const r = dialog.getBoundingClientRect();
    if (e.clientX < r.left || e.clientY < r.top || e.clientX > r.right || e.clientY > r.bottom) dialog.close();
  }
});
dialog.addEventListener('close', () => {
  if (dialog.open) return;
  selection = null;
  if (dialog.querySelector('#catalog')) dialog.replaceChildren();
  $('picker')?.setAttribute('aria-expanded', 'false');
});
window.addEventListener('resize', () => {
  if (dialog.open && dialog.querySelector('#catalog')) positionPicker();
});
function fileList() {
  if (!$('files')) return;
  const matches = library.filter(
    (w) =>
      (!filterBy || (filterBy === 5 && w.fav) || filterBy === w.kind + 1) &&
      [w.path, w.name, w.origin, sources[w.kind], w.mode, w.evil, w.stage]
        .join(' ')
        .toLowerCase()
        .includes(search.trim().toLowerCase()),
  );
  $('fileCount').textContent = `${matches.length} ${matches.length === 1 ? 'file' : 'files'}${library.length ? ' · Recent first' : ''}`;
  if (!library.length) {
    $('files').innerHTML = `<div class="empty"><h3>No worlds found</h3><p>MoreTerra checks your Terraria Worlds folder, configured folder and local Steam saves. Browse or paste a path below to open a file.</p></div>`;
  } else {
    $('files').innerHTML =
      matches.map(pickRow).join('') ||
      `<div class="empty"><p>No matching files.</p>${btn('clearFiles', 'Clear filters', '', 'outline')}</div>`;
  }
}
function header() {
  const brand = `<div class="brand row">${insignia}<span>MoreTerra</span></div>`;
  const w = source();
  const pick = `<button id="picker" data-action="open" aria-haspopup="dialog" aria-expanded="false" aria-label="Worlds and recent files: ${esc(w.filename)}, ${sources[w.kind]}" title="Worlds and recent files">${thumb(w)}<span class="picktext"><b>${esc(w.name)}</b><small>${esc(w.origin)}</small></span><span class="recents">Worlds / Recent</span>${icon('chev')}</button>`;
  const details = `<div class="metrics">${meta(w)}</div>`;
  $('topbar').innerHTML =
    brand +
    pick +
    (studio()
      ? btn('home', 'Library', 'back', 'return') +
        `<div class="mapContext">${searchBox()}${details}</div>` +
        button('panel', 'layers', 'Layers, chests and pins', 'square mobile')
      : `<div class="worldMeta">${details}</div>` +
        button('help', 'help', 'How to explore', 'square opener')) +
    themeButton() +
    button('settings', 'gear', 'Settings', 'square config') +
    btn('export', 'Export map', 'export', 'solid');
}
function homeBar() {
  const support = showCoffee
    ? `<div class="support">${btn('coffee', 'Buy me a coffee', '', 'coffee', 'Buy me a coffee (opens in your browser)')}</div>`
    : '';
  return `${preset()}${btn('explore', 'Explore map', 'expand', 'solid wide')}${enhanced() ? btn('direct', 'Create interactive HTML', 'html', 'outline wide') : ''}${support}`;
}
function notebook() {
  const w = source();
  const title = `<div class="headline row"><h1>${typeArt(w.name)}</h1><span class="sp"></span><button data-action="favorite" aria-pressed="${w.fav}" aria-label="Toggle favorite" class="square">${icon('star', w.fav)}</button></div>`;
  const file = `<div class="sourceLine row"><span>${icon(sourceIcons[w.kind])} ${esc(w.filename)}</span>${button('refresh', 'refresh', 'Refresh map (F5)')}${button('details', 'info', 'File details')}</div><dl class="stamps"><div><dt>Last opened</dt><dd>${w.opened}</dd></div><div><dt>Modified</dt><dd>${w.modified}</dd></div></dl>`;
  const actions = `<div class="inspectors">${btn('tab:1', `${cache.length ? art(cache[0].l.icon, 24) : icon('chest')}Chests <i class="sp"></i><span>${filtered().length}${searching() ? ' of ' + cache.length : ''}</span>${icon('right')}`)}${enhanced() ? '' : btn('tab:2', `${glyph('stage', w)}Progression<i class="sp"></i><span>${esc(w.stage ?? 'Unknown')}</span>${icon('right')}`)}</div>`;
  const facts = summary(w);
  $('notes').tabIndex = -1;
  $('notes').innerHTML = tab
    ? `${btn('tab:0', esc(name()), 'back', 'link notesback')}<h2>${tab === 1 ? 'Chests' : 'Progression'}</h2>${overview()}`
    : title + file + facts + actions;
  $('notes').scrollTop = 0;
  $('bottom').innerHTML = homeBar();
}
function togglePanel() {
  const shown = $('rail').classList.toggle('open');
  q('header .mobile').setAttribute('aria-expanded', String(shown));
  if (shown) q('#rail .tabs button').focus();
  else q('header .mobile').focus();
}
function render(keep = false) {
  const v = s(),
    map = studio(),
    scroll = $('notes').scrollTop;
  document.body.classList.toggle('mapping', map);
  $('studio').hidden = !map;
  $('workspace').hidden = map;
  tab = v.homeTab;
  header();
  q('footer').innerHTML =
    `<span class="truncate" title="${esc(source().path)}">${esc(source().filename)}</span>${btn('refresh', 'Refresh', 'refresh', 'link', 'Refresh map (F5)')}<span class="sp"></span><span id="coords" aria-live="off"></span>`;
  $('gauge')?.remove();
  if (map) {
    $('bottom').replaceChildren();
    $('page').replaceChildren();
    $('notes').replaceChildren();
    $('studio').insertAdjacentHTML('afterbegin', gauge());
    $('studio').append($('rail'));
    $('tools').innerHTML =
      button('location', 'pin', 'Copy coordinates or add a pin at the center (Shift+F10)') +
      '<i class="rule"></i>' +
      button('spawn', 'target', 'Go to spawn') +
      button('fit', 'fit', 'Fit whole map (Home)') +
      '<i class="rule"></i>' +
      button('out', 'minus', 'Zoom out') +
      btn('fill', '100%', '', 'percent', 'Fill view at 100%') +
      button('in', 'plus', 'Zoom in');
    rail();
    results();
    bubble();
    paint();
    q('#stage canvas').focus({ preventScroll: true });
  } else {
    $('rail').replaceChildren();
    $('rail').classList.remove('open');
    $('page').innerHTML =
      gauge() +
      `<div class="plate"><canvas data-action="explore" aria-label="${esc(name())}, map preview"></canvas><div class="legend">${btn('markers', v.mark ? 'Markers on' : 'Markers off', 'layers')}${button('explore', 'expand', 'Explore map')}</div>${searching() && tab !== 1 ? btn('clearQuery', `Chests: ${filtered().length} of ${cache.length}`, 'close', 'filterchip') : ''}</div>`;
    notebook();
    if (keep) $('notes').scrollTop = scroll;
    else $('workspace').scrollTop = 0;
    paint();
  }
}
function region(m) {
  return depths[bands.filter((b) => m.y >= b).length][0];
}
function place(m) {
  return enhanced() ? `Saved map · Tile ${tileText(m)}` : `${region(m)} · ${feetText(m, world)}`;
}
function matched(c, query = s().query) {
  const term = query.trim().toLowerCase();
  return term ? c.items.find((it) => it.name.toLowerCase().includes(term)) : null;
}
function chestLabel(m, match) {
  const it = match || m.items[0];
  const named = m.label && m.label !== m.l.name;
  return `<span class="chestcopy"><span class="chesthead"><b title="${esc(m.label || m.l.name)}">${esc(m.label || m.l.name)}</b>${named ? `<small class="typeTag">${esc(m.l.name)}</small>` : ''}</span><span class="place" title="Tile ${m.x}, ${m.y}">${place(m)}</span><span class="loot ${match ? 'matched' : ''}">${it ? esc(it.name) + (it.count > 1 ? ' × ' + it.count : '') : 'Empty'}</span></span>`;
}
function bubble() {
  const b = $('bubble'),
    m = focused();
  b.hidden = !m;
  if (b.hidden) {
    b.replaceChildren();
    return;
  }
  $('coords').textContent = `Tile ${m.x}, ${m.y}`;
  const match = m.items && matched(m, s().find || s().query);
  const title = m.items ? chestLabel(m, match) : `<span class="pointName"><b>${esc(markerName(m))}</b><small>${place(m)}</small></span>`;
  b.innerHTML = `<div class="row btitle">${m.l ? art(m.l.icon, 26) : icon('pin')}${title}${button('unfocus', 'close', 'Close marker')}</div>`;
  if (!m.l) {
    const edit = m.shared ? '<small>Shared pin</small>' : btn('editPin', m.tile ? 'Add pin' : 'Edit pin', 'pin', 'link');
    b.insertAdjacentHTML('beforeend', `<div class="row pointActions">${btn('copyTile', `Copy ${tileText(m)}`, 'copy', 'link', `Copy tile coordinates ${tileText(m)}`)}${edit}</div>`);
    return;
  }
  if (!m.items && !m.label) {
    b.insertAdjacentHTML(
      'beforeend',
      `<p class="sub detail">Tile ${m.x}, ${m.y}${m.count > 1 ? ' · ' + m.count + ' tiles' : ''}</p>`,
    );
    return;
  }
  const items = m.items
    ?.map(
      (it) =>
        `<div class="row ${it === match ? 'highlight' : ''}"><span>${esc(it.name)}</span><i class="sp"></i><b>× ${it.count}</b></div>`,
    )
    .join('');
  b.insertAdjacentHTML(
    'beforeend',
    `<button data-action="inspect" class="link wide" aria-controls="drawer"><span></span><i class="sp"></i>${icon('chev')}</button><div id="drawer" hidden class="detail" tabindex="0" role="region" aria-label="${m.items ? 'Inventory' : 'Marker details'}">${m.items ? items || 'Empty' : esc(m.label)}</div>`,
  );
  drawState();
}
function drawState() {
  const toggle = q('#bubble [data-action=inspect]'),
    open = s().detail;
  toggle.setAttribute('aria-expanded', String(open));
  toggle.firstElementChild.textContent = open ? 'Collapse' : focused().items ? 'View contents' : 'View details';
  $('drawer').hidden = !open;
}
function toggleDrawer() {
  if (!$('drawer') || $('bubble').hidden) return;
  s().detail = !s().detail;
  drawState();
  paint();
}
function placeBubble(pt, g) {
  const { W, H } = geo,
    b = $('bubble'),
    drawer = $('drawer');
  const margin = 8,
    topLimit = $('results').hidden ? margin : $('results').offsetTop + $('results').offsetHeight + margin;
  const bottom = $('tools').offsetTop - margin,
    gap = pt.r + 18;
  const clamp = (n, min, max) => Math.max(min, Math.min(max, n));
  b.classList.remove('compactPin', 'miniPin');
  const beside = Math.max(pt.x, W - pt.x) - margin - gap;
  b.style.width = (H < 410 && beside >= 234 ? Math.min(304, Math.floor(beside)) : 304) + 'px';
  const width = b.offsetWidth;
  const measure = () =>
    drawer ? b.firstElementChild.offsetHeight + drawer.previousElementSibling.offsetHeight + 2 : b.offsetHeight;
  let header = measure();
  const reserve = drawer ? Math.min(170, Math.max(60, H * 0.25)) : 0;
  const side = beside >= width;
  let left, top, room, ax, ay;
  if (side) {
    if (bottom - topLimit < header + 60) {
      b.classList.add('compactPin', 'miniPin');
      header = measure();
    }
    const right = W - pt.x >= width + gap + margin;
    left = right ? pt.x + gap : pt.x - gap - width;
    top = clamp(pt.y - 38, topLimit, bottom - header - reserve);
    room = bottom - top - header;
    ax = right ? left : left + width;
    ay = clamp(pt.y, top + 12, top + b.firstElementChild.offsetHeight - 10);
  } else {
    left = clamp(pt.x - width / 2, margin, W - width - margin);
    const below = bottom - pt.y - gap >= header + reserve || bottom - pt.y >= pt.y - topLimit;
    const available = below ? bottom - pt.y : pt.y - topLimit;
    let clearance = gap;
    if (available < gap + header + 54) {
      b.classList.add('compactPin');
      header = measure();
      clearance = pt.r + 7;
      if (available < clearance + header + 33) {
        b.classList.add('miniPin');
        header = measure();
        clearance = pt.r + 3;
      }
    }
    room = Math.min(reserve, available - clearance - header);
    top = below ? pt.y + clearance : pt.y - clearance - header - Math.max(0, room);
    top = clamp(top, topLimit, bottom - header);
    ax = clamp(pt.x, left + 12, left + width - 12);
    ay = below ? top : top + header;
  }
  if (drawer) drawer.style.maxHeight = Math.max(0, Math.min(reserve, room, bottom - top - header)) + 'px';
  b.style.left = Math.round(left) + 'px';
  b.style.top = Math.round(top) + 'px';
  if (!side && ay > top) ay = top + b.offsetHeight;
  const angle = Math.atan2(ay - pt.y, ax - pt.x);
  g.save();
  g.beginPath();
  g.moveTo(pt.x + Math.cos(angle) * (pt.r + 1), pt.y + Math.sin(angle) * (pt.r + 1));
  g.lineTo(ax, ay);
  g.strokeStyle = '#18223d';
  g.lineWidth = 4;
  g.stroke();
  g.strokeStyle = '#ffcf60';
  g.lineWidth = 2;
  g.stroke();
  g.restore();
}
function filtered() {
  const term = s().query.trim().toLowerCase();
  const list = cache.filter(
    (c) =>
      (!s().saved || s().saved.has(c)) &&
      (s().type === 'All chests' || c.type === s().type) &&
      (!term || c.l.code?.toLowerCase() === term ||
        [c.label, c.type, place(c), `${c.x}, ${c.y}`, `${c.x},${c.y}`, ...c.items.map((i) => i.name)]
          .join(' ')
          .toLowerCase()
          .includes(term)),
  );
  if (s().sort === 1) list.sort((a, b) => a.y - b.y);
  if (s().sort === 2) list.sort((a, b) => a.type.localeCompare(b.type));
  return list;
}
const noChests = '<p class="empty">No matches. Try another item, location or chest type.</p>';
const chestCount = (list) => `${list.length} of ${cache.length} chests`;
function chestList() {
  const matches = filtered();
  return `<div class="row wrap"><b>${chestCount(matches)}</b><span class="sp"></span>${btn('usefilter', 'Explore matches', 'pin', 'link')}${btn('listExport', 'Export list...', 'export', 'outline')}</div><div class="inventory">${
    matches
      .map((m) => {
        const match = matched(m);
        return `<div class="entry ${m === focused() ? 'selected' : ''}"><details data-cache="${m.id}"><summary>${art(m.l.icon, 23)}${chestLabel(m, match)}</summary><div class="items">${m.items.map((it) => `<span class="${it === match ? 'match' : ''}">${esc(it.name)} × ${it.count}</span>`).join('')}</div></details>${button('locate:' + m.id, 'pin', 'Show ' + (m.label || m.l.name) + ' on map, ' + place(m), 'square locate')}</div>`;
      })
      .join('') || noChests
  }</div>`;
}
function chestRows() {
  if (!$('found')) return;
  const list = filtered(),
    scroll = $('scroll'),
    top = scroll.scrollTop;
  $('found').textContent = chestCount(list);
  scroll.innerHTML =
    list
      .map(
        (m) =>
          `<button data-action="chest:${m.id}" class="chestrow ${m === focused() ? 'selected' : ''}" aria-pressed="${m === focused()}">${art(m.l.icon, 23)}${chestLabel(m, matched(m))}${icon(m === focused() ? 'pin' : 'right')}</button>`,
      )
      .join('') || noChests;
  scroll.scrollTop = top;
  const current = q('#scroll .selected');
  if (current) {
    const el = current.getBoundingClientRect(),
      box = scroll.getBoundingClientRect();
    if (el.top < box.top || el.bottom > box.bottom) scroll.scrollTop += el.top - box.top - 8;
  }
}
function trimSize() {
  const { width, height } = exportBounds(s());
  return dims(width, height) + ' px';
}
function trimInfo() {
  const { start, end } = exportBounds(s());
  return start
    ? `Omit the border hidden by Terraria's ${start === 24 ? 'old' : 'new'} lighting mode: ${start} tiles from the top and left, ${end} from the bottom and right.`
    : 'Keep every tile, or match the border hidden by a legacy Terraria lighting mode. This changes the export area, not brightness.';
}
function trimSection() {
  if (enhanced())
    return `<div class="fixedBounds"><b>${fullSize} px</b>Saved border is fixed. Open a world save to change it.</div>`;
  return `<details class="trim" ${s().trimOpen ? 'open' : ''}><summary>Trim world border <span id="bounds">${trimSize()}</span></summary><div class="row"><label for="trim">Export area</label><select id="trim">${opts(['Full world', 'Old lighting', 'New lighting'], s().crop)}</select></div><p id="trimNote" aria-live="polite">${trimInfo()}</p></details>`;
}
function exportArea(v) {
  if (!studio() || v.format !== 0) return trimSection();
  const canvas = q('#stage canvas');
  const choices = [enhanced() ? 'Saved map' : 'Whole map', `Current view (${dims(canvas.width, canvas.height)} px)`];
  return `<div class="row exportArea"><label for="area">Map area</label><select id="area">${opts(choices, v.currentView ? 1 : 0)}</select></div>` +
    (v.currentView ? '<p class="sub">Current zoom and framing, without controls or previews of hidden markers.</p>' : trimSection());
}
document.addEventListener(
  'toggle',
  (e) => {
    if (e.target.matches('.trim') && e.target.isConnected) s().trimOpen = e.target.open;
  },
  true,
);

function openMap(chests = false) {
  const v = s();
  screen = 'map';
  if (chests) {
    v.rail = 1;
    const matches = filtered();
    clearFind();
    focusMarker(matches.includes(focused()) ? focused() : matches[0]);
  }
  render();
}
function filterLine() {
  const types = new Set(['All chests', ...cache.map((c) => c.type), s().type]);
  return `<select id="chesttype" aria-label="Chest type">${[...types].map((t) => `<option ${s().type === t ? 'selected' : ''}>${esc(t)}</option>`).join('')}</select>`;
}
function pinsPanel(v) {
  const rows = (pins) => pins.map((p, i) => {
    const label = `<span class="truncate"><b title="${esc(p.name)}">${esc(p.name)}</b><small>${region(p)} · ${tileText(p)}</small></span>`;
    const visit = btn((p.shared ? 'sharedPin:' : 'pin:') + i, label, 'pin', 'link');
    const edit = p.shared ? '' : button('editPin:' + i, 'sliders', 'Edit ' + p.name);
    return `<div class="row pinRow">${visit}${edit}</div>`;
  }).join('');
  return `<div class="sidepad"><p class="sub">Hide Pins before exporting visible markers to leave them out. All markers includes every pin in the area.</p>
    ${btn('location', 'Pin map center', 'pin', 'outline wide')}<p class="sub">Or right-click a tile to pin it or copy its coordinates.</p></div>
    <div id="scroll">${v.pins.length ? '<h3 class="caps">My pins</h3>' + rows(v.pins) : ''}
    ${world.pins?.length ? '<h3 class="caps">Shared with me</h3>' + rows(world.pins) : ''}</div>`;
}
function editPin(point) {
  if (s().readOnlyPreferences) return notify('Local settings unavailable. Pins cannot be saved.');
  const index = s().pins.indexOf(point);
  modal(index < 0 ? 'Add pin' : 'Edit pin',
    `<p class="sub">Tile ${tileText(point)} · ${feetText(point, world)}</p>
    <label for="pinName">Pin name</label><input id="pinName" type="text" maxlength="80" required value="${esc(point.name ?? '')}">
    <p id="error" role="alert"></p><p class="hint">${icon('local')}Visible pins can be shared by name and location in Enhanced PNG and HTML.</p>`,
    (index < 0 ? '' : btn('removePin', 'Remove', '', 'link')) + '<i class="sp"></i>' +
    btn('dismiss', 'Cancel', '', 'outline') + btn('savePin', 'Save pin', 'check', 'solid'));
  dialog.dataset.pin = index;
  $('pinName').select();
  $('pinName').focus();
}
function updatePin(remove) {
  const v = s(), index = +dialog.dataset.pin;
  const name = $('pinName').value.trim();
  if (!remove && !name) {
    $('pinName').setCustomValidity('Enter a pin name.');
    $('pinName').reportValidity();
    return;
  }
  const original = v.pins[index] ?? null;
  const { x, y } = original ?? focused();
  const replacement = remove ? null : { x, y, name };
  request('editPin', { key: v.key, index, original, replacement }, (result) => {
    v.pins = result.pins;
    searchResults = findLocations(v.find, world, markers, allPins());
    if (result.conflict) {
      // Keep the typed name and original location, but never retry against a different pin.
      focusMarker({ x, y, tile: true }, false, false);
      dialog.dataset.pin = -1;
      $('dialogTitle').textContent = 'Pin changed in another window';
      $('error').textContent = 'Your edit was not applied. The Pins list has been refreshed. Cancel to review it, or keep this name and location as a separate pin.';
      q('#dialog [data-action=removePin]').remove();
      q('#dialog [data-action=savePin]').textContent = 'Save as new pin';
      $('pinName').focus();
    } else {
      dialog.close();
      focusMarker(v.pins[result.index], false, false);
    }
    if (v.rail !== 1) rail(true);
    refreshPoint();
  });
}
function palette(v) {
  const control = enhanced()
    ? '<span>Terrain colors</span><span class="fixedColor">Original (fixed)</span>'
    : `<label for="tint">Terrain colors</label><select id="tint" title="World colors use Terraria's palette. Only terrain changes, including in exports.">${opts(palettes, v.tint)}</select>`;
  return `<div class="row palette">${control}</div>`;
}
function changeTerrain(tint) {
  request('terrain', { tint }, (pixels) => {
    imgs.delete(world.terrain);
    world.terrain = pixels;
    terrain = image(pixels);
    s().tint = tint;
    remember();
    if ($('tint')) $('tint').value = tint;
    $('picker').querySelector('.pic').style.backgroundImage = `url(${png(pixels)})`;
  });
}
function rail(keep = false) {
  const v = s(),
    legend = v.rail === 0 ? legendLayers(v) : [],
    y = keep ? $('scroll')?.scrollTop || 0 : 0;
  $('rail').innerHTML =
    `<div class="row railhead">${tabs(
      [
        ['Layers', 'layers'],
        ['Chests', 'chest'],
        ['Pins', 'pin'],
      ],
      v.rail,
      'rail',
    )}${button('panel', 'close', 'Close panel', 'square mobile')}</div>` +
    (v.rail === 2 ? pinsPanel(v) : v.rail
      ? `<div class="sidepad"><label class="search chestFilter">${icon('filter')}<input type="search" id="inventorySearch" aria-label="Filter chests and exports" placeholder="Filter by item, name or location" value="${esc(v.query)}"></label><div class="row">${filterLine()}${btn('clearQuery', 'Clear', '', 'link')}</div><p class="sub" id="found"></p></div><div id="scroll"></div><div class="sidepad tail">${btn('listExport', 'Export chest list...', 'export', 'outline wide')}</div>`
      : `<div class="sidepad"><div class="row">${preset()}<button class="square outline global" data-action="global" aria-label="Show markers" aria-pressed="${v.mark}" title="${v.mark ? 'Hide markers' : 'Show markers'}">${icon('layers')}</button></div><div class="row layerline"><span class="caps">Markers</span><span class="sp"></span>${btn('all:1', 'Show all', '', 'link')}<i class="rule"></i>${btn('all:0', 'Hide all', '', 'link')}</div></div>
 <div id="scroll">${categoryNames
   .map((title, j) => {
     const list = legend.filter(l => markerCategory(l) === j);
     if (!list.length) return '';
     const active = list.filter(l => l.visible).length;
     const total = list.reduce((t, l) => t + l.markers.length, 0);
     const representative = list.find(l => l.name === ['Spawn', 'Gold Chest', 'Heart', 'Guide', 'Diamond'][j]) ?? list[0];
     const state = active === list.length ? 'on' : active ? 'mixed' : '';
     return `<div class="group"><div class="row"><button data-action="fold:${j}" class="grouptitle" aria-expanded="${!!v.cats[j]}">${icon(v.cats[j] ? 'chev' : 'right')}${art(representative.icon, 24)}${title}<i class="sp"></i><small>${total}</small></button><button data-action="group:${j}" class="switch ${state}" aria-label="Toggle ${title}" aria-pressed="${state === 'mixed' ? 'mixed' : !!active}"></button></div>${
       v.cats[j]
         ? `<div class="children">${list
             .map((l) => {
               const key = v.labels && l.code ? `<b class="markerKey">${esc(l.code)}</b>` : '';
               const group = !l.code && l.k !== 'pins' ? ` title="${esc(l.group)}"` : '';
               return `<label class="row"${group}>${art(l.icon, 20)}${esc(legendName(l))}<i class="sp"></i>${key}<small>${l.markers.length}</small><input type="checkbox" data-layer="${l.k}" ${l.visible ? 'checked' : ''}></label>`;
             })
             .join('')}</div>`
         : ''
     }</div>`;
   })
   .join('')}</div>
 <div class="sidepad tail appearance"><h3 class="caps">Appearance</h3>${palette(v)}
 <button class="row labelToggle" data-action="labels" role="switch" aria-checked="${v.labels}" aria-label="Marker labels" title="Match map codes to Layers. A count groups nearby markers of the same type. Zoom in to separate them.">Marker labels<i class="sp"></i><span>${v.labels ? 'On' : 'Off'}</span><i class="switch ${v.labels ? 'on' : ''}"></i></button>
 <div class="row"><label for="dim">Dim terrain</label><i class="sp"></i><output id="amount">${v.dim}%</output></div><input type="range" id="dim" value="${v.dim}" step="5" min="0" max="100"><div>Icon size</div><div class="segment">${['Small', 'Medium', 'Large'].map((t, j) => btn('size:' + j, t, '', v.size === j ? 'active' : '')).join('')}</div></div>`);
  if (v.rail === 1) chestRows();
  q('#rail .tabs .active').setAttribute('aria-pressed', 'true');
  q('#rail .segment .active')?.setAttribute('aria-pressed', 'true');
  if (v.rail !== 1) $('scroll').scrollTop = y;
}
const focused = () => s().focus;
const selectedChests = () => searching() ? new Set(filtered()) : null;
function visible(m, visibleChests = selectedChests()) {
  const v = s();
  if (!m.l) return !!m.tile || pinsVisible();
  return v.mark && v.layers[m.k] && (!m.items || !visibleChests || visibleChests.has(m));
}
function focusMarker(m, detail = false, center = true) {
  const v = s();
  v.focus = m ?? null;
  v.detail = detail;
  if (m && center) {
    const r = v.view?.r ?? (geo ? geo.z / geo.fit : 1);
    v.view = { x: m.x + markerOffset(m.footprint, 'w'), y: m.y + markerOffset(m.footprint, 'h'),
      r: Math.min(256, Math.max(4, r)), anchor: detail ? 0.75 : 0.59 };
  }
}
let searchResults = { matches: [] };
const navigationList = () => s().find ? searchResults.matches : searching() ? filtered() : [];
function clearFind() {
  s().find = '';
  searchResults = { matches: [] };
  if ($('mapSearch')) $('mapSearch').value = '';
}
function results() {
  const matches = navigationList(),
    i = matches.indexOf(focused());
  const hidden = focused() && !visible(focused());
  const idle = !s().find && !searching();
  $('results').hidden = idle && s().mark && !hidden;
  if (idle) {
    $('results').innerHTML = hidden
      ? `<b>Hidden marker preview</b>${button('unfocus', 'close', 'Close preview')}`
      : `<b>Markers hidden</b>${btn('revealMarkers', 'Show markers', '', 'link')}`;
    return;
  }
  const count = matches.length ? (i < 0 ? matches.length + (matches.length === 1 ? ' match' : ' matches') : `${i + 1} of ${matches.length}`) : searchResults.error || 'No matches';
  const warning = hidden ? '<span title="Only shown for inspection. Your layer and chest selections have not changed.">Hidden · preview</span>' : '';
  $('results').innerHTML = `${warning}<b>${count}</b>${matches.length > 1 ? button('prev', 'left', 'Previous match') + button('next', 'right', 'Next match') : ''}${button(s().find ? 'clearFind' : 'clearQuery', 'close', 'Clear results')}`;
}
document.addEventListener(
  'toggle',
  (e) => {
    if (!e.target.matches('[data-cache]') || !e.target.open || !e.target.isConnected) return;
    const m = markers[+e.target.dataset.cache];
    clearFind();
    focusMarker(m);
    document.querySelectorAll('.entry').forEach((x) => x.classList.toggle('selected', x.contains(e.target)));
    paint();
  },
  true,
);
let hits = [],
  geo,
  drag,
  pointer;
function paint() {
  if (world) remember();
  const map = studio(),
    c = q(map ? '#stage canvas' : '#page canvas');
  if (!c || !terrain?.naturalWidth) return;
  const rect = c.getBoundingClientRect(),
    d = devicePixelRatio || 1;
  if (!rect.width || !rect.height) return;
  c.width = Math.round(rect.width * d);
  c.height = Math.round(rect.height * d);
  if (map && dialog.open && $('area'))
    $('area').options[1].textContent = `Current view (${dims(c.width, c.height)} px)`;
  const W = c.width / d, H = c.height / d;
  const active = map || tab === 1 ? focused() : null;
  const view = (map || active ? s().view : null) ?? preview;
  geo = viewport(W, H, d, width, height, edge, view, map);
  hits = drawMap(c, d, map, active, view);
}
function drawMap(c, d, map, active, view, exporting = false) {
  const points = [];
  const g = c.getContext('2d');
  g.scale(d, d);
  g.imageSmoothingEnabled = false;
  const v = s(),
    w = width,
    h = height,
    visibleChests = selectedChests();
  const { W, H, fit, z, ox, oy } = geo;
  g.fillStyle = '#0b1525';
  g.fillRect(0, 0, W, H);
  g.beginPath();
  g.rect(ox, oy, w * z, h * z);
  g.clip();
  g.drawImage(terrain, ox, oy, w * z, h * z);
  g.fillStyle = `rgba(0,0,0,${v.dim / 100})`;
  g.fillRect(ox, oy, w * z, h * z);
  const occupied = new Set();
  const labels = v.labels && v.mark ? new MarkerLabels(ox, oy, Math.min(W, ox + w * z), Math.min(H, oy + h * z)) : null;
  function drawPoint(m) {
    const x = ox + (m.x + 0.5 - edge) * z, y = oy + (m.y + 0.5 - edge) * z;
    if (x < 0 || x >= W || y < 0 || y >= H) return;
    if (!m.tile) {
      const box = pinBox(x, y, [16, 20, 24][v.size], Math.max(0, ox), Math.max(0, oy),
        Math.min(W, ox + w * z), Math.min(H, oy + h * z));
      if (!box) return;
      const { left, top, size } = box;
      const im = image(pinIcon), r = size / 2;
      points.push({ m, x: left + r, y: top + r, r: r + 4 });
      labels?.block(left, top, size, size, true);
      if (m === active) {
        g.strokeStyle = '#ffcf60';
        g.lineWidth = 2;
        g.strokeRect(left - 2, top - 2, size + 4, size + 4);
      }
      if (im.naturalWidth) g.drawImage(im, left, top, size, size);
      return;
    }
    points.push({ m, x, y, r: 13 });
    labels?.block(x - 12, y - 12, 24, 24, true);
    g.save();
    g.translate(x, y);
    g.beginPath();
    g.arc(0, 0, 10, 0, Math.PI * 2);
    g.fillStyle = '#162339';
    g.fill();
    g.lineWidth = 2;
    g.strokeStyle = m === active ? '#ffcf60' : '#fff';
    g.stroke();
    g.fillStyle = '#fff';
    g.fillRect(-6, -2, 12, 4);
    g.fillRect(-2, -6, 4, 12);
    g.restore();
  }
  function draw(m) {
    if ((m !== active && !visible(m, visibleChests)) || m.x < edge || m.y < edge || m.x >= edge + w || m.y >= edge + h) return;
    const im = image(m.l.icon);
    if (!im.naturalWidth) return;
    const x = ox + (m.x + markerOffset(m.footprint, 'w') - edge) * z,
      y = oy + (m.y + markerOffset(m.footprint, 'h') - edge) * z;
    const base = m.l.group === 'Ores' ? 17 : m.l.group === 'Gems' ? 18 : m.l.group === 'People' ? 26 : 24;
    const target = base * Math.pow(z, 0.24) * (m === active ? 1.2 : 1);
    const side = Math.max(im.naturalWidth, im.naturalHeight);
    const pixels = markerScale(target * d / side, v.size);
    const size = side * pixels / d;
    const r = Math.max(11, size / 2 + 3);
    if (x < -r || x > W + r || y < -r || y > H + r) return;
    const highlighted = m === active || (m.items && visibleChests !== null);
    if (!highlighted && z < 1.5) {
      const cell = map ? 28 : 82;
      const key = Math.floor(x / cell) + ',' + Math.floor(y / cell);
      if (occupied.has(key)) {
        labels?.add(m.l.code, x, y, 0, 0, false);
        return;
      }
      occupied.add(key);
    }
    if (map && !exporting) points.push({ m, x, y, r });
    g.save();
    g.translate(Math.round(x * d) / d, Math.round(y * d) / d);
    if (highlighted) {
      g.fillStyle = m === active ? '#ffcc6c55' : '#ffda6255';
      g.beginPath();
      g.arc(0, 0, r + 7, 0, 7);
      g.fill();
      g.fillStyle = '#0c2035ef';
      g.strokeStyle = m === active ? '#ffcf60' : '#b2ecff';
      g.lineWidth = 2;
      g.beginPath();
      g.arc(0, 0, r + 1, 0, 7);
      g.fill();
      g.stroke();
    }
    const iw = Math.max(1, Math.round(im.naturalWidth * pixels));
    const ih = Math.max(1, Math.round(im.naturalHeight * pixels));
    if (labels) {
      const halo = highlighted ? r + 2 : 0;
      labels.add(m.l.code, x, y, Math.max(halo, iw / (2 * d)), Math.max(halo, ih / (2 * d)), true, m === active);
    }
    g.drawImage(im, -Math.floor(iw / 2) / d, -Math.floor(ih / 2) / d, iw / d, ih / d);
    g.restore();
  }
  paintOrder.forEach((m) => {
    if (m !== active) draw(m);
  });
  if (active?.l) draw(active);
  if (pinsVisible()) {
    for (const p of allPins()) if (p !== active) drawPoint(p);
  }
  if (exporting) {
    labels?.draw(g);
    return;
  }
  if (map && active && !active.l) drawPoint(active);
  const pt = points.find((p) => p.m === active);
  const onScreen = pt && pt.x >= 0 && pt.x <= W && pt.y >= 0 && pt.y <= H;
  alignDepth(edge, edge + h, (H / 2 - oy) / z + edge, H / z, onScreen ? active.y : view.target);
  if (!map) {
    labels?.draw(g, c.parentElement.querySelectorAll('.legend, .filterchip'));
    return points;
  }
  const b = $('bubble');
  b.hidden = !onScreen;
  if (!b.hidden) {
    placeBubble(pt, g);
  }
  q('.percent').textContent = Math.round((100 * z) / fit) + '%';
  const dist = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000].filter((n) => (n * z) / 2 < Math.min(106, W / 4)).pop() || 1;
  $('ruler').style.width = (dist * z) / 2 + 'px';
  $('ruler').textContent = dist + ' ft';
  labels?.draw(g, document.querySelectorAll('#tools, #ruler, #results, #bubble'));
  updateCoordinates();
  return points;
}
function updateCoordinates() {
  if (!geo || !studio()) return;
  if (!pointer) {
    const m = focused();
    $('coords').textContent = m && !$('bubble').hidden ? `Tile ${m.x}, ${m.y}` : '';
    return;
  }
  const tile = tileAt(geo, pointer.x, pointer.y, width, height);
  $('coords').textContent = tile ? `Tile ${tile.x}, ${tile.y}` : '';
}
function move(dx, dy, factor = 1, x = geo.W / 2, y = geo.H / 2) {
  const { W, H, z, ox, oy, fit, whole, edge } = geo,
    r = Math.max((whole * 0.25) / fit, Math.min(256, (z * factor) / fit));
  s().view = {
    x: edge + (x - ox) / z + (W / 2 - x - dx) / (r * fit),
    y: edge + (y - oy) / z + (H / 2 - y - dy) / (r * fit),
    r,
  };
  paint();
}
function bind() {
  const c = q('#stage canvas'),
    tip = $('tip');
  function watchDensity() {
    const d = devicePixelRatio || 1;
    document.documentElement.style.setProperty('--sprite-step', `${16 / d}px`);
    matchMedia(`(resolution: ${d}dppx)`).addEventListener('change', watchDensity, { once: true });
    schedulePaint();
  }
  watchDensity();
  const hit = (x, y) => {
    if (!geo || !tileAt(geo, x, y, width, height)) return;
    return hits
      .map((p) => ({ ...p, d: Math.hypot(p.x - x, p.y - y) }))
      .filter((p) => p.d <= p.r + 2)
      .sort((a, b) => a.d - b.d || Number(!!a.m.l) - Number(!!b.m.l))[0]?.m;
  };
  c.oncontextmenu = (e) => {
    e.preventDefault();
    if (geo) chooseTile(e.offsetX, e.offsetY);
  };
  c.onpointerdown = (e) => {
    if (e.button !== 0) return;
    c.setPointerCapture(e.pointerId);
    drag = { x: e.offsetX, y: e.offsetY, moved: false };
    tip.hidden = true;
  };
  c.onpointermove = (e) => {
    const x = e.offsetX,
      y = e.offsetY;
    pointer = { x, y };
    if (drag) {
      if (!drag.moved && Math.hypot(x - drag.x, y - drag.y) < 3) return;
      move(x - drag.x, y - drag.y);
      drag = { x, y, moved: true };
      return;
    }
    if (!geo) return;
    const m = hit(x, y);
    updateCoordinates();
    c.style.cursor = m ? 'pointer' : 'grab';
    tip.hidden = !m || m === focused();
    if (!tip.hidden) {
      tip.textContent = m.items ? `${m.label || m.l.name}: ${place(m)}` : markerName(m);
      tip.style.left = Math.min(geo.W - tip.offsetWidth - 8, x + 14) + 'px';
      tip.style.top = Math.max(6, y - 42) + 'px';
    }
  };
  c.onpointerup = (e) => {
    if (drag && !drag.moved) {
      focusMarker(hit(e.offsetX, e.offsetY), false, false);
      refreshPoint();
    }
    drag = null;
  };
  c.onlostpointercapture = () => (drag = null);
  c.onpointerleave = () => {
    pointer = null;
    tip.hidden = true;
    updateCoordinates();
  };
  c.onwheel = (e) => {
    e.preventDefault();
    tip.hidden = true;
    if (geo) move(0, 0, Math.exp(-e.deltaY * 0.0016), e.offsetX, e.offsetY);
  };
  c.ondblclick = (e) => move(0, 0, 2, e.offsetX, e.offsetY);
  c.onkeydown = (e) => {
    const k = e.key;
    if ((k === 'F10' && e.shiftKey) || k === 'ContextMenu') action('location');
    else if (k === '[' || k === ']') {
      const list = hits
        .filter((p) => p.x >= 0 && p.x <= geo.W && p.y >= 0 && p.y <= geo.H)
        .map((p) => p.m)
        .sort((a, b) => a.y - b.y || a.x - b.x);
      if (!list.length) {
        notify('No visible markers. Zoom out or turn on more layers.');
        return;
      }
      const n = list.indexOf(focused());
      focusMarker(
        list[((n < 0 && k === '[' ? 0 : n) + (k === ']' ? 1 : -1) + list.length) % list.length],
        false,
        false,
      );
      refreshPoint();
    } else if (k === 'Enter' && focused() && !$('bubble').hidden) action('inspect');
    else if (k === 'Home') action('fit');
    else if (k === '+' || k === '=') action('in');
    else if (k === '-') action('out');
    else if (k.startsWith('Arrow'))
      move(k === 'ArrowLeft' ? 48 : k === 'ArrowRight' ? -48 : 0, k === 'ArrowUp' ? 48 : k === 'ArrowDown' ? -48 : 0);
    else return;
    e.preventDefault();
  };
  window.addEventListener('resize', () => {
    pointer = null;
    tip.hidden = true;
    paint();
  });
}
function chooseTile(x, y) {
  const tile = tileAt(geo, x, y, width, height);
  if (!tile) return notify('Choose a tile inside the map.');
  focusMarker({ ...tile, tile: true }, false, false);
  refreshPoint();
  q('#bubble [data-action=copyTile]').focus({ preventScroll: true });
}
function refreshPoint() {
  $('tip').hidden = true;
  results();
  bubble();
  chestRows();
  paint();
}
function visit(m, open = false) {
  focusMarker(m, open);
  refreshPoint();
  if ($('rail').classList.contains('open')) togglePanel();
}
function changeFilter() {
  clearFind();
  focusMarker(searching() ? filtered()[0] : null);
  if (studio()) refreshPoint();
  else {
    if ($('matches')) $('matches').innerHTML = chestList();
    $('bottom').innerHTML = homeBar();
    paint();
  }
}
function editLayers() {
  const v = s();
  v.custom = true;
  v.mark = true;
  if (focused() && !visible(focused())) focusMarker(null);
  rail(true);
  refreshPoint();
}
function exportDialog() {
  const v = s(), f = v.format;
  const menu = formats
    .map(
      (t, j) =>
        `<label class="option ${f === j ? 'checked' : ''}">${icon(['image', 'layers', 'html'][j])}<span><strong>${t}</strong><small>${formatHelp[j]}</small></span><input name="format" type="radio" value="${j}" ${f === j ? 'checked' : ''}></label>`,
    )
    .join('');
  const title = `<div class="exportintro row" style="background-image:url(${png(world.terrain)})"><span><b>${esc(source().filename)}</b><small>${enhanced() ? 'Enhanced PNG' : 'World save'} &middot; ${fullSize} tiles</small></span></div>`;
  const path = esc(outputPath(v));
  modal(
    'Export map',
    `<div id="exportBody">${title}${menu}${sharing(v)}${exportArea(v)}</div>
     <div class="savefields"><label for="destination">Save as</label><div class="row"><input type="text" id="destination" value="${path}" title="${path}" autocomplete="off" spellcheck="false" aria-describedby="error" placeholder="Full path including file name">${btn('saveAs', 'Browse...', 'folder', 'outline')}</div><p id="error" role="alert"></p></div>`,
    `<i class="sp"></i>${btn('dismiss', 'Cancel', '', 'outline')}${btn('save', f === 2 ? 'Export HTML' : 'Export PNG', 'export', 'solid')}`,
  );
  q('dialog .bar .sp').insertAdjacentHTML('afterend', themeButton());
  $('destination').scrollLeft = $('destination').scrollWidth;
}
function action(value) {
  const [a, param] = value.split(':'),
    i = Number(param),
    v = s(),
    w = source();
  switch (a) {
    case 'refresh':
      request('refresh', {}, (data) => {
        const same = data.key === v.key;
        load(data);
        if (!data.warning) notify(same ? 'Map refreshed' : 'Different map loaded. Using its own preferences.');
      });
      break;
    case 'open':
      refreshCatalog();
      break;
    case 'browse':
      request('browse', {}, load);
      break;
    case 'path':
      showPath($('manualPath').hidden);
      break;
    case 'openPath':
      openFile($('openPath').value);
      break;
    case 'clearFiles':
      filterBy = 0;
      search = '';
      catalog();
      break;
    case 'depth':
      goDepth(i);
      break;
    case 'locate': {
      const m = markers[i];
      clearFind();
      focusMarker(m, true);
      v.rail = 1;
      openMap();
      break;
    }
    case 'select':
      openFile(library[i].path);
      break;
    case 'favorite':
      request('favorite', { favorite: !w.fav }, () => {
        w.fav = !w.fav;
        render(true);
      });
      break;
    case 'details':
      fileDetails(w);
      break;
    case 'settings':
      modal(
        'Settings',
        `<div class="editrow"><label for="defaultPre">Starting layer preset</label><select id="defaultPre">${opts(presets, defaultPreset)}</select></div><p class="sub">Sets the markers, dimming and icon size for new worlds opened in this session. Each open map keeps its own changes.</p><details class="tight"><summary>Library locations</summary><p class="sub">Documents, synced Steam folders and recently opened files. Steam discovery is local only.</p></details><h3>Classic tools</h3><p class="sub">Open the previous interface for named configurations, custom marker artwork, advanced rendering or world information without drawing a map.</p>`,
        btn('classic', 'Classic tools...', 'gear', 'outline') +
          btn('dismiss', 'Cancel', '', 'outline') +
          btn('settingsSave', 'Save settings', 'check', 'solid'),
      );
      break;
    case 'settingsSave':
      defaultPreset = +$('defaultPre').value;
      dialog.close();
      notify('Starting layer preset saved for this session');
      break;
    case 'help':
      modal(
        'World library',
        `<p>Press Ctrl+O to paste a path. Use Refresh (F5) to reload a save without losing your view. Layers, appearance, location and pins are remembered locally for each file.</p>
         <br><p>Choose a depth or select Explore map. Scroll to zoom, drag to pan or press Home to fit the map. Click the zoom percentage to fill the view. Use [ and ] to cycle visible markers and Enter to inspect one.</p>
         <br><p>Press / to find a marker, item, name or pin. Try Life Crystal, AMY or Gold Ore. Enter and Shift+Enter cycle matches. Search previews hidden results without changing layers. Use Chests to filter the map and exports.</p>
         <br><p>Jump to a tile (200,300) or feet from center and surface (120 E 40 below). Right-click the map or press Shift+F10 at the center to copy coordinates or add a pin. Manage your pins under Pins. Shared pins are read-only.</p>
         <br><p>Show or hide Pins under Layers &gt; Map references. Standard PNG draws icons only. Enhanced PNG and HTML share included pin names and locations.</p>
         <br><p>In Explore, choose Standard PNG and Current view to save this framing without controls.</p>
         <br><p>In <b>Layers &gt; Appearance</b>, change terrain colors without recoloring markers. Turn on <b>Marker labels</b> to match icons to layer codes. AMY is Amethyst, AMB is Amber. A count groups nearby markers of one type. Zoom in to see more labels.</p>
         <br><p>Any image viewer shows your MoreTerra Enhanced PNG. Reopen it here to edit markers and labels or create offline HTML. Saved terrain colors are fixed.</p>
         <br><div class="hint">${icon('info')}Visible markers uses the layers and chest filters active when Export opened. All markers includes hidden markers. No markers saves terrain only. Included containers share full inventories, and signs share their text.</div>`,
        btn('dismiss', 'Got it', '', 'solid'),
      );
      break;
    case 'tab':
      tab = v.homeTab = i;
      notebook();
      paint();
      $('notes').focus({ preventScroll: true });
      if (innerWidth <= 850) $('notebook').scrollIntoView({ block: 'nearest' });
      break;
    case 'copy':
      request('copy', {}, () => notify('Seed copied'));
      break;
    case 'location':
      if ($('rail').classList.contains('open')) togglePanel();
      if (geo) chooseTile(geo.W / 2, geo.H / 2);
      break;
    case 'copyTile': {
      const { x, y } = focused();
      request('copyTile', { x, y }, () => notify(`Copied ${x}, ${y}`));
      break;
    }
    case 'pin':
    case 'sharedPin':
      clearFind();
      focusMarker(a === 'pin' ? v.pins[i] : world.pins[i]);
      refreshPoint();
      if ($('rail').classList.contains('open')) togglePanel();
      break;
    case 'editPin':
      editPin(param == null ? focused() : v.pins[i]);
      break;
    case 'removePin':
    case 'savePin':
      updatePin(a === 'removePin');
      break;

    case 'listExport':
      modal(
        'Export chest list',
        `<p class="sub">${filtered().length} matching chests · Includes item names, quantities and tile coordinates.</p><div class="row editrow">Format<select id="listformat" aria-label="List format"><option>CSV</option><option>XML</option><option>TXT</option></select></div>`,
        btn('dismiss', 'Cancel', '', 'outline') + btn('saveList', 'Export list', 'export', 'solid'),
      );
      break;
    case 'saveList':
      request('list', { format: $('listformat').value.toLowerCase(), chests: filtered().map(m => m.inventoryId) }, (path) => {
        if (path) saveResult('Chest list', path);
      });
      break;

    case 'theme':
      themeChange();
      break;
    case 'dismiss':
      dialog.close();
      break;
    case 'home':
      dialog.close();
      screen = 'library';
      render();
      q('#bottom [data-action=explore]').focus({ preventScroll: true });
      break;
    case 'explore':
      openMap();
      break;
    case 'edit':
      v.rail = 0;
      openMap();
      if (innerWidth <= 890) action('panel');
      break;
    case 'revealMarkers':
      v.mark = true;
      rail(true);
      refreshPoint();
      break;
    case 'usefilter':
      if (!filtered().length) {
        notify('Change your search to find a chest.');
        break;
      }
      openMap(true);
      break;
    case 'panel':
      togglePanel();
      break;
    case 'rail':
      v.rail = i;
      rail();
      break;
    case 'fold':
      v.cats[i] = !v.cats[i];
      rail(true);
      break;
    case 'group': {
      const list = legendLayers(v).filter(l => markerCategory(l) === i);
      const on = list.some(l => !l.visible);
      for (const l of list) setLayer(v, l.k, on);
      editLayers();
      break;
    }
    case 'all':
      v.layerChoices[pinsKey] = !!i;
      v.layers.fill(!!i);
      editLayers();
      break;
    case 'size':
      v.size = i;
      v.custom = true;
      rail(true);
      paint();
      break;
    case 'labels':
      v.labels = !v.labels;
      rail(true);
      paint();
      break;
    case 'markers':
      v.mark = !v.mark;
      render(true);
      break;
    case 'global':
      v.mark = !v.mark;
      if (!v.mark && !focused()?.tile) focusMarker(null);
      rail(true);
      refreshPoint();
      break;
    case 'unfocus':
      focusMarker(null);
      refreshPoint();
      break;
    case 'inspect':
      toggleDrawer();
      break;
    case 'next':
    case 'prev': {
      const list = navigationList();
      if (!list.length) break;
      const k = list.indexOf(focused());
      const index = a === 'next' ? k + 1 : Math.max(0, k) - 1;
      visit(list[(index + list.length) % list.length]);
      break;
    }
    case 'chest':
      clearFind();
      visit(markers[i], true);
      break;
    case 'clearFind':
      clearFind();
      focusMarker(null);
      refreshPoint();
      break;
    case 'clearQuery':
      v.saved = null;
      v.query = '';
      v.type = 'All chests';
      if (!studio()) {
        render(true);
        break;
      }
      if ($('inventorySearch')) $('inventorySearch').value = '';
      if ($('chesttype')) $('chesttype').selectedIndex = 0;
      changeFilter();
      break;
    case 'fit':
    case 'fill':
      v.view = { x: edge + width / 2, y: edge + height / 2, r: 1, whole: a === 'fit' };
      focusMarker(null);
      refreshPoint();
      break;
    case 'in':
    case 'out':
      move(0, 0, a === 'in' ? 1.4 : 1 / 1.4);
      break;
    case 'spawn': {
      const m = markers.find((m) => m.l.name === 'Spawn');
      if (!m) {
        notify('Spawn is not included in this map.');
        break;
      }
      clearFind();
      focusMarker(m);
      v.view = preview;
      refreshPoint();
      break;
    }
    case 'direct':
    case 'export':
      v.currentView = false;
      v.format = a === 'direct' ? 2 : lastMapFormat;
      beginExport(v);
      exportDialog();
      break;
    case 'save':
      writeMap(v, $('destination').value.trim());
      break;
    case 'saveAs':
      request('saveAs', { path: $('destination').value.trim(), format: v.format }, (path) => {
        if (!path) return;
        const field = $('destination');
        field.value = path;
        editDestination(v, path);
        field.scrollLeft = field.scrollWidth;
      });
      break;
    case 'classic':
      dialog.close();
      request('classic', {}, (files) => {
        setFiles(files);
        if (!world) catalog();
      });
      break;
  }
}
document.addEventListener('click', (e) => {
  const b = e.target.closest('[data-action]');
  if (b) {
    const a = b.dataset.action;
    e.preventDefault();
    if (a === 'coffee') {
      if (showCoffee && e.isTrusted) request('coffee');
      return;
    }
    action(a);
    if (!b.isConnected && !dialog.open && document.activeElement === document.body)
      document.querySelector(`[data-action="${a}"]`)?.focus({ preventScroll: true });
  }
});
document.addEventListener('input', (e) => {
  const t = e.target,
    v = s();
  if (t.id === 'filesearch') {
    search = t.value;
    $('pathResult').textContent = '';
    fileList();
  }
  if (t.id === 'openPath') $('pathResult').textContent = '';
  if (t.id === 'sourceFilter') {
    filterBy = +t.value;
    fileList();
  }
  if (t.id === 'pinName') t.setCustomValidity('');
  if (t.id === 'mapSearch') {
    v.find = t.value.trim();
    searchResults = findLocations(v.find, world, markers, allPins());
    focusMarker(searchResults.matches[0]);
    refreshPoint();
  }
  if (t.id === 'inventorySearch') {
    v.saved = null;
    v.query = t.value;
    changeFilter();
  }
  if (t.id === 'dim') {
    v.dim = +t.value;
    v.custom = true;
    $('amount').textContent = v.dim + '%';
    q('.presetrow').outerHTML = preset();
    paint();
  }
  if (t.id === 'destination') editDestination(v, t.value);
});
document.addEventListener('change', (e) => {
  const t = e.target,
    v = s();
  const focusId = t.id,
    layer = t.dataset.layer;
  if (t.id === 'preset' && +t.value !== 4) {
    applyPreset(v, +t.value);
    if (focused() && !visible(focused())) focusMarker(null);
    if (studio()) {
      rail();
      refreshPoint();
    } else render(true);
  }
  if (t.name === 'format' || t.id === 'area') {
    if (t.id === 'area') v.currentView = t.value === '1';
    else v.format = +t.value;
    const top = dialog.scrollTop,
      bodyTop = $('exportBody').scrollTop;
    exportDialog();
    dialog.scrollTop = top;
    $('exportBody').scrollTop = bodyTop;
    (t.id === 'area' ? $('area') : q('input[name="format"]:checked')).focus({ preventScroll: true });
  }
  if (t.name === 'scope') {
    v.scope = +t.value;
    q('.sharing').outerHTML = sharing(v);
    q('input[name="scope"]:checked').focus({ preventScroll: true });
  }
  if (t.hasAttribute('data-layer')) {
    setLayer(v, layer, t.checked);
    editLayers();
  }
  if (t.id === 'tint') {
    const tint = +t.value;
    t.value = v.tint;
    changeTerrain(tint);
  }
  if (t.id === 'trim') {
    v.crop = +t.value;
    v.trimOpen = true;
    $('bounds').textContent = trimSize();
    $('trimNote').textContent = trimInfo();
    if (v.format) q('.sharing').outerHTML = sharing(v);
    q('.trim').scrollIntoView({ block: 'nearest' });
  }
  if (t.id === 'chesttype') {
    v.saved = null;
    v.type = t.value;
    changeFilter();
  }
  if (t.id === 'sort') {
    v.sort = +t.value;
    $('matches').innerHTML = chestList();
  }
  if (!t.isConnected && !dialog.open)
    (focusId ? $(focusId) : q(`[data-layer="${layer}"]`))?.focus({ preventScroll: true });
});
document.addEventListener('keydown', (e) => {
  if (e.target.id === 'pinName' && e.key === 'Enter' && !e.isComposing) {
    e.preventDefault();
    action('savePin');
    return;
  }
  if (dialog.open || pending || !world) return;
  if (e.key === 'F5') {
    e.preventDefault();
    action('refresh');
    return;
  }
  if (studio() && e.key === '/' && !e.target.matches('input,select')) {
    e.preventDefault();
    $('mapSearch').focus();
    $('mapSearch').select();
    return;
  }
  if (e.key === 'Enter' && e.target.id === 'mapSearch' && (s().find || searching()) && !e.isComposing) {
    action(e.shiftKey ? 'prev' : 'next');
    return;
  }
  if (e.key !== 'Escape') return;
  if (!studio() && tab) action('tab:0');
  else if (studio()) {
    if ($('rail').classList.contains('open')) action('panel');
    else if (s().detail && !$('bubble').hidden && $('drawer')) {
      toggleDrawer();
      q('#bubble [data-action=inspect]').focus();
    } else if (s().find) action('clearFind');
    else if (searching()) action('clearQuery');
    else if (focused()) action('unfocus');
    else action('home');
  }
});
let pending,
  world,
  current = {},
  library = [],
  selectedFile,
  info,
  terrain,
  preview,
  width,
  height,
  edge,
  fullSize;
let markers = [],
  cache = [],
  paintOrder = [],
  bands = [];
const source = () => selectedFile,
  enhanced = () => source()?.kind === 3;
const sessions = new Map();
let lastState;
function remember() {
  const v = s();
  if (!v.key || v.readOnlyPreferences) return;
  const { pre, custom, mark, dim, size, tint, labels, view } = v;
  const layers = v.layerChoices;
  world.layers.forEach((l, i) => layers[l.name] = v.layers[i]);
  const state = { layers, pre, custom, mark, dim, size, tint, labels, view };
  const serialized = JSON.stringify(state);
  if (serialized === lastState) return;
  lastState = serialized;
  window.chrome.webview.postMessage({ action: 'preferences', key: v.key, state });
}

function request(action, data = {}, done = () => {}) {
  if (pending) return;
  pending = done;
  const wait = $('loading');
  wait.textContent =
    { open: 'Reading map...', refresh: 'Refreshing map...', export: 'Writing map...', library: 'Finding worlds...', terrain: 'Applying terrain colors...' }[
      action
    ] || 'Working...';
  if (action !== 'coffee') wait.showModal();
  window.chrome.webview.postMessage({ action, ...data });
}
window.chrome.webview.addEventListener('message', ({ data }) => {
  if (data.warning) return notify(data.warning);
  const done = pending;
  pending = null;
  $('loading').close();
  if (data.error) {
    const error = dialog.open ? dialog.querySelector('#pathResult, #error') : !world && $('pathResult');
    if (error) {
      error.className = 'pathError';
      error.textContent = data.error;
    } else modal('MoreTerra', `<p>${esc(data.error)}</p>`, btn('dismiss', 'Close', '', 'outline'));
    return;
  }
  done(data.response);
});
function setFiles(files) {
  const stamp = (value) =>
    value ? new Date(value).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' }) : 'Not recorded';
  library = files.map((w, id) => {
    const kind = w.source === sources[3] ? 3 : w.backup ? 2 : w.source.startsWith('Steam') ? 1 : 0;
    const origin = (w.backup ? 'Backup · ' : '') + (w.source === 'File' ? 'Local file' : w.source);
    return {
      ...w,
      id,
      kind,
      origin,
      filename: w.path.split('\\').pop(),
      fav: !!w.favorite,
      mode: w.difficulty,
      revision: w.modified,
      modified: stamp(w.modified),
      opened: stamp(w.opened),
    };
  });
}
function refreshCatalog(pathFocus = false) {
  request('library', {}, (data) => {
    setFiles(data.files);
    showCoffee = data.showCoffee;
    lastMapFormat = data.lastMapFormat;
    document.documentElement.classList.toggle('dark', data.dark);
    if (!world) {
      $('topbar').innerHTML =
        `<div class="brand row">${insignia}MoreTerra</div><i class="sp"></i>${themeButton()}${button('settings', 'gear', 'Settings')}`;
    }
    catalog(pathFocus);
  });
}
function openFile(path) {
  request('open', { path }, load);
}
function writeMap(v, destination) {
  const scope = v.format ? v.scope : 0;
  const layers = selection.layers.filter(l => l.visible).map(l => l.k === 'pins' ? pinsKey : l.name);
  const pins = scope === 2 || (scope === 0 && layers.includes(pinsKey));
  const options = {
    format: v.format,
    trim: v.crop,
    layers,
    dim: v.dim,
    size: v.size,
    labels: v.labels,
    scope,
    personalPins: pins && !viewOnly(v) ? selection.personal : null,
    chests: scope === 0 && (selection.chests || cache.some(m => !m.items.length))
      ? Array.from(selection.chests ?? cache, m => m.inventoryId) : null,
    items: null,
  };
  if (viewOnly(v)) {
    if (!geo || [...imgs.values()].some((img) => !img.naturalWidth)) {
      $('error').textContent = 'The map is not ready. Wait for it to finish loading.';
      return;
    }
    const canvas = q('#stage canvas').cloneNode();
    const selected = focused();
    drawMap(canvas, devicePixelRatio || 1, true, selected?.l && visible(selected) ? selected : null, v.view, true);
    const pixels = canvas.toDataURL('image/png').split(',')[1];
    if (!pixels) {
      $('error').textContent = 'Could not encode this view. Try a smaller window.';
      return;
    }
    options.currentView = pixels;
    options.trim = 0;
  }
  request('export', { path: destination, options }, (path) => {
    if (!path) return;
    lastMapFormat = options.format;
    v.paths[pathKey(v)] = path;
    saveResult(formats[v.format], path);
  });
}
let frame;
function schedulePaint() {
  if (!frame)
    frame = requestAnimationFrame(() => {
      frame = null;
      paint();
    });
}
function load(data) {
  if (!data) return;
  const previous = current.key === data.key ? focused() : null;
  if (world) {
    sessions.set(current.key, { ...current, saved: !!current.saved, focus: null });
  }
  setFiles(data.files);
  selectedFile = library.find((w) => w.path === data.selected.path);
  world = data.map;
  // Old PNGs can contain border-only markers outside the saved terrain.
  if (world.crop) {
    for (const l of world.layers) l.markers = l.markers.filter(m => m.clipped == null);
    world.layers = world.layers.filter(l => l.markers.length);
  }
  for (const pin of world.pins ?? []) pin.shared = true;
  info = data.info;
  edge = world.crop;
  const loss = edge ? edge * 2 + 1 : 0;
  width = world.width - loss;
  height = world.height - loss;
  fullSize = dims(width, height);
  imgs.clear();
  image(pinIcon);
  terrain = image(world.terrain);
  markers = [];
  cache = [];
  const byGroup = new Map(['Containers', 'People', 'Objects', 'Gems', 'Ores'].map((g) => [g, []]));
  world.layers.forEach((l, k) => {
    image(l.icon);
    if (!byGroup.has(l.group)) byGroup.set(l.group, []);
    for (const m of l.markers) {
      Object.assign(m, { k, l, type: l.name, id: markers.length });
      markers.push(m);
      byGroup.get(l.group).push(m);
      if (m.items) {
        // Index the original inventories before sorting. Containers can share a tile.
        m.inventoryId = cache.length;
        cache.push(m);
      }
    }
  });
  cache.sort((a, b) => a.x - b.x || a.y - b.y);
  preview = spawnView(markers.find((m) => m.l.name === 'Spawn'), width, height, edge, world.surface);
  const groups = [...byGroup.keys()];
  paintOrder = ['People', 'Containers', ...groups.slice(2)].flatMap((group) => byGroup.get(group));
  const prefs = data.preferences;
  const prior = sessions.get(data.key);
  if (prior && prefs) {
    current = { ...prior, detail: false };
  } else {
    current = {
      key: data.key,
      pins: [],
      focus: null,
      find: '',
      detail: false,
      rail: 0,
      view: null,
      tint: 0,
      labels: !!world.labels,
      homeTab: 0,
      query: '',
      type: prior?.type ?? 'All chests',
      sort: 0,
      crop: 0,
      paths: {},
      suggestedBase: data.suggestedBase,
    };
    applyPreset(current, defaultPreset);
    if (enhanced()) {
      current.layerChoices[pinsKey] = true;
      current.layers = world.layers.map((l) => l.visible);
      current.dim = world.dim;
      current.size = world.size;
      current.custom = true;
      current.saved = !!(world.selectedChests || world.chestFilter);
    }
  }
  current.readOnlyPreferences = !!data.warning;
  if (prefs) {
    const { layers, ...rest } = prefs;
    Object.assign(current, rest);
    const defaults = {};
    applyPreset(defaults, current.pre);
    // Older preferences don't have a Pins entry. Keep the preset's choice until edited.
    current.layerChoices = Object.assign(defaults.layerChoices, layers);
    current.layers = world.layers.map((l, k) =>
      current.layerChoices[l.name] ?? (current.custom ? enhanced() && l.visible : defaults.layers[k]));
    if (enhanced()) current.tint = 0;
  }
  if (current.saved) {
    const positions = world.selectedChests && new Set(world.selectedChests.map(p => p.join(',')));
    const items = world.chestFilter && new Set(world.chestFilter);
    const matches = cache.filter(m => (!positions || positions.has(`${m.x},${m.y}`)) &&
      (!items || m.items.some(i => items.has(i.name))));
    current.saved = matches.length === cache.length ? null : new Set(matches);
  }
  configureDepth();
  searchResults = findLocations(current.find, world, markers, allPins());
  if (previous) {
    const candidates = current.find ? searchResults.matches : previous.l ? markers : allPins();
    const match = candidates.find((m) => m.x === previous.x && m.y === previous.y &&
      m.l?.name === previous.l?.name && m.name === previous.name && m.shared === previous.shared);
    focusMarker(match, false, false);
  }
  dialog.close();
  filterBy = 0;
  search = '';
  geo = null;
  hits = [];
  drag = null;
  pointer = null;
  lastState = null;
  render();
  if (data.warning || data.compatibilityWarning) {
    const settings = data.warning ? `<p>${esc(data.warning)} Changes will not be saved for this map.</p>` : '';
    const skipped = data.compatibilityWarning ? `<p>${esc(data.compatibilityWarning)}</p>` : '';
    modal(skipped ? 'Some map data was skipped' : 'Local settings unavailable', skipped + settings);
  }
  if (!studio()) $('picker').focus({ preventScroll: true });
}
function configureDepth() {
  const surface = world.surface,
    rock = info?.rockLayer || surface + height * 0.15;
  const bottom = edge + height;
  const under = Math.max(rock + height * 0.1, bottom - Math.min(200, height * 0.18));
  const targets = [
    edge + (surface - edge) * 0.32,
    surface,
    (surface + rock) / 2,
    (rock + under) / 2,
    (under + bottom) / 2,
  ];
  const step = height * 0.11;
  bands = [surface * 0.6, (surface + targets[2]) / 2, rock, under].map((y, i) =>
    Math.max(edge + step * (i + 1), Math.min(bottom - step * (4 - i), y)),
  );
  for (let i = 1; i < 4; i++) bands[i] = Math.max(bands[i], bands[i - 1] + step);
  depths.forEach((band, i) => {
    const y = (band[1] = Math.round(Math.max(edge, Math.min(bottom - 1, targets[i]))));
    const ft = Math.round((y - surface) * 2);
    band[2] = `${Math.abs(ft)} ft${ft < 0 ? ' above' : ft ? ' below' : ''}`;
  });
}
function thumb(w) {
  return w.path === source()?.path
    ? `<span class="pic" style="background-image:url(${png(world.terrain)})"></span>`
    : `<span class="pic">${w.kind === 3 ? insignia : glyph(w.evil ? 'evil' : 'size', w)}</span>`;
}
function fileDetails(w) {
  const fields = [
    ['File', w.filename],
    ['Source', w.origin],
    ['Location', w.path],
    ['Last opened', w.opened],
    ['Modified', w.modified],
    ['Created', info?.created],
    ['Last played', info?.lastPlayed],
    ['File version', info?.releaseNumber],
    [enhanced() ? 'Saved image' : 'Map bounds', fullSize + (enhanced() ? ' px' : ' tiles')],
  ];
  modal(
    'File details',
    `<div class="summary">${fields
      .filter(([, v]) => v != null)
      .map(([k, v]) => row(k, esc(v)))
      .join('')}</div><p class="hint">${icon('info')}Press F5 to refresh from disk. The source is never modified.</p>`,
    btn('dismiss', 'Close', '', 'outline'),
  );
}
function summary(w) {
  if (tab === 2) {
    const groups = [
      ['Bosses and pillars', info.bosses],
      ['NPCs rescued', info.rescued],
      ['Modifiers', info.modifiers],
      ['Pet licenses', info.pets],
      ['Town slimes', info.townSlimes],
    ];
    const ores = [
      ['Basic ores', info.basic],
      ['Hardmode ores', info.hard],
    ].filter(([, v]) => v?.length);
    return `<div class="chapter">${info.incomplete ? '<p>Some progression data is unreadable.</p>' : ''}${groups
      .filter(([, flags]) => Object.keys(flags).length)
      .map(
        ([title, flags]) =>
          `<section><h3>${title}<span class="sub">${Object.values(flags).filter(Boolean).length} / ${Object.keys(flags).length}</span></h3>${Object.entries(
            flags,
          )
            .map(
              ([label, yes]) =>
                `<div class="lineitem ${yes ? 'done' : 'off'}">${icon(yes ? 'check' : 'circle')}${esc(label)}<i class="sp"></i><small>${yes ? 'Yes' : 'No'}</small></div>`,
            )
            .join('')}</section>`,
      )
      .join('')}${ores.map(([label, list]) => row(label, esc(list.join(', ')))).join('')}</div>`;
  }
  const stats = enhanced()
    ? [
        ['Image', fullSize + ' px', 'size'],
        ['Inventories', cache.length],
        ['Marker layers', world.layers.length],
      ]
    : [
        ['Difficulty', w.mode, 'difficulty'],
        ['World evil', w.evil, 'evil'],
        ['Size', fullSize + ' tiles', 'size'],
        ['World seed', info.seed],
        ['Terraria', info.terrariaSeries ? info.terrariaSeries + '.x' : 'File ' + info.releaseNumber],
      ];
  return (
    `<dl class="stats">${stats.map(([label, val, key]) => `<div><dt>${key && val ? glyph(key, w) : ''}${label}</dt><dd>${esc(val ?? 'Unknown')}${label === 'World seed' && val ? button('copy', 'copy', 'Copy seed') : ''}</dd></div>`).join('')}</dl>` +
    (enhanced()
      ? `<p class="hint">${icon('info')}Saved terrain and markers. Seed and progression require a world save.</p>`
      : '')
  );
}

$('loading').oncancel = (e) => e.preventDefault();
bind();
refreshCatalog();
