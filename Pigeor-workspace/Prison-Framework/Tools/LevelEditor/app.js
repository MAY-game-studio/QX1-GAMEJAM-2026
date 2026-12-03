/* global TileMap */
(() => {
  'use strict';
  const $ = id => document.getElementById(id), canvas = $('canvas'), ctx = canvas.getContext('2d');
  const storageKey = 'prison-tile-editor-v1';
  let map = TileMap.create(), tile = 1, tool = 'brush', zoom = 24, ox = 60, oy = 40, cw = 0, ch = 0, dpr = 1;
  let history = [], future = [], gesture = null, hover = null, space = false, toastTimer, saveTimer;
  let storageOK = true, dirty = false;
  const copy = value => JSON.parse(JSON.stringify(value));
  function toast(message) { $('toast').textContent = message; $('toast').classList.add('visible'); clearTimeout(toastTimer); toastTimer = setTimeout(() => $('toast').classList.remove('visible'), 2600); }
  try { const saved = localStorage.getItem(storageKey); if (saved) map = TileMap.validate(JSON.parse(saved)); } catch { storageOK = false; }
  function save() {
    clearTimeout(saveTimer); $('save-status').textContent = '正在保存草稿…';
    saveTimer = setTimeout(() => {
      try { localStorage.setItem(storageKey, JSON.stringify(map)); storageOK = true; $('save-status').textContent = '已保存到本机浏览器'; }
      catch { storageOK = false; $('save-status').textContent = '草稿未保存，请导出'; }
    }, 250);
  }
  function sync() {
    $('name').value = map.name; $('width').value = map.width; $('height').value = map.height; $('cellsize').value = map.cellSize;
    $('map-summary').textContent = map.width + ' × ' + map.height + ' 格';
    $('tile-count').textContent = '墙体 ' + map.tiles.reduce((a, b) => a + b, 0) + ' 格';
    $('undo').disabled = !history.length; $('redo').disabled = !future.length;
    draw();
  }
  function commit(before) {
    if (JSON.stringify(before) === JSON.stringify(map)) { sync(); return; }
    history.push(before); if (history.length > 40) history.shift(); future = []; dirty = true; save(); sync();
  }
  function replace(next) { const before = copy(map); map = next; commit(before); fit(); }
  function undo() { if (!history.length || gesture) return; future.push(copy(map)); map = history.pop(); dirty = true; save(); sync(); }
  function redo() { if (!future.length || gesture) return; history.push(copy(map)); map = future.pop(); dirty = true; save(); sync(); }
  function setTile(value) { tile = value; document.querySelectorAll('[data-tile]').forEach(b => { const on = Number(b.dataset.tile) === tile; b.classList.toggle('active', on); b.setAttribute('aria-pressed', on); }); draw(); }
  function setTool(value) { tool = value; document.querySelectorAll('[data-tool]').forEach(b => { const on = b.dataset.tool === tool; b.classList.toggle('active', on); b.setAttribute('aria-pressed', on); }); draw(); }
  function fit() { zoom = Math.max(1, Math.min(64, (cw - 90) / map.width, (ch - 90) / map.height)); ox = (cw - map.width * zoom) / 2; oy = (ch - map.height * zoom) / 2; draw(); }
  function resizeCanvas() { const r = canvas.getBoundingClientRect(); cw = r.width; ch = r.height; dpr = Math.min(devicePixelRatio || 1, 2); canvas.width = Math.round(cw * dpr); canvas.height = Math.round(ch * dpr); draw(); }
  function zoomAt(factor, x = cw / 2, y = ch / 2) { const old = zoom; zoom = Math.max(1, Math.min(96, zoom * factor)); ox = x - (x - ox) / old * zoom; oy = y - (y - oy) / old * zoom; draw(); }
  function screenPoint(e) { const r = canvas.getBoundingClientRect(); return { x: e.clientX - r.left, y: e.clientY - r.top }; }
  function cell(p) { return { x: Math.floor((p.x - ox) / zoom), y: map.height - 1 - Math.floor((p.y - oy) / zoom) }; }
  function clampCell(p) { return { x: Math.max(0, Math.min(map.width - 1, p.x)), y: Math.max(0, Math.min(map.height - 1, p.y)) }; }
  function tileRect(x, y, w = 1, h = 1) { return [ox + x * zoom, oy + (map.height - y - h) * zoom, w * zoom, h * zoom]; }
  function draw() {
    if (!cw || !ch) return;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0); ctx.clearRect(0, 0, cw, ch);
    ctx.fillStyle = '#10151b'; ctx.fillRect(0, 0, cw, ch);
    ctx.shadowColor = '#0007'; ctx.shadowBlur = 20; ctx.fillStyle = '#1c2530'; ctx.fillRect(ox, oy, map.width * zoom, map.height * zoom); ctx.shadowBlur = 0;
    const minX = Math.max(0, Math.floor(-ox / zoom)), maxX = Math.min(map.width, Math.ceil((cw - ox) / zoom));
    const minRow = Math.max(0, Math.floor(-oy / zoom)), maxRow = Math.min(map.height, Math.ceil((ch - oy) / zoom));
    for (let row = minRow; row < maxRow; row++) for (let x = minX; x < maxX; x++) {
      const y = map.height - 1 - row; if (!map.tiles[y * map.width + x]) continue;
      const [sx, sy, w, h] = tileRect(x, y);
      ctx.fillStyle = '#d3b890'; ctx.fillRect(sx, sy, w, h);
      if (zoom > 8) { ctx.fillStyle = '#efdab8'; ctx.fillRect(sx + 1, sy + 1, Math.max(0, w - 2), Math.min(3, zoom * .12)); ctx.fillStyle = '#a18a67'; ctx.fillRect(sx + 1, sy + h - 2, Math.max(0, w - 2), 1); }
    }
    if ($('grid').checked && zoom >= 6) {
      ctx.lineWidth = 1; ctx.strokeStyle = '#65768a35'; ctx.beginPath();
      for (let x = minX; x <= maxX; x++) { const sx = Math.round(ox + x * zoom) + .5; ctx.moveTo(sx, Math.max(oy, 0)); ctx.lineTo(sx, Math.min(ch, oy + map.height * zoom)); }
      for (let r = minRow; r <= maxRow; r++) { const sy = Math.round(oy + r * zoom) + .5; ctx.moveTo(Math.max(ox, 0), sy); ctx.lineTo(Math.min(cw, ox + map.width * zoom), sy); }
      ctx.stroke();
    }
    ctx.strokeStyle = '#748599'; ctx.lineWidth = 1; ctx.strokeRect(ox, oy, map.width * zoom, map.height * zoom);
    ctx.fillStyle = '#7f92a8'; ctx.font = '12px "Segoe UI", sans-serif'; ctx.textAlign = 'center';
    const step = Math.max(1, Math.ceil(56 / zoom));
    for (let x = 0; x < map.width; x += step) { const sx = ox + (x + .5) * zoom; if (sx > 0 && sx < cw) ctx.fillText(String(x), sx, oy + map.height * zoom + 19); }
    ctx.textAlign = 'right';
    for (let y = 0; y < map.height; y += step) { const sy = oy + (map.height - y - .5) * zoom + 4; if (sy > 0 && sy < ch) ctx.fillText(String(y), ox - 9, sy); }
    if (hover && TileMap.inside(map, hover.x, hover.y)) {
      let rect = tileRect(hover.x, hover.y); let activeTile = tile;
      if (gesture && gesture.type === 'rect') { const a = gesture.start, b = clampCell(hover); rect = tileRect(Math.min(a.x, b.x), Math.min(a.y, b.y), Math.abs(a.x - b.x) + 1, Math.abs(a.y - b.y) + 1); activeTile = gesture.tile; }
      ctx.fillStyle = activeTile ? '#bce6f044' : '#f38f8f33'; ctx.fillRect(...rect); ctx.strokeStyle = activeTile ? '#a9dfec' : '#e99b96'; ctx.lineWidth = 2; ctx.strokeRect(...rect);
    }
    $('zoom').textContent = Math.round(zoom / 24 * 100) + '%';
  }
  function endGesture(cancel = false) {
    if (!gesture) return;
    const g = gesture; gesture = null;
    if (g.type === 'pan') { draw(); return; }
    if (cancel) { map = g.before; sync(); return; }
    if (g.type === 'rect') TileMap.rectangle(map, g.start, g.last, g.tile);
    commit(g.before);
  }
  canvas.addEventListener('contextmenu', e => e.preventDefault());
  canvas.addEventListener('pointerdown', e => {
    if (gesture || ![0, 1, 2].includes(e.button)) return;
    canvas.focus(); const p = screenPoint(e); const c = cell(p); canvas.setPointerCapture(e.pointerId); e.preventDefault();
    if (space || e.button === 1) { gesture = { type: 'pan', sx: p.x, sy: p.y, ox, oy }; return; }
    if (!TileMap.inside(map, c.x, c.y)) return;
    const value = e.button === 2 ? 0 : tile;
    gesture = { type: e.button === 2 ? 'brush' : tool, tile: value, before: copy(map), start: c, last: c };
    hover = c;
    if (gesture.type === 'fill') { TileMap.fill(map, c.x, c.y, value); endGesture(); }
    else if (gesture.type === 'brush') { TileMap.set(map, c.x, c.y, value); draw(); }
  });
  canvas.addEventListener('pointermove', e => {
    const p = screenPoint(e); hover = cell(p);
    $('cursor').textContent = TileMap.inside(map, hover.x, hover.y) ? '坐标 ' + hover.x + ', ' + hover.y : '坐标 —';
    if (gesture) {
      if (gesture.type === 'pan') { ox = gesture.ox + p.x - gesture.sx; oy = gesture.oy + p.y - gesture.sy; }
      else { const c = clampCell(hover); if (gesture.type === 'brush') TileMap.line(map, gesture.last.x, gesture.last.y, c.x, c.y, gesture.tile); gesture.last = c; }
    }
    draw();
  });
  canvas.addEventListener('pointerup', () => endGesture());
  canvas.addEventListener('pointercancel', () => endGesture(true));
  canvas.addEventListener('lostpointercapture', () => endGesture());
  canvas.addEventListener('pointerleave', () => { if (!gesture) { hover = null; draw(); } });
  canvas.addEventListener('wheel', e => { e.preventDefault(); const p = screenPoint(e); zoomAt(Math.exp(-e.deltaY * .0015), p.x, p.y); }, { passive: false });
  window.addEventListener('blur', () => { space = false; endGesture(); });
  function ask(title, message) { const d = $('confirm'); $('confirm-title').textContent = title; $('confirm-message').textContent = message; return new Promise(resolve => { d.addEventListener('close', () => resolve(d.returnValue === 'ok'), { once: true }); d.showModal(); }); }
  function exportMap() {
    endGesture();
    const blob = new Blob([JSON.stringify(map, null, 2)], { type: 'application/json' }); const url = URL.createObjectURL(blob);
    const a = document.createElement('a'); a.href = url; a.download = (map.name.replace(/[<>:"/\\|?*\x00-\x1f]/g, '_') || 'map') + '.json'; a.click(); setTimeout(() => URL.revokeObjectURL(url), 1000);
    dirty = false; toast('地图已导出；可在 Unity 的 Prison 菜单中导入。');
  }
  $('export').onclick = exportMap; $('import').onclick = () => $('file').click();
  $('file').onchange = async e => {
    const file = e.target.files[0]; e.target.value = ''; if (!file) return;
    try {
      if (file.size > 2 * 1024 * 1024) throw new Error('文件超过 2 MB，请选择地图 JSON');
      const next = TileMap.validate(JSON.parse(await file.text()));
      if (await ask('导入地图', '将当前画布替换为“' + next.name + '”。导入后可撤销恢复。')) { replace(next); toast('地图已导入'); }
    } catch (error) { toast('导入失败：' + error.message); }
  };
  $('undo').onclick = undo; $('redo').onclick = redo;
  $('zoom-in').onclick = () => zoomAt(1.25); $('zoom-out').onclick = () => zoomAt(.8); $('fit').onclick = fit; $('grid').onchange = draw;
  document.querySelectorAll('[data-tile]').forEach(b => b.onclick = () => setTile(Number(b.dataset.tile)));
  document.querySelectorAll('[data-tool]').forEach(b => b.onclick = () => setTool(b.dataset.tool));
  $('resize').onclick = async () => {
    try {
      const w = Number($('width').value), h = Number($('height').value), size = Number($('cellsize').value), name = $('name').value.trim();
      const next = TileMap.validate({ ...TileMap.resize(map, w, h), cellSize: size, name });
      if ((w < map.width || h < map.height) && !await ask('缩小地图', '右侧或上方超出新尺寸的内容会裁切。此操作可撤销。')) return;
      replace(next); toast('地图设置已应用');
    } catch (error) { toast(error.message); }
  };
  $('name').onchange = () => { const name = $('name').value.trim(); if (!name) { $('name').value = map.name; return; } const before = copy(map); map.name = name; commit(before); };
  $('clear').onclick = async () => { if (await ask('清空地图', '清除所有墙体，保留地图尺寸。此操作可撤销。')) replace(TileMap.validate({ ...TileMap.create(map.width, map.height, map.name, map.cellSize), ...(map.level ? {level:map.level} : {}) })); };
  $('sample').onclick = async () => { if (await ask('载入示例', '替换为 48 × 24 的基础平台地图。此操作可撤销。')) replace(TileMap.sample()); };
  window.addEventListener('keydown', e => {
    if ($('confirm').open) return;
    const k = e.key.toLowerCase();
    if ((e.ctrlKey || e.metaKey) && k === 's') { e.preventDefault(); e.target.blur(); exportMap(); return; }
    if (e.target.matches('input,textarea')) return;
    if ((e.ctrlKey || e.metaKey) && k === 'z') { e.preventDefault(); e.shiftKey ? redo() : undo(); return; }
    if ((e.ctrlKey || e.metaKey) && k === 'y') { e.preventDefault(); redo(); return; }
    if (e.ctrlKey || e.metaKey || e.altKey) return;
    if (k === ' ') { e.preventDefault(); space = true; canvas.style.cursor = 'grab'; }
    if (k === '1') setTile(0); if (k === '2') setTile(1);
    if (k === 'b') setTool('brush'); if (k === 'r') setTool('rect'); if (k === 'f') setTool('fill');
    if (k === 'e') { setTile(0); setTool('brush'); }
    if (k === 'escape') endGesture(true);
  });
  window.addEventListener('keyup', e => { if (e.key === ' ') { space = false; canvas.style.cursor = 'crosshair'; } });
  window.addEventListener('beforeunload', e => { if (dirty && !storageOK) { e.preventDefault(); e.returnValue = ''; } });
  new ResizeObserver(resizeCanvas).observe($('viewport'));
  resizeCanvas(); sync(); fit();
  $('save-status').textContent = storageOK ? '草稿自动保存在本机' : '请导出地图以保存';
})();
