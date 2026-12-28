import {hex} from "../../core/index.js";

export const meta = {
  name: "Plunger wave", desc: "A single white circle expands and thins at the contact point.",
  tags: ["impact", "plunger", "ring"], size: [96,96], origin: [48,48],
  fps: 30, duration: 11/30, loop: false, bg: "dark", options: {palette:["#ffffff"]}
};

const radius = [6,13,20,26,31,35,38,40,41,42,43];
const width = [3,3.25,3.25,3,2.75,2.4,2,1.75,1.5,1.25,1.05];
export function draw(p,t,o) {
  const i = Math.floor(t*30 + 1e-6);
  if (i<0 || i>=radius.length) return;
  p.ring(0,0,radius[i],width[i],hex(o.palette[0]));
}


