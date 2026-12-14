// Read the player's pinned resources as data, without executing the skin at build time.
import { readFileSync } from 'node:fs';
import { createHash } from 'node:crypto';

function verified(name, digest) {
  const data = readFileSync(new URL('../../../web/'+name,import.meta.url));
  if (createHash('sha256').update(data).digest('hex') !== digest) throw Error('Asset mismatch: '+name);
  return data;
}
const skin = verified('skin.js','5984bda38b3526ddca9ca0fb2fbed7059a654afd26fef5352eacde4fbb1335f8');
const mark = verified('mark.png','92ace34e3d12d889e6d1bf6b5afee7c440536fa96393b9a8e503c24bf545ec5b');
export const assets = skin.toString('utf8').split('\n')
  .filter(line=>/^globalThis\.Astral(Rig|Atlas|Sky|Glass)=/.test(line))
  .map(line=>line.replace('globalThis.Astral','const Firefly'));
if (assets.length !== 4) throw Error('Incomplete skin');
// DSH also needs the unobstructed portrait area within the wide view.
assets.push('FireflyGlass.views.safe=[309,-45,790,1584];',
  'const FireflyMark="data:image/png;base64,'+mark.toString('base64')+'";');
