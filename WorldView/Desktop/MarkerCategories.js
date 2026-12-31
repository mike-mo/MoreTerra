// Keep the file format's original groups so older maps and presets still work.
const categoryNames = ['Map references', 'Containers', 'Objects', 'NPCs & pets', 'Resources'];
function markerCategory(layer) {
  if (layer.name === 'Spawn' || layer.k === 'pins') return 0;
  if (layer.group === 'Containers') return 1;
  if (layer.group === 'People') return 3;
  if (layer.group === 'Gems' || layer.group === 'Ores') return 4;
  return 2;
}
function legendName(layer) {
  if (layer.k === 'pins') return 'Pins';
  if (layer.name === 'Pins') return 'Pins (marker)';
  return layer.name === 'Heart' ? 'Life Crystal' : layer.name;
}

// Anchor the needle to the tile, shifting the square icon inside the visible
// terrain when the map ends before the canvas does.
function pinBox(x, y, size, left, top, right, bottom) {
  if (x < left || y < top || x >= right || y >= bottom) return null;
  left = Math.ceil(left);
  top = Math.ceil(top);
  right = Math.floor(right);
  bottom = Math.floor(bottom);
  size = Math.min(Math.round(size), right - left, bottom - top);
  if (size <= 0) return null;
  return {
    left: Math.max(left, Math.min(Math.floor(x), right - size)),
    top: Math.max(top, Math.min(Math.floor(y) - size + 1, bottom - size)),
    size,
  };
}
