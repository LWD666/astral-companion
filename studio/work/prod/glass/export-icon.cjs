// Rebuild the icon from the editable SVG using librsvg/sharp.
// Run in this directory with Sharp installed or supply its absolute module path.
const fs=require('node:fs'),sharp=require(process.argv[2]||'sharp');
const svg=fs.readFileSync('astral.svg','utf8');
const sizes=[16,20,24,32,40,48,64,96,128,256];
const compact=svg
  .replace(/<g id="(?:refraction|filaments|fireflies)"[^>]*>[\s\S]*?<\/g>/g,'')
  .replace('<g id="star-core">','<g id="star-core" transform="translate(245 218) scale(1.21) translate(-245 -218)">')
  .replace(/stroke-width="(12|9|23|18|15|3\.8)"/g,(a,d)=>'stroke-width="'+({12:19,9:18,23:32,18:29,15:26,3.8:6})[d]+'"');
function dib(bytes,n){
  const line=Math.ceil(n/32)*4,mask=40+n*n*4,out=Buffer.alloc(mask+line*n);
  out.writeUInt32LE(40);out.writeUInt32LE(n,4);out.writeUInt32LE(n*2,8);
  out.writeUInt16LE(1,12);out.writeUInt16LE(32,14);out.writeUInt32LE(n*n*4,20);
  for(let row=0;row<n;row++) for(let x=0;x<n;x++){
    const from=((n-1-row)*n+x)*4, to=40+(row*n+x)*4;
    out[to]=bytes[from+2];out[to+1]=bytes[from+1];out[to+2]=bytes[from];
    out[to+3]=bytes[from+3];
    if(bytes[from+3]===0)out[mask+row*line+(x>>3)]|=128>>(x%8);
  }
  return out;
}
async function build(){
  const images=[],samples=[];
  const header=Buffer.alloc(6+sizes.length*16);
  header.writeUInt16LE(1,2);header.writeUInt16LE(sizes.length,4);
  let offset=header.length;
  for(const n of [...sizes,512]){
    const raster=sharp(Buffer.from(n<=32?compact:svg),{density:n<=64?72:216})
      .resize(n,n,{kernel:sharp.kernel.lanczos3}).ensureAlpha();
    const png=await raster.clone().png().toBuffer();
    if(n===512){fs.writeFileSync('astral.png',png);continue;}
    if(n<=64)samples.push({input:png,left:10+sizes.indexOf(n)*76,top:40-Math.round(n/2)});
    const bytes=n<=64?dib(await raster.raw().toBuffer(),n):png;
    const i=6+images.length*16;
    header[i]=header[i+1]=n===256?0:n;
    header.writeUInt16LE(1,i+4);header.writeUInt16LE(32,i+6);
    header.writeUInt32LE(bytes.length,i+8);header.writeUInt32LE(offset,i+12);
    images.push(bytes);offset+=bytes.length;
  }
  fs.writeFileSync('astral.ico',Buffer.concat([header,...images]));
  const sheets=await Promise.all(['#12233f','#f6f9fa'].map(background=>
    sharp({create:{width:548,height:82,channels:4,background}}).composite(samples).png().toBuffer()));
  await sharp({create:{width:548,height:164,channels:4,background:'#fff'}})
    .composite(sheets.map((input,i)=>({input,left:0,top:82*i}))).png().toFile('size-check.png');
}
build().catch(e=>{console.error(e);process.exitCode=1});
