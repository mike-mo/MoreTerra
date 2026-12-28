// Coordinates are in tiles, including any border omitted from an enhanced map.
function viewport(W, H, d, width, height, edge, view, explore = false) {
  const fit = Math.max(W / width, H / height);
  const whole = Math.min(W / width, H / height);
  const z = view.whole ? whole * 0.94 : view.span ? H / (view.span * 1.12) : fit * view.r;
  const offset = (size, tiles, target, anchor) => {
    const origin = Math.round((size * anchor - (target - edge) * z) * d) / d;
    // Let the edges pass under the tools, but keep a strip of the map within reach.
    const visible = explore ? Math.min(72, size / 2, tiles * z / 2) : size;
    return Math.min(size - visible, Math.max(visible - tiles * z, origin));
  };
  const ox = offset(W, width, view.x, 0.5);
  const oy = offset(H, height, view.y, view.anchor ?? 0.5);
  return { W, H, z, ox, oy, fit, whole, edge };
}

function tileAt(geo, x, y, width, height) {
  const { ox, oy, z, edge } = geo;
  const tx = Math.floor((x - ox) / z), ty = Math.floor((y - oy) / z);
  return tx >= 0 && tx < width && ty >= 0 && ty < height ? { x: tx + edge, y: ty + edge } : null;
}

function tileText({ x, y }) {
  return `${x}, ${y}`;
}

function feetText({ x, y }, world) {
  const dx = 2 * x - world.width, dy = Math.round((y - world.surface) * 2);
  return `${dx ? Math.abs(dx) + ' ft ' + (dx < 0 ? 'W' : 'E') : 'Center'} · ${Math.abs(dy)} ft ${dy >= 0 ? 'below' : 'above'}`;
}

// A null result is ordinary search text. Coordinates always refer to the original world.
function parseLocation(text, world) {
  const tiles = /^(?:tile\s+)?([+-]?\d+)\s*,\s*([+-]?\d+)$/i.exec(text);
  const feet = /^(?:center|(\d+)\s*(?:ft|feet|')?\s*(east|west|e|w))[\s,·]+(\d+)\s*(?:ft|feet|')?\s*(above|below|up|down|underground|surface|u|d)$/i.exec(text);
  let x, y;
  if (tiles) {
    x = +tiles[1];
    y = +tiles[2];
  } else if (feet) {
    const dx = +(feet[1] || 0) * (/^w/i.test(feet[2]) ? -1 : 1);
    const dy = +feet[3] * (/^(above|up|u|surface)$/i.test(feet[4]) ? -1 : 1);
    x = Math.round((world.width + dx) / 2);
    y = Math.round(world.surface + dy / 2);
  } else {
    return /^(?:tile\s+)?[+-]?\d+(?:[.,']|\s*(?:ft|east|west|e|w)\b|\s+\d)|^center[\s,·]+\d/i.test(text)
      ? { error: 'Use X,Y or 120 E 40 below', malformed: true } : null;
  }
  if (x < 0 || y < 0 || x >= world.width || y >= world.height) return { error: 'Outside world bounds' };
  const n = world.crop;
  if (n && (x < n || y < n || x >= world.width - n - 1 || y >= world.height - n - 1))
    return { error: 'Outside saved area' };
  return { x, y, tile: true };
}

function layerName(name) {
  return name === 'Heart' ? 'Life Crystal' : name;
}

function markerOffset(footprint, axis) {
  if (!footprint) return 0.5;
  const size = footprint[axis];
  return (footprint.topLeft ? size : size % 2) / 2;
}

function findLocations(text, world, markers, pins) {
  const term = text.trim().toLowerCase();
  if (!term) return { matches: [] };
  const target = parseLocation(term, world);
  if (target && !target.malformed) return { matches: target.error ? [] : [target], error: target.error };
  const matches = [], secondary = [];
  for (const m of markers) {
    const { group, name, code } = m.l;
    const alias = group === 'Ores' ? `${name} Ore` : layerName(name);
    if ([name, alias, code].some((value) => value?.toLowerCase() === term)) matches.push(m);
    else if (group?.toLowerCase() === term || (group === 'People' && name !== 'Spawn' && /^npcs?$/.test(term)) ||
      name.toLowerCase().includes(term) || alias.toLowerCase().includes(term) ||
      m.label?.toLowerCase().includes(term) || m.items?.some((i) => i.name.toLowerCase().includes(term)))
      secondary.push(m);
  }
  const results = matches.concat(pins.filter((p) => p.name.toLowerCase().includes(term)), secondary);
  return { matches: results, error: results.length ? undefined : target?.error };
}

function spawnView(spawn, width, height, edge, surface) {
  const inside = spawn && spawn.x >= edge && spawn.x < edge + width && spawn.y >= edge && spawn.y < edge + height;
  return {
    x: inside ? spawn.x + 0.5 : edge + width / 2,
    y: inside ? spawn.y + 0.5 : surface >= edge && surface < edge + height ? surface : edge + height / 2,
    r: 4,
  };
}

function depthView(index, bands, geo, height) {
  const { W, ox, z, edge } = geo;
  let top = bands[index - 1] ?? edge;
  const bottom = bands[index] ?? edge + height;
  const target = (top + bottom) / 2;
  if (index === 1) top = Math.max(edge, top - Math.max(64, (bottom - top) * 0.45));
  return { x: (W / 2 - ox) / z + edge, y: (top + bottom) / 2, span: bottom - top, target };
}

function markerScale(scale, size) {
  // Snap magnified sprites to whole pixels without rounding two size choices to the same scale.
  if (scale < 1) return Math.min(1, scale * [0.8, 1, 1.2][size]);
  const medium = Math.round(scale);
  const step = Math.max(1, Math.round(medium * 0.2));
  return Math.max(0.8, medium + (size - 1) * step);
}
