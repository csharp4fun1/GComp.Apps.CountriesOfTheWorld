// Erzeugt die statischen Länderdaten der App aus öffentlichen Quellen:
//   wwwroot/data/outlines.json  Umrisse als SVG-Pfade (Natural Earth 1:10m über world-atlas)
//   wwwroot/flags/*.svg         Flaggen (flag-icons)
// Welche Länder verarbeitet werden, bestimmt wwwroot/data/countries.json.
import { copyFileSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { geoAzimuthalEqualArea, geoCentroid } from 'd3-geo';
import { mergeArcs, feature } from 'topojson-client';

const require = createRequire(import.meta.url);
const here = dirname(fileURLToPath(import.meta.url));
const wwwroot = join(here, '../../src/GComp.Apps.CountriesOfTheWorld/wwwroot');
const countries = JSON.parse(readFileSync(join(wwwroot, 'data/countries.json'), 'utf8'));
const world = JSON.parse(readFileSync(require.resolve('world-atlas/countries-10m.json'), 'utf8'));
const geometries = world.objects.countries.geometries;

const SIZE = 1000;       // längere Seite des Umrisses in SVG-Einheiten
const TOLERANCE = 1.3;   // Vereinfachung (Douglas-Peucker) in SVG-Einheiten
const MIN_RING = 3;      // kleinere Inseln entfallen, sofern das Land größere Teile hat
const ALWAYS_KEEP = 40;  // so viele der größten Teile bleiben immer erhalten

// Überseegebiete und abgelegene Inseln machen den Umriss unkenntlich.
// Nur Landesteile, deren Mittelpunkt in [West, Süd, Ost, Nord] liegt, werden gezeigt.
const FRAME = {
  AU: [112, -44, 154, -9], BR: [-75, -34, -34.5, 6], CL: [-76, -56.5, -66, -17], CR: [-86, 8, -82, 12],
  CO: [-80, -5, -66, 13], EC: [-82, -6, -75, 2], ES: [-10, 36, 5, 44], FJ: [176, -20, 182, -15.5],
  FR: [-6, 41, 10, 52], GQ: [8, 0.5, 12, 4], JP: [128.3, 30, 146, 46], MU: [57, -21, 58, -19],
  MX: [-117.5, 14, -86, 33], NL: [3, 50, 8, 54], NO: [4, 57, 32, 72], NZ: [166, -48, 179, -34],
  PT: [-10, 36, -6, 43], SC: [55, -5, 56.5, -3.5], US: [-125, 24, -66, 50], VE: [-74, 0, -59, 12.5],
  ZA: [16, -35, 33, -22],
};

// Atolle und Zwergstaaten, deren Umriss nur aus Punkten oder einem groben Vieleck besteht.
// Sie fehlen in outlines.json und kommen dadurch im Umriss-Modus nicht vor.
const UNRECOGNIZABLE = new Set(['FM', 'KI', 'MC', 'MH', 'MV', 'NR', 'PW', 'SM', 'TO', 'TV', 'VA']);

// Natural Earth zeichnet Grenzen nach tatsächlicher Kontrolle. Diese Gebiete werden
// dem Staat zugeordnet, zu dem sie völkerrechtlich mehrheitlich gezählt werden.
const ABSORB = {
  CY: ['N. Cyprus', 'Cyprus U.N. Buffer Zone'],
  KZ: ['Baikonur'],
  SO: ['Somaliland'],
};
const CRIMEA = [32, 44, 37, 46.3];

const inside = ([lon, lat], [w, s, e, n]) => {
  const x = lon < w && lon + 360 <= e ? lon + 360 : lon;
  return x >= w && x <= e && lat >= s && lat <= n;
};
const polygonsOf = g => g.type === 'Polygon' ? [g.arcs] : g.arcs;
const asGeometry = arcs => ({ type: 'Polygon', arcs });
const centroid = arcs => geoCentroid(feature(world, asGeometry(arcs)));
const byName = name => {
  const hit = geometries.find(g => g.properties.name === name);
  if (!hit) throw new Error(`Gebiet fehlt in den Quelldaten: ${name}`);
  return hit;
};

function polygonsFor(country) {
  const base = country.code === 'XK'
    ? byName('Kosovo')
    : geometries.find(g => g.id === country.isoNumeric && g.type);
  if (!base) throw new Error(`Kein Umriss für ${country.code}`);
  let arcs = polygonsOf(base);

  const extra = (ABSORB[country.code] ?? []).flatMap(name => polygonsOf(byName(name)));
  if (country.code === 'RU') arcs = arcs.filter(p => !inside(centroid(p), CRIMEA));
  if (country.code === 'UA') {
    const russia = geometries.find(g => g.id === '643');
    const crimea = polygonsOf(russia).filter(p => inside(centroid(p), CRIMEA));
    if (crimea.length === 0) throw new Error('Krim nicht in den Quelldaten gefunden');
    extra.push(...crimea);
  }

  let polygons = extra.length
    ? mergeArcs(world, [...arcs, ...extra].map(asGeometry)).arcs
    : arcs;
  const frame = FRAME[country.code];
  if (frame) polygons = polygons.filter(p => inside(centroid(p), frame));
  if (polygons.length === 0) throw new Error(`Ausschnitt entfernt alles: ${country.code}`);
  return feature(world, { type: 'MultiPolygon', arcs: polygons }).geometry.coordinates;
}

function simplify(points) {
  // Douglas-Peucker, iterativ. Der Ring wird am entferntesten Punkt geteilt.
  const keep = new Uint8Array(points.length);
  const last = points.length - 1;
  let far = 0, max = -1;
  points.forEach((p, i) => {
    const d = Math.hypot(p[0] - points[0][0], p[1] - points[0][1]);
    if (d > max) { max = d; far = i; }
  });
  keep[0] = keep[far] = keep[last] = 1;
  const stack = [[0, far], [far, last]];
  while (stack.length) {
    const [a, b] = stack.pop();
    const [ax, ay] = points[a], [bx, by] = points[b];
    const len = Math.hypot(bx - ax, by - ay);
    let index = -1, distance = TOLERANCE;
    for (let i = a + 1; i < b; i++) {
      const [x, y] = points[i];
      const d = len === 0 ? Math.hypot(x - ax, y - ay)
        : Math.abs((bx - ax) * (ay - y) - (ax - x) * (by - ay)) / len;
      if (d > distance) { distance = d; index = i; }
    }
    if (index > 0) { keep[index] = 1; stack.push([a, index], [index, b]); }
  }
  return points.filter((_, i) => keep[i]);
}

const extentOf = points => {
  const xs = points.map(p => p[0]), ys = points.map(p => p[1]);
  return [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
};

function outline(country) {
  const coordinates = polygonsFor(country);
  const [lon, lat] = geoCentroid({ type: 'MultiPolygon', coordinates });
  const project = geoAzimuthalEqualArea().rotate([-lon, -lat]).translate([0, 0]).scale(1e5).precision(0);
  const rings = coordinates.flat().map(ring => ring.map(p => project(p)));

  const [x0, y0, x1, y1] = extentOf(rings.flat());
  const scale = SIZE / Math.max(x1 - x0, y1 - y0);
  const scaled = rings
    .map(ring => ring.map(([x, y]) => [(x - x0) * scale, (y - y0) * scale]))
    .map(points => {
      const [a, b, c, d] = extentOf(points);
      return { points, size: Math.max(c - a, d - b) };
    })
    .sort((a, b) => b.size - a.size)
    .filter((ring, i) => ring.size >= MIN_RING || i < ALWAYS_KEEP);

  const path = scaled.map(({ points }) => {
    let simple = simplify(points).map(p => p.map(Math.round));
    if (new Set(simple.map(String)).size < 3) {
      // Winzige Insel: als kleines Viereck erhalten, damit sie sichtbar bleibt.
      const [x, y] = simple[0];
      simple = [[x - 1, y], [x, y - 1], [x + 1, y], [x, y + 1], [x - 1, y]];
    }
    let [px, py] = simple[0];
    let d = `M${px} ${py}l`;
    d += simple.slice(1, -1).map(([x, y]) => {
      const step = `${x - px} ${y - py}`;
      [px, py] = [x, y];
      return step;
    }).join(' ');
    return d + 'z';
  }).join('');

  return { w: Math.round((x1 - x0) * scale), h: Math.round((y1 - y0) * scale), d: path };
}

const outlines = Object.fromEntries(countries
  .filter(c => !UNRECOGNIZABLE.has(c.code))
  .map(c => [c.code, outline(c)]));
writeFileSync(join(wwwroot, 'data/outlines.json'),
  '{\n' + Object.entries(outlines).map(([k, v]) => `"${k}":${JSON.stringify(v)}`).join(',\n') + '\n}\n');

const flags = join(wwwroot, 'flags');
mkdirSync(flags, { recursive: true });
readdirSync(flags).filter(f => f.endsWith('.svg')).forEach(f => rmSync(join(flags, f)));
for (const { code } of countries) {
  const file = `${code.toLowerCase()}.svg`;
  copyFileSync(require.resolve(`flag-icons/flags/4x3/${file}`), join(flags, file));
}
console.log(`${countries.length} Länder verarbeitet.`);
