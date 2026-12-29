import {hex, Rng, TAU} from "../../core/index.js";

export const meta = {
  name: "Fairy grow", desc: "A small squeeze, then a spreading crown of cream glints around a growing palm. Change seed on each cast.",
  tags: ["growth","magic","fairy","push"], size:[112,112],origin:[56,56],
  fps:30, duration:15/30,loop:false,bg:"dark",options:{palette:["#f8e4b2"],seed:12}
};

const growth = [.4,.31,.25,.37,.62,.92,1.08,1.07,1.03,1,1,1,1,1,1];
const twinkle = [.44,.35,.32,.5,.73,1,1,.82,.59,.34,.14];

// Sample one layout at spawn. All draws in this cast follow the same paths.
export function create(o) {
  const rng = new Rng(o.seed), c = hex(o.palette[0]);
  const stars = [], strokes = [], dust = [];
  const count=rng.int(6,8);
  const lag=[rng.int(0,1),rng.int(1,2),0,4,rng.int(2,3),rng.int(0,3),2,1];
  for(let n=0;n<count;n++) {
    const size=[10,8,7,7,5,5,4,4][n]+rng.int(-1,1);
    let a, radius;
    for(let j=0;j<64;j++) {
      a=rng.range(0,TAU); radius=rng.range(31+size*.4,39.5);
      if(stars.every(s=>Math.cos(a-s.a)<Math.cos((size+s.size+4)/34))) break;
    }
    stars.push({a,radius,size,lag:lag[n],spin:rng.range(-.24,.24),
      lift:rng.range(.6,1.65),drift:rng.range(.2,1.34),aspect:rng.range(.64,.93)});
  }
  const rotation=rng.range(-.85,.85), sweep=rotation<0 ? -.035 : .035;
  for (const base of [-1.40,.06,2.34,3.37]) {
    strokes.push({a:base+rotation+rng.range(-.12,.12), length:(base<1?1.19:.65)*rng.range(.63,1.08),
      r:rng.range(20.5,24.8),w:rng.range(.75,1.14)});
  }
  for(const s of stars.slice(0,rng.int(4,6))) {
    dust.push({a:s.a+rng.sign()*rng.range(.22,.46),r:rng.range(31,36),start:rng.int(4,6),life:rng.int(5,8)});
  }

  return {draw(p,t) {
    const i=Math.floor(t*30+1e-6);
    if(i<0 || i>=growth.length) return;
    const g=growth[i];
    if(i>=2 && i<=9) {
      const w=[1,2,3,4.5,5,4,2.5,1.25][i-2];
      for(const s of strokes) {
        const r=g*s.r+Math.max(0,i-6)*1.6;
        const len=s.length*Math.min(1,(11-i)/4);
        const start=s.a+sweep*(i-6);
        p.arc(Math.max(0,i-7),0,r,u=>w*s.w*4*u*(1-u),start,start+len,c);
      }
    }
    for (const d of dust) {
      const u=(i-d.start)/d.life;
      if(u<0||u>=1) continue;
      const r=d.r*(.91+u*.32);
      const x=Math.round(Math.cos(d.a)*r+u*6),y=Math.round(Math.sin(d.a)*r-4*u);
      p.circle(x+.5,y+.5,u<.5?1.55:.65,c);
    }
    for (const s of stars) {
      const k=i-s.lag;
      if(k<0 || k>=twinkle.length) continue;
      const a=s.a+s.spin*(i-6)/7;
      const x=Math.round(Math.cos(a)*s.radius*g+Math.max(0,i-7)*s.drift);
      const y=Math.round(Math.sin(a)*s.radius*g-Math.max(0,k-6)*s.lift);
      const r=Math.max(1,Math.round(s.size*twinkle[k]));
      for(let j=1-r;j<r;j++) {
        const w=Math.floor(r*s.aspect*(1-Math.abs(j)/r)**2.8);
        p.rect(x-w,y+j,w*2+1,1,c);
      }
    }
  }};
}


