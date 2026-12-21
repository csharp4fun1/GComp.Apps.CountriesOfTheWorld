// Löst die Embleme aus den Flaggen in wwwroot/flags:
//   wwwroot/emblems/*.svg       Emblem ohne Streifen, zugeschnitten
//   wwwroot/data/emblems.json   Lage auf der Flagge in Prozent
// Welche Flaggen ein Emblem haben, bestimmt wwwroot/data/flags.json.
//
// Streifen und Flächen erkennt das Skript daran, dass sie über die ganze Breite oder Höhe
// der Flagge gehen. Dafür muss die Flagge gerendert werden, deshalb braucht es einen Browser.
import { mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from 'playwright';

const wwwroot = join(dirname(fileURLToPath(import.meta.url)), '../../src/GComp.Apps.CountriesOfTheWorld/wwwroot');
const flags = JSON.parse(readFileSync(join(wwwroot, 'data/flags.json'), 'utf8'));
const target = join(wwwroot, 'emblems');
mkdirSync(target, { recursive: true });
readdirSync(target).filter(f => f.endsWith('.svg')).forEach(f => rmSync(join(target, f)));

// Diese Embleme sind in der Quelle mit den Streifen verschmolzen oder überdecken sie mit deren Farbe.
// Sie sind hier in Flaggenkoordinaten (640 × 480) nachgezeichnet.
const REDRAWN = {
  AZ: '<path fill="#fff" d="M361.5 196.7A72 72 0 1 0 361.5 283.3A60 60 0 1 1 361.5 196.7z"/><path fill="#fff" d="m384 200 7.7 21.5 20.6-9.8-9.8 20.7L424 240l-21.5 7.7 9.8 20.6-20.6-9.8L384 280l-7.7-21.5-20.6 9.8 9.8-20.6L344 240l21.5-7.7-9.8-20.6 20.6 9.8z"/>',
  IL: '<path fill="none" stroke="#0038b8" stroke-width="13" d="M320 141l86 149H234zM320 339l86-149H234z"/>',
  TR: '<path fill="#fff" d="M357.4 175.8A120 120 0 1 0 357.4 304.2A96 96 0 1 1 357.4 175.8z"/><path fill="#fff" d="m350 240 108.5-35.3-67 92.4V182.9l67 92.4z"/>',
};
// Nur Teile in [links, oben, rechts, unten] gehören zum Emblem, der Rest ist Zierrat der Streifen.
const WITHIN = { IR: [200, 165, 440, 320] };

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 640, height: 480 } });
const positions = {};

for (const code of Object.keys(flags).filter(c => flags[c].emblem)) {
  const file = `${code.toLowerCase()}.svg`;
  const source = REDRAWN[code]
    ? `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 640 480">${REDRAWN[code]}</svg>`
    : readFileSync(join(wwwroot, 'flags', file), 'utf8');
  await page.setContent(`<style>body{margin:0}svg{display:block;width:640px;height:480px}</style>${source}`);
  const result = await page.evaluate(within => {
    const svg = document.querySelector('svg');
    const inViewport = r => ({
      left: Math.max(0, r.left), top: Math.max(0, r.top), right: Math.min(640, r.right), bottom: Math.min(480, r.bottom),
    });
    // Manche Flaggen (Kanada) haben Streifen und Emblem im selben Pfad.
    for (const path of svg.querySelectorAll('path')) {
      const parts = path.getAttribute('d').split(/(?<=[zZ])\s*(?=M)/);
      if (parts.length < 2) continue;
      const r = path.getBoundingClientRect();
      if (r.width <= 620 && r.height <= 465) continue;
      for (const part of parts) {
        const copy = path.cloneNode();
        copy.setAttribute('d', part);
        path.before(copy);
      }
      path.remove();
    }

    const box = { left: 640, top: 480, right: 0, bottom: 0 };
    for (const el of [...svg.querySelectorAll('path,rect,circle,ellipse,polygon,polyline,line,use')]) {
      if (el.closest('defs,clipPath,mask,symbol,pattern')) continue;
      const r = inViewport(el.getBoundingClientRect());
      if (r.right - r.left > 620 || r.bottom - r.top > 465) { el.remove(); continue; }
      if (within && (r.left < within[0] || r.top < within[1] || r.right > within[2] || r.bottom > within[3])) { el.remove(); continue; }
      if (r.right <= r.left && r.bottom <= r.top) continue;
      box.left = Math.min(box.left, r.left); box.top = Math.min(box.top, r.top);
      box.right = Math.max(box.right, r.right); box.bottom = Math.max(box.bottom, r.bottom);
    }
    if (box.right <= box.left) return null;

    const pad = 7; // Platz für Konturen
    const x = Math.max(0, Math.floor(box.left - pad)), y = Math.max(0, Math.floor(box.top - pad));
    const w = Math.min(640, Math.ceil(box.right + pad)) - x, h = Math.min(480, Math.ceil(box.bottom + pad)) - y;
    const [vx, vy, vw, vh] = svg.getAttribute('viewBox').split(/[ ,]+/).map(Number);
    svg.setAttribute('viewBox', [vx + x * vw / 640, vy + y * vh / 480, w * vw / 640, h * vh / 480].map(n => +n.toFixed(2)).join(' '));
    svg.setAttribute('width', w);
    svg.setAttribute('height', h);
    svg.removeAttribute('id');
    const percent = (n, total) => +(n / total * 100).toFixed(2);
    return {
      svg: new XMLSerializer().serializeToString(svg),
      position: { x: percent(x, 640), y: percent(y, 480), w: percent(w, 640), h: percent(h, 480) },
    };
  }, WITHIN[code]);
  if (!result) throw new Error(`Kein Emblem gefunden: ${code}`);
  writeFileSync(join(target, file), result.svg + '\n');
  positions[code] = result.position;
}
await browser.close();
writeFileSync(join(wwwroot, 'data/emblems.json'),
  '{\n' + Object.entries(positions).map(([k, v]) => `  "${k}": ${JSON.stringify(v)}`).join(',\n') + '\n}\n');
console.log(`${Object.keys(positions).length} Embleme erzeugt.`);
