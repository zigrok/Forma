/* Standalone fixture adapter for the shared Canvas command subset. */
function createReplayBitmap({ width, height, rgba }) {
  const bitmap = document.createElement('canvas');
  bitmap.width = width;
  bitmap.height = height;
  bitmap.getContext('2d').putImageData(new ImageData(new Uint8ClampedArray(rgba), width, height), 0, 0);
  return bitmap;
}

function createReplayPath(definition) {
  if (typeof definition === 'string') return new Path2D(definition);
  const path = new Path2D();
  for (const { op, args } of definition) {
    switch (op) {
      case 'moveTo': path.moveTo(...args); break;
      case 'lineTo': path.lineTo(...args); break;
      case 'arc': path.arc(...args); break;
      case 'ellipse': path.ellipse(...args); break;
      case 'closePath': path.closePath(); break;
      default: throw new Error('Unsupported Canvas path segment: ' + op);
    }
  }
  return path;
}

function createCanvasReplay(pathDefinitions, commands, bitmap, textFont) {
  const paths = new Map(Object.entries(pathDefinitions).map(([name, definition]) => [name, createReplayPath(definition)]));
  let depth = 0;
  for (const command of commands) {
    if (command.op === 'save') depth++;
    if (command.op === 'restore' && --depth < 0) throw new Error('Canvas restore requires a matching save');
  }
  if (depth !== 0) throw new Error('Canvas save requires a matching restore');

  return (context, transforms) => {
    let saved = 0;
    context.save();
    try {
      for (const command of commands) {
        switch (command.op) {
          case 'save':
            context.save();
            saved++;
            break;
          case 'restore':
            context.restore();
            saved--;
            break;
          case 'setTransform':
            context.setTransform(...(typeof command.matrix === 'string' ? transforms[command.matrix] : command.matrix));
            break;
          case 'transform':
            context.transform(...command.matrix);
            break;
          case 'clip':
            context.clip(paths.get(command.path), command.rule ?? 'nonzero');
            break;
          case 'fill':
            context.fillStyle = command.color;
            context.fill(paths.get(command.path), command.rule ?? 'nonzero');
            break;
          case 'fillPathDestinationOut':
            context.save();
            try {
              context.globalCompositeOperation = 'destination-out';
              // Source RGB has no contribution; use a nonblack source to expose accidental source-over.
              context.fillStyle = `rgb(0 255 0 / ${command.alpha / 255})`;
              context.fill(paths.get(command.path), command.rule ?? 'nonzero');
            } finally {
              context.restore();
            }
            break;
          case 'fillText':
            context.font = textFont;
            context.direction = 'ltr';
            context.textAlign = command.align;
            context.textBaseline = command.baseline;
            context.fillStyle = command.color;
            context.fillText(command.text, ...command.position);
            break;
          case 'fillOpaqueRectWithHardShadow':
            context.save();
            try {
              context.shadowColor = command.shadowColor;
              context.shadowBlur = 0;
              [context.shadowOffsetX, context.shadowOffsetY] = command.shadowOffset;
              context.fillStyle = command.color;
              context.fillRect(...command.rect);
            } finally {
              context.restore();
            }
            break;
          case 'clearRect':
            context.clearRect(...command.rect);
            break;
          case 'fillHorizontalGradientRect': {
            const [x, y, width, height] = command.rect;
            const gradient = context.createLinearGradient(x, y, x + width, y);
            for (const [offset, color, expectedError] of command.stops) {
              if (expectedError === undefined) {
                gradient.addColorStop(Number(offset), color);
                continue;
              }
              let actualError;
              try { gradient.addColorStop(Number(offset), color); }
              catch (error) { actualError = error.name; }
              if (actualError !== expectedError)
                throw new Error(`Canvas gradient stop offset ${offset}: expected ${expectedError}, got ${actualError ?? 'no error'}`);
            }
            context.fillStyle = gradient;
            context.fillRect(x, y, width, height);
            break;
          }
          case 'drawImage':
            if (command.sampling !== 'nearest') throw new Error('The drawImage fixture requires explicit nearest sampling');
            context.imageSmoothingEnabled = false;
            context.drawImage(bitmap, ...command.source, ...command.destination);
            break;
          case 'stroke':
            context.strokeStyle = command.color;
            context.lineWidth = command.width;
            context.lineCap = command.cap;
            context.lineJoin = command.join;
            context.miterLimit = command.miterLimit ?? 10;
            context.stroke(paths.get(command.path));
            break;
          default:
            throw new Error('Unknown Canvas command: ' + command.op);
        }
      }
    } finally {
      for (; saved > 0; saved--) context.restore();
      context.restore();
    }
  };
}
