import { Rng, hex } from "../../core/index.js";

export const meta = {
  name: "Clone smoke",
  desc: "A torn ribbon of cream smoke splits into uneven, windblown shreds.",
  tags: ["smoke", "trail", "flight", "clone"], size: [96,80], origin: [64,40],
  duration: 11/30, fps: 30, loop: false, bg: "dark",
  options: { palette: ["#f8e4b2"], seed: 17 }
};

// The leading edge leans into the flight. Two notches let the wake break up without fading.
const ribbon = [[.39,-.62],[.16,.48],[-.12,.52],[-.32,.94],[-.67,.74],[-1.36,1.05],[-.84,.11],[-1.61,-.19],[-.69,-.42],[-1.02,-1.01],[-.2,-.88]];
const wisp = [[.5,-.3],[.1,.57],[-.55,.81],[-1.56,.6],[-.65,.05],[-.97,-.78]];
const flake = [[.45,-.45],[.25,.56],[-.49,.76],[-1.17,.07],[-.33,-.65]];

export function create(o) {
  const rng = new Rng(o.seed), c = hex(o.palette[0]), side = rng.sign();
  const bits = [];
  function shred(delay,life,x,dx,dy,w,h,shape) {
    bits.push({delay,life,x,dx,dy,w,h,shape,flip:rng.sign(),bend:rng.range(-.35,.35),lift:rng.range(4,10)});
  }
  shred(0,11,0,rng.range(8,14),side*rng.range(4,10),rng.range(14,18),rng.range(5,6.6),ribbon);
  shred(0,9,-5,rng.range(7,15),-side*rng.range(10,20),rng.range(8,11),rng.range(3,5),wisp);
  shred(1,8,-6,rng.range(14,22),side*rng.range(10,19),rng.range(5,9),3.7,flake);
  shred(2,6,-10,rng.range(13,22),-side*rng.range(2,6),6,2.6,wisp);
  if(rng.chance(.65)) shred(2,7,-1,10,-side*rng.range(11,20),4,2.6,flake);
  return { draw(p,t) {
    if(t<0 || t>=meta.duration) return;
    const f=Math.floor(t*meta.fps+1e-6);
    for(const b of bits) {
      const u=(f-b.delay)/b.life;
      if(u<0 || u>=1) continue;
      const x=b.x-b.dx*u*(2-u)+(b.x===0?Math.min(f,1)*6*(1-u):0), y=b.dy*u*(1.5-.5*u)-b.lift*u*u;
      const w=b.w*(1-u), h=b.h*(1-u**1.8)*(.8+.32*Math.min(1,5*u));
      const slope=-.16+b.bend*u;
      p.poly(b.shape.map(([s,v])=>[x+s*w,y+v*h*b.flip+s*w*slope]),c);
    }
  }};
}


