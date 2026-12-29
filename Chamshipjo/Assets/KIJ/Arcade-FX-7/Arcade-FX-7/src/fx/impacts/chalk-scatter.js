import {hex, Rng} from "../../core/index.js";

export const meta = {
  name: "Chalk scatter",
  desc: "Two frames of contact, then an uneven spray of cream chips. Use a different seed per hit.",
  tags: ["impacts","baseball","hit"], size: [192,144], origin: [96,72],
  fps: 30, duration: 8/30, loop: false, bg: "dark",
  options: {palette: ["#f8e4b2"], seed: 9}
};

// The four exported rows use seeds 9, 7, 10, 24. Pass a new seed to createFx per strike.
export function create(o) {
  const R = new Rng(o.seed), c = hex(o.palette[0]);
  const side = R.sign(), aim = R.range(-.47,.22), fan = R.range(.58,1.21);
  const bits = [];
  function add(shape, offset, d, r, life, lag=0, trail=0) {
    const a = aim + side*offset;
    bits.push({shape, dx:Math.cos(a), dy:Math.sin(a), d, r, life, lag, trail,
      reach:R.range(10,21), drift:R.range(-6,6), fall:R.range(2,8)});
  }
  add("head", 0, R.range(31,38), 6, 6, 0, 1);
  add("chip", fan, R.range(25,36), 7, 5, 0, 1);
  add("chip", fan+R.range(.32,.56), R.range(16,24), R.int(3,5), 3);
  add("chip", -R.range(.68,1.76), R.range(21,34), R.int(5,7), 5, 0, 1);
  add("chip", R.range(2.2,3.92), R.range(19,32), R.int(4,6), R.int(4,6), 0, 1);
  add("dust", -R.range(1.97,2.91), R.range(19,27), 4, 4);
  add("dust", R.range(1.61,2.39), R.range(13,20), 3.6, 4, 1);
  add("dust", -R.range(.26,.58), R.range(18,29), R.range(3,4), 4);
  add("dust", R.range(.1,.37), R.range(16,26), R.range(2,4), 4, 1);
  add("dust", R.range(2.68,3.64), R.range(12,21), 2.5, 3, R.int(0,1));
  if(R.chance(.6)) add("dust", fan+.12, R.range(15,23), 2.75, 4, 2);

  function diamond(p,x,y,r) {
    for(let j=1-r; j<r; ++j) {
      const w=r-1-Math.abs(j);
      p.rect(x-w,y+j,w*2+1,1,c);
    }
  }
  return {draw(p,t) {
    if(t<0 || t>=meta.duration) return;
    const f = Math.floor(t*meta.fps+1e-6);
    if(f<2) {
      diamond(p,0,0,16);
      p.poly([[-25,5],[4,-5],[36,-7],[-2,5]],c);
      for(const x of [-1,1]) for(const y of [-1,1])
        p.beam(x*12,y*12,x*19,y*19,4.5,c);
      return;
    }
    for(const b of bits) {
      const k=f-2-b.lag;
      if(k<0 || k>=b.life) continue;
      const u=k/(b.life-1), s=b.d+b.reach*(1-(1-u)**2);
      const x=Math.round(b.dx*s-b.dy*b.drift*u);
      const y=Math.round(b.dy*s+b.dx*b.drift*u+b.fall*u*u);
      const r=Math.round(1+(b.r-1)*(1-u**1.85));
      if(k===0 && b.trail && b.d>22) {
        if(b.shape==="head") p.poly([[8*b.dx,8*b.dy],[x-b.dy*3,y+b.dx*3],[x+b.dy*3,y-b.dx*3]],c);
        else p.beam(x*.34,y*.34,x*.64,y*.64,2.6,c);
      }
      if(b.shape==="chip") diamond(p,x,y,r);
      else p.circle(x+.5,y+.5,r===1?.65:r,c);
    }
  }};
}



