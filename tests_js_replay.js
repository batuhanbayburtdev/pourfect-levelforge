// Replays every Python-found solution using the SAME pour rules as the web game.
const pack = JSON.parse(require('fs').readFileSync('out/levels.json','utf8'));
const CAP = pack.capacity;
const topRun = t => { if(!t.length) return [null,0]; const c=t[t.length-1]; let n=1; while(n<t.length && t[t.length-1-n]===c) n++; return [c,n]; };
let bad = 0;
for (const L of pack.levels) {
  const tubes = L.tubes.map(t=>t.slice());
  for (const [i,j] of L.solution) {
    const a=tubes[i], b=tubes[j]; const [c,run]=topRun(a);
    if(!a.length || b.length>=CAP || (b.length && b[b.length-1]!==c)) { bad++; console.log('illegal move L'+L.id); break; }
    const k=Math.min(run, CAP-b.length); for(let n=0;n<k;n++){a.pop(); b.push(c);}
  }
  const ok = tubes.every(t=>!t.length || (t.length===CAP && t.every(x=>x===t[0])));
  if(!ok || L.solution.length!==L.par){ bad++; console.log('FAIL L'+L.id); }
}
console.log(bad? 'FAILED '+bad : 'all '+pack.levels.length+' levels replay to solved in JS, length == par');
