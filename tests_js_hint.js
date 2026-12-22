// The in-page hint solver (A*) must find the optimal move count (= par) for every level,
// and its path must replay to a solved board under the web game's pour rules.
const fs = require('fs');
const html = fs.readFileSync('web/template.html', 'utf8');
const src = html.split('/*SOLVER_START*/')[1].split('/*SOLVER_END*/')[0];
eval(src + '; globalThis.solveFrom = solveFrom; globalThis.applyS = applyS; globalThis.isSolvedS = isSolvedS;');
const pack = JSON.parse(fs.readFileSync('out/levels.json', 'utf8'));
let bad = 0, worst = 0;
for (const L of pack.levels) {
  const t0 = Date.now();
  const path = solveFrom(L.tubes.map(t => t.slice()), pack.capacity, 200000);
  const ms = Date.now() - t0; worst = Math.max(worst, ms);
  let s = L.tubes.map(t => t.slice());
  if (path) for (const [i, j] of path) s = applyS(s, i, j, pack.capacity);
  if (!path || path.length !== L.par || !isSolvedS(s, pack.capacity)) { bad++; console.log('FAIL level', L.id, path && path.length, 'par', L.par); }
}
console.log(bad ? 'FAILED ' + bad : 'hint solver: all ' + pack.levels.length + ' levels optimal (== par) and replay solved; slowest ' + worst + ' ms');
