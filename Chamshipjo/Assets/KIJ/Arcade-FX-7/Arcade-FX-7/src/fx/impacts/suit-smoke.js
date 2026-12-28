import { Rng, hex } from "../../core/index.js";

export const meta = {
  name: "Suit smoke",
  desc: "A pale blue jet splits into narrow slanted flecks and vanishes.",
  tags: ["smoke", "trail", "flight", "jet"], size: [96,80], origin: [64,40],
  duration: 11/30, fps: 30, loop: false, bg: "dark",
  options: { palette: ["#a8e6ff"], seed: 23 }
};

export function create(o) {
  const rng = new Rng(o.seed), c = hex(o.palette[0]), side = rng.sign();
  const bits = [];
  function jet(x,dx,dy,len,width,life,lag=0) {
    bits.push({x,dx,dy,len,width,life,lag,lift:rng.range(1,4),turn:rng.range(-.32,.32)});
  }
  jet(0,rng.range(17,24),side*rng.range(2,7),rng.range(18,24),5.3,11);
  jet(-4,rng.range(19,29),-side*rng.range(9,14),rng.range(8,13),3.6,9);
  jet(-7,rng.range(24,31),side*rng.range(6,12),rng.range(6,10),3.5,8);
  jet(-4,rng.range(12,19),-side*rng.range(6,10),rng.range(5,8),2,6,1);
  jet(-2,rng.range(14,22),side*rng.range(11,17),rng.range(4,8),2.7,7,2);
  return {draw(p,t) {
    if (t<0 || t>=meta.duration) return;
    const f=Math.floor(t*meta.fps+1e-6);
    for (const b of bits) {
      const u=(f-b.lag)/b.life;
      if(u<0 || u>=1) continue;
      const x=b.x-b.dx*u*(2-u)+(b.x===0?Math.min(f,1)*8*(1-u):0), y=b.dy*u*(1.45-.45*u)-b.lift*u*u;
      const len=b.len*(1-u)**1.46+1, h=b.width*(1-u**1.6);
      const point=(s,v)=>[x-len*s,y+len*s*(.17+b.turn*u)+v*h];
      if (h<1.5) p.line(x,y,...point(.75,0),c);
      else p.poly([point(0,-.56),point(.19,.45),point(.56,.44),point(1,.1),point(.36,-.55)],c);
    }
  }};
}


