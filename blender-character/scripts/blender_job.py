"""Entry for background Blender. No socket, live UI handlers, or remote code."""
import sys, json, runpy, math
from pathlib import Path
import bpy as b
import numpy as np
from mathutils import Vector as V
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
action,dst,mode,*args=sys.argv[sys.argv.index('--')+1:]
target=Path(dst)
folder=target.parent

def load(path):
    b.ops.wm.open_mainfile(filepath=str(path),load_ui=False,use_scripts=False)

def verify():
    load(target)
    s=b.context.scene
    if s.get('建模版本')!=mode:raise ValueError('版本标记不符')
    if s.camera is None or s.camera.type!='CAMERA':raise ValueError('主相机无效')
    vertices=faces=0
    for me in b.data.meshes:
        vertices+=len(me.vertices)
        faces+=len(me.polygons)
        v=np.empty(3*len(me.vertices),dtype=np.float32)
        me.vertices.foreach_get('co',v)
        if not np.isfinite(v).all():raise ValueError('坐标异常 '+me.name)
    if not faces or not any(o.type=='MESH' and not o.hide_render and len(o.data.polygons)
                            for o in b.context.view_layer.objects):
        raise ValueError('没有可渲染的网格')
    files=[x.name for x in b.data.images if x.source in {'FILE','TILED','MOVIE','SEQUENCE'}
           and not x.packed_file and not len(x.packed_files)]
    libs=[x.name for x in b.data.libraries]
    result=dict(blender=b.app.version_string,mode=mode,scene=s.name,vertices=vertices,faces=faces,
                meshes=len(b.data.meshes),materials=len(b.data.materials),armatures=len(b.data.armatures),
                camera=s.camera.name,external_images=files,libraries=libs)
    (folder/'检查.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print('REOPEN',result,flush=True)
    if files or libs:print('请检查仍需外部文件的图像或链接库，确认可用后再交付。')

def setup(s,k,options,preview):
    b.context.view_layer.update()
    graph=b.context.evaluated_depsgraph_get()
    pieces=options.get('objects',b.context.view_layer.objects)
    bounds=[]
    for o in pieces:
        if o.type not in ('MESH','CURVE','FONT','SURFACE','META') or o.hide_render:continue
        e=o.evaluated_get(graph)
        bounds.extend(e.matrix_world@V(x) for x in e.bound_box)
    if not bounds:raise ValueError('构建函数未提供可拍摄的对象')
    def extrema(fn):return V([fn(v[i] for v in bounds) for i in range(3)])
    lo=extrema(min);hi=extrema(max)
    size=(hi-lo).length
    if not math.isfinite(size) or size<1e-6:raise ValueError('包围盒无效')
    focus=(lo+hi)*.5
    k.layer('展示 | 相机与灯光')
    aspect=.8
    shots={}
    def camera(name,view,center=None,scale=None):
        if name in shots or not name or not all(c.isalnum() or c in ' -_' for c in name):raise ValueError(name)
        data=b.data.cameras.new(name)
        o=k.link(b.data.objects.new(name,data))
        data.type='ORTHO'
        data.clip_start=size*.0005
        data.clip_end=size*30
        v=V(view).normalized()
        if v.length==0:raise ValueError(name)
        rot=(-v).to_track_quat('-Z','Y')
        o.rotation_euler=rot.to_euler()
        pos=V(center) if center is not None else focus
        o.location=pos+v*size*2
        local=[rot.inverted()@(pt-pos) for pt in bounds]
        data.ortho_scale=float(scale) if scale else 2.18*max(max(abs(p.x)/aspect,abs(p.y)) for p in local)
        if data.ortho_scale<=0:raise ValueError('相机取景范围需为正')
        shots[name]=o
        o.hide_set(True)
    camera('主视图',options.get('view',(.23,-1,.08)))
    camera('正面',(0,-1,0))
    camera('侧面',(1,0,0))
    camera('背面',(0,1,0))
    for label,spec in options.get('details',{}).items():camera(label,*spec)
    if not options.get('keep_lights'):
        for o in s.objects:
            if o.type=='LIGHT':o.hide_render=True
        for name,offset,power,col,rad in [
          ('主光',(-.64,-.87,1.),19,'FFEDDE',.61),
          ('柔光',(.67,-.52,.4),6.2,'C4D9FF',.72),
          ('轮廓光',(.33,.61,.73),17,'DDEAFF',.39)]:
            d=b.data.lights.new(name,'AREA')
            lamp=k.link(b.data.objects.new(name,d))
            lamp.location=focus+size*V(offset)
            lamp.rotation_euler=(focus-lamp.location).to_track_quat('-Z','Y').to_euler()
            d.shape='DISK';d.energy=power*size**2;d.size=rad*size;d.color=k.srgb(col)[:3]
            lamp.hide_set(True)
        s.world=b.data.worlds.new('摄影棚')
        s.world.color=k.srgb(options.get('background','26344A'))[:3]
        s.world.use_nodes=True
        bg=next(n for n in s.world.node_tree.nodes if n.type=='BACKGROUND')
        bg.inputs['Color'].default_value=(*s.world.color,1.)
    s.camera=shots['主视图']
    s.render.engine='CYCLES'
    s.cycles.device='CPU'
    s.cycles.max_bounces=5
    s.cycles.samples=5 if preview else int(options.get('samples',24 if mode=='anime' else 40))
    s.cycles.use_denoising=True
    s.render.resolution_percentage=100
    s.render.resolution_x,s.render.resolution_y=(480,600) if preview else (1440,1800)
    s.render.image_settings.file_format='PNG'
    s.render.use_file_extension=True
    s.render.use_border=False
    s.render.filepath='//主视图.png'
    s.render.film_transparent=bool(options.get('transparent',False))
    s.view_settings.view_transform='AgX'
    s.view_settings.look='AgX - Medium High Contrast'
    if b.context.screen:
        for area in b.context.screen.areas:
            if area.type!='VIEW_3D':continue
            sp=area.spaces.active
            sp.region_3d.view_location=focus
            sp.region_3d.view_distance=size*1.29
            sp.region_3d.view_rotation=s.camera.rotation_euler.to_quaternion()
            sp.region_3d.view_perspective='ORTHO'
            sp.overlay.show_overlays=False
            sp.shading.type='SOLID'
            sp.shading.color_type='MATERIAL'
    return shots

def build():
    brief_path,source,base,stage=args
    job=json.loads(Path(brief_path).read_text(encoding='utf-8-sig'))
    if base!='-':load(base)
    else:b.ops.wm.read_factory_settings(use_empty=True)
    import character_kit as k
    k.mode=mode
    job['mode']=mode;job['preview']=stage=='preview'
    sys.path.insert(1,str(Path(source).parent))
    build_fn=runpy.run_path(source,run_name='character_source')['build']
    opts=build_fn(k,job) or {}
    s=b.context.scene
    s['建模版本']=mode
    s['角色']=job['name']
    b.data.texts.new('造型参考与取舍').write((folder.parent/'参考与取舍.txt').read_text(encoding='utf-8'))
    shots=setup(s,k,opts,job['preview'])
    b.context.preferences.filepaths.save_version=0
    b.context.preferences.filepaths.file_preview_type='NONE'
    if any(i.source=='FILE' and i.filepath and not i.packed_file for i in b.data.images):
        b.ops.file.pack_all()
    b.ops.wm.save_as_mainfile(filepath=str(target),compress=True,relative_remap=True)
    s.render.use_persistent_data=True
    for name,cam in shots.items():
        s.camera=cam
        s.render.filepath=str(folder/(name+'.png'))
        b.ops.render.render(write_still=True,scene=s.name)

if action=='build':build()
elif action=='verify':verify()
else:raise ValueError(action)
