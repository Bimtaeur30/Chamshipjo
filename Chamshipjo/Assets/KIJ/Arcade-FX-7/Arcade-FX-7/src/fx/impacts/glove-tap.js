import { hex, Rng } from "../../core/index.js";

export const meta = {
  name: "Glove tap",
  desc: "A short, hard jab. The center clears two frames in to leave room for the next punch.",
  tags: ["impacts", "glove", "hit", "combo"],
  size: [96, 80], origin: [48, 40], duration: 7/30,
  fps: 30, loop: false, bg: "dark",
  options: { palette: ["#f8e4b2"], seed: 2 }
};

export function create(o) {
  const rng = new Rng(o.seed), c = hex(o.palette[0]);
  const tilt = rng.range(-0.5, 0.45), lean = rng.sign();
  const chips = [];
  function add(offset, reach, size, life, puff, lag = 0) {
    const a = tilt + lean * offset;
    chips.push({ dx: Math.cos(a), dy: Math.sin(a), reach, size, life, puff, lag,
      drift: rng.range(-2, 3) });
  }
  add(0, rng.int(19, 23), 3.3, 5, true);
  add(rng.range(0.66, 1.38), rng.int(16, 20), 4, 4, false);
  add(-rng.range(0.8, 1.7), rng.int(12, 18), 3, 4, false);
  add(rng.range(2.24, 2.76), rng.int(15, 20), 3, 3, false);
  add(-rng.range(2.07, 2.84), rng.int(10, 14), 2.1, 3, true, 1);
  add(rng.range(0.25, 0.46), rng.int(11, 16), 1.9, 3, true, 1);

  function diamond(p, x, y, r) {
    for (let j=1-r; j<r; j++) {
      const w = r-1-Math.abs(j);
      p.rect(x-w, y+j, w*2+1, 1, c);
    }
  }
  return { draw(p, t) {
    if (t<0 || t>=meta.duration) return;
    const f = Math.floor(t*meta.fps + 1e-6);
    // Two identical frames give a short hold without freezing the other punches.
    if (f<2) {
      diamond(p, 0, 0, 7);
      const {dx, dy} = chips[0];
      p.poly([[-10*dx,-10*dy],[2*dy,-2*dx],[14*dx,14*dy],[-2*dy,2*dx]],c);
      for (const chip of chips.slice(1,4))
        p.beam(chip.dx*8, chip.dy*8, chip.dx*11, chip.dy*11, 2, c);
      return;
    }
    for (const {dx,dy,reach,size,life,puff,lag,drift} of chips) {
      const k = f - 2 - lag;
      if (k<0 || k>=life) continue;
      const u = k/(life-1), d = reach*(1-0.38*(1-u)**2);
      const x = Math.round(dx*d - dy*drift*u), y = Math.round(dy*d + dx*drift*u + 2*u*u);
      const r = Math.round(1+(size-1)*(1-u**1.45));
      if (k===0 && !lag && reach>17) p.beam(x*.35,y*.35,x*.75,y*.75,1.6,c);
      if (puff) p.circle(x+.5, y+.5, r===1 ? .65 : r+.25, c);
      else diamond(p,x,y,r);
    }
  }};
}


