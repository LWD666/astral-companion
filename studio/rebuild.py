"""Rebuild the local gallery and DSH package; optionally compile the native x64 companion."""
import argparse, hashlib, json, subprocess, sys
from pathlib import Path

root=Path(__file__).resolve().parent
prod=root/'work'/'prod'
def run(file,*args):
    subprocess.run([sys.executable,'-B','-X','utf8',str(prod/file),*args],cwd=prod,check=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def check(section):
    expected=json.loads((root/'SHA256.json').read_text('utf-8'))[section]
    for rel,h in expected.items():
        p=root/rel
        if not p.is_file() or sha(p)!=h: raise RuntimeError('SHA-256 mismatch: '+rel)
    print('PASS',section,len(expected))
if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--windows',action='store_true')
    parser.add_argument('--edited',action='store_true',help='Skip hashes for a deliberately modified source tree.')
    args=parser.parse_args()
    if not args.edited:check('source')
    run('make.py')
    run('shared/combine.py')
    run('combined-dsh/build.py','--zip')
    run('combined-dsh/build.py','--check','--zip')
    if not args.edited:check('rebuilt')
    if args.windows:run('combined-win/build.py','--tests')
    print('完成。没有安装、启动或替换任何客户端。')
