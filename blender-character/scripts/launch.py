"""Run an agent-authored local build in a fresh Blender process per version."""
import argparse, json, os, shutil, subprocess, sys
from pathlib import Path
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
from rank import report, modes, MODES, assess

def locate(explicit=None):
    if explicit:candidates=[explicit]
    else:
        candidates=[os.environ.get('BLENDER_EXE'),shutil.which('blender'),
                    Path.cwd()/'blender.exe', 'D:/blender/blender.exe',
                    '/Applications/Blender.app/Contents/MacOS/Blender']
        folder=Path(os.environ.get('ProgramFiles','C:/Program Files'))/'Blender Foundation'
        if folder.is_dir():candidates.extend(sorted(folder.glob('Blender */blender.exe'),reverse=True))
    for v in candidates:
        if v and Path(v).is_file():return str(Path(v).resolve())
    raise FileNotFoundError('请用 --blender 提供本机 Blender 可执行文件的路径')

def start():
    ap=argparse.ArgumentParser()
    ap.add_argument('brief',type=Path)
    ap.add_argument('builder',type=Path)
    ap.add_argument('--out',required=True,type=Path,help='New output folder, never overwritten')
    ap.add_argument('--base',type=Path,help='Optional local .blend as a starting point')
    ap.add_argument('--blender')
    ap.add_argument('--preview',action='store_true')
    options=ap.parse_args()
    exe=locate(options.blender)
    brief=json.loads(options.brief.read_text(encoding='utf-8-sig'))
    name=brief['name'].strip()
    if not name or len(name)>95 or name[-1] in '. ' or any(c in '<>:"/\\|?*' or ord(c)<32 for c in name):
        raise ValueError('请用简短且不含路径分隔符的作品名')
    if not options.builder.is_file() or options.builder.suffix.lower()!='.py':raise ValueError('需要本地角色建模脚本')
    if options.base and (not options.base.is_file() or options.base.suffix.lower()!='.blend'):raise ValueError('需要本地 .blend 底稿')
    if not brief.get('search','').strip():raise ValueError('请先记录检索情况或离线原因')
    ranking=report(brief)
    if assess(brief)[1]:raise ValueError('参考中有待核对的作品，先标注实际可见性与形象匹配度')
    out=options.out.resolve()
    out.mkdir(parents=True,exist_ok=False)
    (out/'参考与取舍.txt').write_text(ranking,encoding='utf-8')
    py=HERE/'blender_job.py'
    for mode in modes(brief):
        folder=out/MODES[mode]
        folder.mkdir()
        target=folder/f'{name}-{MODES[mode]}.blend'
        cmd=[exe,'--background','--factory-startup','--disable-autoexec']
        def invoke(action,*args):
            print(mode,action,target,flush=True)
            subprocess.run(cmd+['--python-exit-code','1','--python',str(py),'--',action,
                                 str(target),mode,*args],check=True)
        invoke('build',str(options.brief.resolve()),str(options.builder.resolve()),
               str(options.base.resolve()) if options.base else '-', 'preview' if options.preview else 'final')
        invoke('verify')
        for f in [target,folder/'检查.json',*(folder/(key+'.png') for key in ['主视图','正面','侧面','背面'])]:
            if not f.is_file() or f.stat().st_size<20:raise RuntimeError(str(f))
        print('PASS',target,flush=True)

if __name__=='__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    start()
