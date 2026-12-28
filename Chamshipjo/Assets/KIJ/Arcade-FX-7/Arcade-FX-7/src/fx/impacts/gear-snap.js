import { hex, Rng } from "../../core/index.js";

export const meta = {
  name: "Gear snap",
  desc: "White wedges click together at the anchor point. Short chips kick back toward the cable.",
  tags: ["impacts", "grapple", "anchor", "latch"],
  size: [96, 80], origin: [48, 40], duration: 7/30,
  fps: 30, loop: false, bg: "dark",
  options: { palette: ["#ffffff"], seed: 3 }
};

export function create(o) {
  const rng = new Rng(o.seed), c = hex(o.palette[0]);
  const bits = [-1.3,-0.78,-0.28,0.43,0.93,1.65].map((offset, i) => {
    const a = Math.PI + offset + rng.range(-.16,.16);
    return {x: Math.cos(a), y: Math.sin(a), d: rng.int(18,26), life: rng.int(3,5), big:i%2===1};
  });
  return { draw(p,t) {
    if (t<0 || t>=meta.duration) return;
    const f = Math.floor(t*meta.fps+1e-6);
    if (f<2) {
      const gap = f===0 ? 11 : 4;
      for (const sign of [-1, 1]) {
        const y = sign*gap;
        p.poly([[-7,y+sign*9], [0,y], [7,y+sign*9], [0,y+sign*5]], c);
      }
      p.rect(-2,-2,4,4,c);
      p.poly([[-gap,0], [-gap-12,-1], [-gap-12,2]], c);
      p.poly([[gap,0], [gap+6,-1], [gap+6,2]], c);
    } else if (f===2) {
      p.poly([[-12,0],[-4,-3],[0,-14],[4,-3],[10,0],[4,3],[0,14],[-4,3]],c);
    } else if (f<6) {
      const w=[8,4,2][f-3];
      p.rect(-w/2,-w/2,w,w,c);
      if (f===3) p.rect(-1,-8,2,16,c);
    }
    for (const bit of bits) {
      const k = f-2;
      if (k<0 || k>=bit.life) continue;
      const u = k/(bit.life-1), d = bit.d*(1-.28*(1-u)**2);
      const x = bit.x*d, y = bit.y*d+u*u*3;
      const r = (1-u)*(bit.big?5:3);
      if (k===0) p.beam(x,y,x+bit.x*r,y+bit.y*r,2,c);
      else {
        const w = 1+Math.round(r*.65);
        p.rect(x-w/2,y-w/2,w,w,c);
      }
    }
  }};
}


