(function (root) {
  'use strict';
  const FORMAT = 'prison.tilemap';
  function integer(n, low, high, label) {
    if (!Number.isInteger(n) || n < low || n > high) throw new Error(label + '须为 ' + low + '–' + high + ' 的整数');
  }
  function validate(raw) {
    if (!raw || raw.format !== FORMAT || raw.version !== 1) throw new Error('不支持的地图格式或版本');
    integer(raw.width, 1, 256, '宽度'); integer(raw.height, 1, 256, '高度');
    if (typeof raw.cellSize !== 'number' || !Number.isFinite(raw.cellSize) || raw.cellSize < .25 || raw.cellSize > 4) throw new Error('每格尺寸须在 0.25–4 之间');
    if (!Array.isArray(raw.tiles) || raw.tiles.length !== raw.width * raw.height) throw new Error('砖块数量与地图尺寸不一致');
    if (raw.tiles.some(v => v !== 0 && v !== 1)) throw new Error('砖块只支持 0（空气）和 1（墙体）');
    if (typeof raw.name !== 'string' || !raw.name.trim() || raw.name.length > 80) throw new Error('地图名称须为 1–80 个字符');
    const result = { format: FORMAT, version: 1, name: raw.name.trim(), width: raw.width, height: raw.height, cellSize: raw.cellSize, tiles: raw.tiles.slice() };
    if (raw.level != null) {
      const l = raw.level, w = raw.width * raw.cellSize, h = raw.height * raw.cellSize;
      const vector = v => v && Number.isFinite(v.x) && Number.isFinite(v.y);
      if (!vector(l.spawn) || l.spawn.x < 0 || l.spawn.x > w || l.spawn.y < 0 || l.spawn.y > h) throw new Error('地图出生点超出范围');
      if (!vector(l.goalCenter) || !vector(l.goalSize) || l.goalSize.x <= 0 || l.goalSize.y <= 0 || l.goalCenter.x-l.goalSize.x/2 < 0 || l.goalCenter.x+l.goalSize.x/2 > w || l.goalCenter.y-l.goalSize.y/2 < 0 || l.goalCenter.y+l.goalSize.y/2 > h) throw new Error('地图终点范围无效');
      if (!Number.isFinite(l.fallLimit) || !Number.isFinite(l.cameraHeadroom) || l.cameraHeadroom < 0 || l.cameraHeadroom > 32) throw new Error('地图镜头或坠落参数无效');
      if (l.artwork != null && (typeof l.artwork !== 'string' || l.artwork.length > 80)) throw new Error('地图美术名称无效');
      result.level = JSON.parse(JSON.stringify(l));
    }
    return result;
  }
  function create(width = 48, height = 24, name = '未命名关卡', cellSize = 1) {
    integer(width, 1, 256, '宽度'); integer(height, 1, 256, '高度');
    return validate({ format: FORMAT, version: 1, name, width, height, cellSize, tiles: Array(width * height).fill(0) });
  }
  function inside(map, x, y) { return x >= 0 && x < map.width && y >= 0 && y < map.height; }
  function set(map, x, y, tile) { if (inside(map, x, y)) map.tiles[y * map.width + x] = tile; }
  function line(map, x0, y0, x1, y1, tile) {
    if (!inside(map, x0, y0) || !inside(map, x1, y1)) return;
    let dx = Math.abs(x1 - x0), sx = x0 < x1 ? 1 : -1, dy = -Math.abs(y1 - y0), sy = y0 < y1 ? 1 : -1, e = dx + dy;
    for (;;) { set(map, x0, y0, tile); if (x0 === x1 && y0 === y1) break; const e2 = e * 2; if (e2 >= dy) { e += dy; x0 += sx; } if (e2 <= dx) { e += dx; y0 += sy; } }
  }
  function rectangle(map, a, b, tile) {
    for (let y = Math.max(0, Math.min(a.y, b.y)); y <= Math.min(map.height - 1, Math.max(a.y, b.y)); y++)
      for (let x = Math.max(0, Math.min(a.x, b.x)); x <= Math.min(map.width - 1, Math.max(a.x, b.x)); x++) set(map, x, y, tile);
  }
  function fill(map, x, y, tile) {
    if (!inside(map, x, y)) return;
    const from = map.tiles[y * map.width + x]; if (from === tile) return;
    const stack = [y * map.width + x]; map.tiles[stack[0]] = tile;
    while (stack.length) {
      const i = stack.pop(), px = i % map.width, py = Math.floor(i / map.width);
      for (const [nx, ny] of [[px - 1, py], [px + 1, py], [px, py - 1], [px, py + 1]]) {
        if (!inside(map, nx, ny)) continue; const j = ny * map.width + nx;
        if (map.tiles[j] === from) { map.tiles[j] = tile; stack.push(j); }
      }
    }
  }
  function resize(map, width, height) {
    const next = create(width, height, map.name, map.cellSize);
    for (let y = 0; y < Math.min(height, map.height); y++) for (let x = 0; x < Math.min(width, map.width); x++) next.tiles[y * width + x] = map.tiles[y * map.width + x];
    if (map.level != null) next.level = JSON.parse(JSON.stringify(map.level));
    return validate(next);
  }
  function sample() {
    const m = create(48, 24, '试验场');
    rectangle(m, { x: 0, y: 0 }, { x: 47, y: 0 }, 1);
    rectangle(m, { x: 10, y: 4 }, { x: 17, y: 4 }, 1);
    rectangle(m, { x: 24, y: 7 }, { x: 32, y: 7 }, 1);
    rectangle(m, { x: 36, y: 3 }, { x: 42, y: 3 }, 1);
    return m;
  }
  const api = { validate, create, inside, set, line, rectangle, fill, resize, sample };
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.TileMap = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);
