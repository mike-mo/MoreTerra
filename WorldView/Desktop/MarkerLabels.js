// Shared by the desktop canvas and the offline viewer. Coordinates are in view pixels.
class MarkerLabels {
  constructor(left, top, right, bottom) {
    this.left = Math.ceil(Math.max(0, left)) + 2;
    this.top = Math.ceil(Math.max(0, top)) + 2;
    this.right = Math.floor(right) - 2;
    this.bottom = Math.floor(bottom) - 2;
    this.stride = Math.ceil(right / 4);
    this.mask = new Uint8Array(this.stride * Math.ceil(bottom / 4));
    this.groups = new Map();
  }

  // Four-pixel cells bound collision checks even when the entire world is visible.
  block(x, y, w, h, icon = false) {
    if (!icon && (x < this.left || y < this.top || x + w > this.right || y + h > this.bottom)) return false;
    const start = Math.max(0, Math.floor(x / 4)),
      end = Math.min(this.stride, Math.ceil((x + w) / 4)),
      first = Math.max(0, Math.floor(y / 4)),
      last = Math.min(Math.ceil(this.bottom / 4), Math.ceil((y + h) / 4));
    if (!icon) {
      for (let row = first; row < last; row++)
        for (let col = start; col < end; col++)
          if (this.mask[row * this.stride + col]) return false;
    }
    for (let row = first; row < last; row++)
      this.mask.fill(1, row * this.stride + start, row * this.stride + end);
    return true;
  }

  add(code, x, y, rx, ry, drawn = true, active = false) {
    if (drawn) this.block(x - rx, y - ry, 2 * rx, 2 * ry, true);
    if (!code) return;
    if (x < this.left - 2 || y < this.top - 2 || x >= this.right + 2 || y >= this.bottom + 2) return;
    const col = Math.floor(x / 24), row = Math.floor(y / 24);
    // Count matching locations, not the number of tiles in a vein or a multi-tile object.
    for (let j = row - 1; j <= row + 1; j++) {
      for (let i = col - 1; i <= col + 1; i++) {
        const other = this.groups.get(`${code}:${i}:${j}`);
        if (!other || Math.abs(x - other.x) >= 24 || Math.abs(y - other.y) >= 24) continue;
        other.count++;
        if (active) Object.assign(other, { x, y, rx, ry });
        return;
      }
    }
    if (drawn) this.groups.set(`${code}:${col}:${row}`, { code, x, y, rx, ry, count: 1 });
  }

  draw(g, controls) {
    if (controls) {
      const canvas = g.canvas.getBoundingClientRect();
      for (const element of controls) {
        const box = element.getBoundingClientRect();
        if (box.width && box.height)
          this.block(box.left - canvas.left - 4, box.top - canvas.top - 4, box.width + 8, box.height + 8, true);
      }
    }
    g.save();
    g.font = 'bold 13px Consolas, monospace';
    g.textBaseline = 'middle';
    g.textAlign = 'center';
    g.lineWidth = 1;
    const ink = '#0d1c35';
    for (const group of Array.from(this.groups.values()).reverse()) {
      const { x, y, rx, ry, code, count } = group;
      const text = count === 1 ? code : `${code} \u00d7${count}`;
      const w = 10 + 8 * text.length, h = 20;
      const cx = Math.max(this.left, Math.min(x - w / 2, this.right - w));
      const cy = Math.max(this.top, Math.min(y - h / 2, this.bottom - h));
      const places = [
        [x + rx + 6, cy, x + rx, y],
        [x - rx - w - 6, cy, x - rx, y],
        [cx, y - ry - h - 6, x, y - ry],
        [cx, y + ry + 6, x, y + ry],
      ];
      for (const [px, py, ax, ay] of places) {
        const l = Math.round(px), t = Math.round(py);
        if (!this.block(l, t, w, h)) continue;
        g.beginPath();
        g.moveTo(ax, ay);
        g.lineTo(Math.min(l + w, Math.max(l, x)), Math.min(t + h, Math.max(t, y)));
        g.strokeStyle = ink;
        g.lineWidth = 3;
        g.stroke();
        g.strokeStyle = '#fff';
        g.lineWidth = 1;
        g.stroke();
        g.beginPath();
        g.roundRect(l + 0.5, t + 0.5, w - 1, h - 1, 4);
        g.fillStyle = ink;
        g.fill();
        g.stroke();
        g.fillStyle = '#fff';
        g.fillText(text, l + w / 2, t + h / 2 + 0.5);
        break;
      }
    }
    g.restore();
  }
}
