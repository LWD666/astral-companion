"""Decode only the selected *video* intervals, isolating cut boundaries for motion compensation."""
from pathlib import Path
import sys,subprocess,concurrent.futures,time,hashlib,json
D=Path(__file__).resolve().parent
raw=D/'raw'
raw.mkdir(exist_ok=True)
video=Path(sys.argv[1])
assert video.is_file()
print('PV',hashlib.sha256(video.read_bytes()).hexdigest())
# Start/end inclusive, measured in frames on the 30 Hz master. No flow across edits.
clips={'water':(87,111),'sun':(948,969),'glasses':(1470,1490),
       'wide':(2305,2330),'mic':(2331,2363),'pop':(2364,2388),
       'reach':(2844,2870),'mark':(3546,3670)}
def decode(item):
    name,(lo,hi)=item
    start=time.monotonic()
    # Integer crop selection is relative to the original ordered video frames.
    dst=raw/(name+'.bgra')
    rate=1 if name=='mark' else 2
    n=(hi-lo)*rate+1
    if dst.is_file() and dst.stat().st_size==1280*720*4*n: return
    vf='trim=start_frame=%d:end_frame=%d,setpts=PTS-STARTPTS'%(lo,hi+1)
    if rate==2:
        vf+=',tpad=stop_mode=clone:stop=3,minterpolate=fps=60:mi_mode=mci:mc_mode=aobmc:me_mode=bidir:me=epzs:mb_size=16:vsbmc=1:scd=fdiff:scd_threshold=12'
    vf+=',scale=iw:ih:in_color_matrix=bt709:out_range=pc,format=bgra'
    subprocess.run(['ffmpeg','-loglevel','error','-nostdin','-y','-threads','3','-i',str(video),'-map','0:v:0','-an','-sn','-filter_threads','2','-vf',vf,'-frames:v',str(n),'-f','rawvideo',str(dst)],check=True)
    assert dst.stat().st_size==1280*720*4*n,(dst,dst.stat().st_size,n)
    print(name,n,'frames',round(time.monotonic()-start,1),'s',flush=True)
with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
    list(pool.map(decode,clips.items()))
subprocess.run(['ffmpeg','-v','error','-y','-i',str(D.parents[1]/'festival-wide.png'),'-vf','scale=2160:1216:force_original_aspect_ratio=increase,crop=2160:1216,gblur=sigma=12','-frames:v','1','-pix_fmt','bgra','-f','rawvideo',str(raw/'beach.bgra')],check=True)
print('Ready')
