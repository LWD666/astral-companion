"""Build the 3K proof and 1080p full-rate local player media without audio."""
import sys,hashlib,subprocess as sp,json
from pathlib import Path
D=Path(__file__).resolve().parent
N=420
frames=[D/'master3k'/('%04d.bgra'%n) for n in range(N)]
assert all(f.stat().st_size==3072*1728*4 for f in frames)
dest=D/'assets';dest.mkdir(exist_ok=True)
def encode(w,q,level,out,preset,maxrate,buf,threads):
    return ['-map','0:v:0','-an','-vf',f'scale={w}:-2:flags=lanczos+accurate_rnd:out_color_matrix=bt709:in_range=pc:out_range=tv,format=yuv420p,setsar=1',
        '-c:v','libx264','-preset',preset,'-threads',str(threads),'-profile:v','high','-level:v',level,
        '-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709','-g','60','-keyint_min','10','-refs','3','-bf','2',
        '-crf',str(q),'-maxrate',maxrate,'-bufsize',buf,'-movflags','+faststart','-video_track_timescale','60000','-metadata','title=ROBIN / SUMMER LIVE',str(out)]
jobs={'fullhd':(1920,15.0,'4.2',dest/'premiere-1080.mp4','medium','22M','12M',5),
      'master':(3072,14.5,'5.2',dest/'premiere-3k.mp4','medium','56M','30M',6)}
names=sys.argv[1:] or list(jobs)
args=['ffmpeg','-hide_banner','-nostdin','-v','error','-y','-filter_threads','2','-f','rawvideo','-pixel_format','bgra','-s','3072x1728','-framerate','60','-i','pipe:0']
for key in names:args+=encode(*jobs[key])
with sp.Popen(args,stdin=sp.PIPE) as proc:
    for j,f in enumerate(frames):
        proc.stdin.write(f.read_bytes())
        if j%100==99:print('encoded',j+1,flush=True)
    proc.stdin.close()
    assert proc.wait()==0
for key in names:
    w,_,_,out,*unused=jobs[key]
    data=out.read_bytes()
    v,=json.loads(sp.check_output(['ffprobe','-v','error','-count_frames','-show_streams','-of','json',str(out)]))['streams']
    assert v['codec_type']=='video' and v['codec_name']=='h264' and v['avg_frame_rate']==v['r_frame_rate']=='60/1' and int(v['nb_read_frames'])==N and float(v['duration'])==7
    assert v['width']==w and v['height']==w*9//16 and v['pix_fmt']=='yuv420p'
    assert data.index(b'moov')<data.index(b'mdat')
    if key=='fullhd':assert len(data)<24000000
    print(out.name,len(data),w,v['height'],v['duration'],hashlib.sha256(data).hexdigest(),flush=True)

