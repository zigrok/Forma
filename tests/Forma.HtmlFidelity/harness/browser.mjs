export function renderCanvases({ speed, sample, glow = true }) {
  for (const canvas of document.querySelectorAll('canvas')) {
    const style = getComputedStyle(canvas);
    const frame = canvas.getBoundingClientRect();
    const width = frame.width - parseFloat(style.borderLeftWidth) - parseFloat(style.borderRightWidth);
    const height = frame.height - parseFloat(style.borderTopWidth) - parseFloat(style.borderBottomWidth);
    canvas.width = Math.round(width);
    canvas.height = Math.round(height);
    const ctx = canvas.getContext('2d');
    ctx.scale(canvas.width / width, canvas.height / height);
    const line = (x, y, endX, endY, color, thickness, cap = 'butt') => {
      ctx.lineCap = cap;
      ctx.strokeStyle = color;
      ctx.lineWidth = thickness;
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(endX, endY); ctx.stroke();
    };
    const circle = (x, y, radius, fill, stroke, thickness) => {
      ctx.fillStyle = fill;
      ctx.strokeStyle = stroke;
      ctx.lineWidth = thickness;
      ctx.beginPath(); ctx.arc(x, y, radius, 0, 2 * Math.PI); ctx.fill(); ctx.stroke();
    };

    if (canvas.id === 'blueprint') {
      const map = sample.map;
      const scale = Math.min((width - 42) / map.width, (height - 36) / map.height);
      const x = world => width / 2 + world * scale;
      const y = world => height / 2 + world * scale;
      const halfWidth = map.width / 2;
      const halfHeight = map.height / 2;
      const gridLine = (x1, y1, x2, y2, color, thickness, cap) => line(x(x1), y(y1), x(x2), y(y2), color, thickness, cap);
      ctx.fillStyle = '#0b2030';
      ctx.fillRect(x(-halfWidth), y(-halfHeight), map.width * scale, map.height * scale);
      for (let offset = 16; offset < map.width; offset += 16)
        gridLine(offset - halfWidth, -halfHeight, offset - halfWidth, halfHeight, '#18394b', 1);
      for (let offset = 16; offset < map.height; offset += 16)
        gridLine(-halfWidth, offset - halfHeight, halfWidth, offset - halfHeight, '#18394b', 1);
      ctx.strokeStyle = '#45cadd';
      ctx.lineWidth = 1.5;
      ctx.strokeRect(x(-halfWidth), y(-halfHeight), map.width * scale, map.height * scale);
      for (const wall of map.walls)
        gridLine(...wall, '#85e8f2', 2.5, 'round');
      for (const [sx, sy, color] of [[-.38, -.32, '#6cdbb0'], [.38, .32, '#ad9ef2'], [-.38, .32, '#6cdbb0'], [.38, -.32, '#ad9ef2']]) {
        ctx.fillStyle = color;
        ctx.fillRect(x(map.width * sx) - 3, y(map.height * sy) - 3, 6, 6);
      }
      continue;
    }

    const ratio = Math.max(0, Math.min(1, speed / sample.maximumSpeed));
    const x = width / 2;
    const y = height - 9;
    const radius = Math.min(x - 11, y - 7);
    const start = Math.PI;
    const end = 2 * Math.PI;
    const angle = start + ratio * (end - start);
    const accent = '#52e6f3';
    ctx.lineCap = 'round';
    ctx.lineWidth = 4;
    ctx.strokeStyle = '#30455d';
    ctx.beginPath(); ctx.arc(x, y, radius, start, end); ctx.stroke();
    if (ratio > 0) {
      const gradient = ctx.createLinearGradient(x - radius, 0, x + radius, 0);
      gradient.addColorStop(0, '#247eaa');
      gradient.addColorStop(.75, accent);
      gradient.addColorStop(1, '#e6fbff');
      ctx.strokeStyle = gradient;
      ctx.beginPath(); ctx.arc(x, y, radius, start, angle); ctx.stroke();
    }
    for (let tick = 0; tick <= 12; tick++) {
      const direction = start + tick * (end - start) / 12;
      const major = tick % 3 === 0;
      const inner = radius - (major ? 14 : 10);
      const outer = radius - 6;
      line(x + Math.cos(direction) * inner, y + Math.sin(direction) * inner,
        x + Math.cos(direction) * outer, y + Math.sin(direction) * outer,
        tick / 12 <= ratio ? '#c3e8f5' : '#687e96', major ? 1.75 : 1);
    }
    if (glow) {
      ctx.shadowColor = accent;
      ctx.shadowBlur = 9;
    }
    line(x, y, x + Math.cos(angle) * (radius - 5), y + Math.sin(angle) * (radius - 5), '#effaff', 2, 'round');
    ctx.shadowBlur = 0;
    circle(x, y, 4, '#11263a', accent, 1.5);
  }
}

export function inspectDom() {
  const boxes = {};
  for (const element of document.querySelectorAll('[id]')) {
    if (!element.getClientRects().length) continue;
    const rect = element.getBoundingClientRect();
    const style = getComputedStyle(element);
    const lines = [];
    for (const node of element.childNodes) {
      if (node.nodeType !== Node.TEXT_NODE || !node.textContent.trim()) continue;
      const range = document.createRange();
      let priorTop;
      for (let i = 0; i < node.length; i++) {
        range.setStart(node, i);
        range.setEnd(node, i + 1);
        const top = range.getBoundingClientRect().top;
        if (priorTop !== top) lines.push('');
        lines[lines.length - 1] += node.textContent[i];
        priorTop = top;
      }
    }
    boxes[element.id] = {
      bounds: [rect.x, rect.y, rect.width, rect.height],
      lines: lines.map(line => line.trim()).filter(Boolean),
      font: null,
      fontSize: parseFloat(style.fontSize),
      background: style.backgroundColor,
    };
  }
  return { focus: document.activeElement.id || null, boxes };
}

export async function platformFonts(page, report) {
  const cdp = await page.context().newCDPSession(page);
  try {
    await cdp.send('DOM.enable');
    await cdp.send('CSS.enable');
    const { root } = await cdp.send('DOM.getDocument');
    for (const [id, box] of Object.entries(report.boxes)) {
      if (!box.lines.length) continue;
      const { nodeId } = await cdp.send('DOM.querySelector', { nodeId: root.nodeId, selector: '#' + id });
      const { fonts } = await cdp.send('CSS.getPlatformFontsForNode', { nodeId });
      box.font = fonts.sort((a, b) => b.glyphCount - a.glyphCount)[0]?.familyName ?? null;
      const glyphCounts = new Map();
      for (const { familyName, glyphCount } of fonts)
        glyphCounts.set(familyName, (glyphCounts.get(familyName) ?? 0) + glyphCount);
      box.resolvedFonts = [...glyphCounts.keys()].sort()
        .map(family => ({ family, glyphCount: glyphCounts.get(family) }));
    }
  } finally {
    await cdp.detach();
  }
}
