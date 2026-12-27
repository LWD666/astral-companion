"""Offline video super-resolution of selected silent takes. Offline tools supplied separately by editor."""
from pathlib import Path
import argparse,hashlib,os,sys,time,subprocess as sp,json
D=Path(__file__).resolve().parent
tools=D/'hdtool'
exe=tools/'realesrgan-ncnn-vulkan.exe'
sizes={'water':49,'sun':43,'glasses':41,'wide':51,'mic':65,'pop':49,'reach':53,'mark':125}
def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def check():
 for f,w in [('realesrgan-ncnn-vulkan.exe','07e49f7cbb4ede01ae4dd4c399d3a7e5846e3d2085c3128eff881e55cb7b1a0c'),
  ('vcomp140.dll','8f72ef2e483465444b2059fc6744d6cb22cd8d8a27f6fa56befd2a42dcd0f78b'),
  ('models/realesr-animevideov3-x2.bin','548a36f9c3f4ab8da56cd3b13badf23968bee207b396dad14d04b830e5f2ab2d'),
  ('models/realesr-animevideov3-x2.param','b88ff4f00ebf019a7fdac17fdd45a7fd3665d37509efc5baf2e4da2e24420a04')]:
    assert digest(tools/f)==w,'Expected the official Windows 20220424 distribution: '+f
def ff(*params):
 sp.run(['ffmpeg','-nostdin','-v','error','-y','-filter_complex_threads','3','-filter_threads','3',*map(str,params)],check=True,cwd=D)
def render(gpu):
 check()
 src=D/'inputs2x';dest=D/'outputs2x';src.mkdir(exist_ok=True);dest.mkdir(exist_ok=True)
 for k,n in sizes.items():
    f=D/'raw'/(k+'.bgra')
    assert f.stat().st_size==1280*720*4*n
    if len(list(src.glob(k+'-*.png')))!=n:
       ff('-f','rawvideo','-s','1280x720','-pixel_format','bgra','-framerate','60','-i',f,
          '-map','0:v:0','-an','-vf','format=rgb24','-threads','3','-compression_level','1','-start_number','0','-frames:v',n,src/(k+'-%03d.png'))
    assert all((src/(k+'-%03d.png'%i)).is_file() for i in range(n))
    print('ready',k,n,flush=True)
 assert len(list(src.iterdir()))==sum(sizes.values())
 with (D/'upscale.log').open('wb') as log:
    cmd=[str(exe),'-i',src.name,'-o',dest.name,'-n','realesr-animevideov3','-s','2','-f','png','-t','512','-j','1:1:2']
    if gpu is not None:cmd+=['-g',str(gpu)]
    proc=sp.Popen(cmd,cwd=D,stdout=log,stderr=log)
    while proc.poll() is None:
       try:proc.wait(timeout=20)
       except sp.TimeoutExpired:print('upscaled',len(list(dest.glob('*.png'))),'of',sum(sizes.values()),flush=True)
    assert proc.returncode==0,proc.returncode
 assert all((dest/(k+'-%03d.png'%i)).is_file() for k,n in sizes.items() for i in range(n))
 print('complete',sum(sizes.values()),flush=True)
def pack():
 # Keep soft shading in faces, stage lighting and tiny star details in the logo.
 # Frame numbers are identical across both inputs, never blended over time.
 dest=D/'sharp';dest.mkdir(exist_ok=True)
 strength={'glasses':.89,'water':.87,'sun':.86,'mic':.82,'pop':.82,'reach':.80,'wide':.75,'mark':.82}
 for k,n in sizes.items():
    strength_now=strength[k]
    f=dest/(k+'.bgra')
    assert all((D/'outputs2x'/(k+'-%03d.png'%i)).is_file() for i in range(n))
    filt="[0:v]format=gbrp[hi];[1:v]scale=2560:1440:flags=lanczos,format=gbrp[base];[hi][base]blend=all_mode=normal:all_opacity="+str(strength_now)+",format=bgra[film]"
    ff('-threads','3','-framerate','60','-start_number','0','-i',D/'outputs2x'/(k+'-%03d.png'),
       '-f','rawvideo','-s','1280x720','-pixel_format','bgra','-framerate','60','-i',D/'raw'/(k+'.bgra'),
       '-filter_complex',filt,'-map','[film]','-an','-frames:v',n,'-threads','2','-f','rawvideo',f)
    assert f.stat().st_size==2560*1440*4*n
    print('packed',k,n,'strength',strength_now,flush=True)
if __name__=='__main__':
 p=argparse.ArgumentParser()
 p.add_argument('--gpu',type=int)
 p.add_argument('--pack',action='store_true')
 opt=p.parse_args()
 if opt.pack:
    pack()
 else:render(opt.gpu)

