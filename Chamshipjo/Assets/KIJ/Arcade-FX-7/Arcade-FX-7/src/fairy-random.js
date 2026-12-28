import {createFx, Rng} from './core/index.js';
import * as fairy from './fx/impacts/fairy-grow.js';

// Match the four exported animations. Do not repeat a cast back-to-back.
const seeds = [12, 3, 9, 24];
const rng = new Rng(Date.now());
let previous = -1;
export function nextFairyVariant() {
  previous = previous < 0 ? rng.int(0,3) : (previous + rng.int(1,3)) % 4;
  return {tag:'grow-'+(previous+1), seed:seeds[previous]};
}
export function spawnFairy(options = {}) {
  return createFx(fairy,{...options,seed:nextFairyVariant().seed});
}
