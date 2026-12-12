"""Editable surfaces and fabrics for Blender. Z up, front -Y. One job per process."""
import bpy as b
import bmesh, math, random
import numpy as np
from math import sin, cos, pi, tau, exp
from mathutils import Vector as V, Matrix, Euler
C=b.context
S=C.scene
root=S.collection
group=root
groups={}
trans=Matrix.Identity(4)
mode=None

def srgb(h):
    h=h.lstrip('#')
    if len(h)!=6:raise ValueError(h)
    def linear(t):return t/12.92 if t<=.04045 else ((t+.055)/1.055)**2.4
    return tuple(linear(int(h[i:i+2],16)/255) for i in (0,2,4))+(1.,)
def layer(name):
 global group
 if name not in groups:
  groups[name]=b.data.collections.new(name);root.children.link(groups[name])
 group=groups[name]
def link(o):
 group.objects.link(o)
 return o
def mesh(name,v,f,m,sub=0,flat=False,orient=True):
 me=b.data.meshes.new(name)
 me.from_pydata(v,[],f)
 if orient:
  bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me);bm.free()
 me.update()
 o=link(b.data.objects.new(name,me))
 if m:me.materials.append(m)
 if not flat:me.polygons.foreach_set("use_smooth",[True]*len(me.polygons))
 if sub:
  mod=o.modifiers.new('曲面精修','SUBSURF');mod.quality=1;mod.use_limit_surface=False;mod.levels=mod.render_levels=sub
 o.matrix_world=trans.copy()
 return o
def joined(name,obs,voxel,sm=5):
 b.ops.object.select_all(action='DESELECT')
 for o in obs:
  o.select_set(True)
 C.view_layer.objects.active=obs[0]
 b.ops.object.join()
 o=C.object;o.name=name
 o.data.remesh_voxel_size=voxel
 o.data.use_remesh_preserve_volume=True
 b.ops.object.voxel_remesh()
 mod=o.modifiers.new('雕刻过渡','SMOOTH');mod.factor=.92;mod.iterations=sm
 b.ops.object.modifier_apply(modifier=mod.name)
 o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons))
 o.select_set(False)
 return o
def grid(name,rows,m,sub=0,closed=True,cap=False,flat=False):
 n=len(rows[0]);k=len(rows);v=[p for r in rows for p in r]
 f=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(k-1) for j in range(n if closed else n-1)]
 if cap:f.extend([tuple(reversed(range(n))),tuple(range((k-1)*n,k*n))])
 return mesh(name,v,f,m,sub,flat)
def ell(name,c,r,m,rot=None,N=32,K=20):
 matx=Euler(rot).to_matrix() if rot else None
 def pt(a,t):
  p=V((r[0]*cos(a)*cos(t),r[1]*sin(a)*cos(t),r[2]*sin(t)))
  return V(c)+(matx@p if matx else p)
 return grid(name,[[pt(j*tau/N,pi*(i/K-.5)*.9995) for j in range(N)] for i in range(K+1)],m,cap=True)
def sample(points,steps=5):
 out=[]
 for i in range(len(points)-1):
  p0,p1,p2,p3=[points[max(0,min(j,len(points)-1))] for j in (i-1,i,i+1,i+2)]
  for h in range(steps):
   t=h/steps
   out.append(tuple(b0+.5*t*((c-a)+t*((2*a-5*b0+4*c-d)+t*(3*(b0-c)+d-a))) for a,b0,c,d in zip(p0,p1,p2,p3)))
 return out+[points[-1]]
def tube(name,pts,m,r=None,step=5,n=12,guide=(0,-1,0),squash=1,warp=None,sub=0):
 if r is not None:pts=[(*p,r[i] if isinstance(r,(tuple,list)) else r) for i,p in enumerate(pts)]
 q=sample(pts,step); rows=[]
 g=V(guide)
 for i,p in enumerate(q):
  T=(V(q[min(len(q)-1,i+1)][:3])-V(q[max(0,i-1)][:3])).normalized()
  A=g-T*g.dot(T)
  if A.length<.005:A=T.orthogonal()
  g=A.normalized();B=T.cross(g)
  row=[]
  for j in range(n):
   a=tau*j/n;t=i/(len(q)-1)
   pt=V(p[:3])+max(.00008,p[3])*(g*(cos(a)*squash)+B*sin(a))*(warp(a,t) if warp else 1)
   row.append(pt)
  rows.append(row)
 return grid(name,rows,m,sub,cap=True)
def profile(name,ps,m,n=64,steps=4,fn=None,cap=True,sub=0):
 rows=[]
 for h,(z,x,y,rx,ry) in enumerate(sample(ps,steps)):
  row=[]
  for i in range(n):
   a=tau*i/n
   p=(x+rx*sin(a),y-ry*cos(a),z)
   if fn:p=fn(a,*p)
   row.append(p)
  rows.append(row)
 return grid(name,rows,m,sub,cap=cap)
def ring(name,c,rx,ry,r,m,wave=0,n=70):
 # Closed path, no overlapping end caps. Surface coordinates follow the band.
 verts=[];fs=[];uv=[];sides=24
 for i in range(n):
  a=pi+tau*i/n
  P=V((c[0]+rx*sin(a),c[1]-ry*cos(a),c[2]+wave*sin(2*a)))
  T=V((rx*cos(a),ry*sin(a),2*wave*cos(2*a))).normalized()
  A=V((sin(a)/rx,-cos(a)/ry,0)).normalized()
  B=A.cross(T)
  for j in range(sides):
   h=tau*j/sides+pi
   verts.append(P+r*(A*cos(h)+B*sin(h)))
   def ix(u,v):return (u%n)*sides+v%sides
   corners=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
   fs.append(tuple(ix(u,v) for u,v in corners))
   uv.extend((tau*u*(rx+ry)/2/n,tau*v*r/sides) for u,v in corners)
 ob=mesh(name,verts,fs,m,orient=False)
 ob.data.uv_layers.new(name='裁片经纬').data.foreach_set('uv',np.asarray(uv,dtype='f').ravel())
 return ob
def G(x,w):return exp(-(x/w)**2)
def smooth(x):return max(0,min(1,x))**2*(3-2*max(0,min(1,x)))
def interp(z,ps):
 for a,d in zip(ps,ps[1:]):
  if a[0]<=z<=d[0]:
   return [x+(y-x)*(z-a[0])/(d[0]-a[0]) for x,y in zip(a[1:],d[1:])]
 return ps[0 if z<ps[0][0] else -1][1:]
def solid(o,d,bev=.0):
 mod=o.modifiers.new('布厚','SOLIDIFY');mod.thickness=d;mod.offset=0
 if bev:
  be=o.modifiers.new('柔边','BEVEL');be.width=bev;be.segments=3
 return o

def node(nt,kind,x,y,title=""):
 n=nt.nodes.new('ShaderNode'+kind)
 n.location=(x,y)
 if title:n.label=title
 return n
def setval(nt,n,k,v):
 if isinstance(v,(float,int,tuple,list)):n.inputs[k].default_value=v
 else:nt.links.new(v,n.inputs[k])
def op(nt,typ,a,c,x,y):
 m=node(nt,'Math',x,y);m.operation=typ
 setval(nt,m,0,a)
 if c is not None:setval(nt,m,1,c)
 return m.outputs[0]
def mixcol(nt,typ,fac,a,c,x,y,title):
 m=node(nt,'MixRGB',x,y,title);m.blend_type=typ
 for i,v in enumerate((fac,a,c)):setval(nt,m,i,v)
 return m.outputs[0]
def noise(nt,vec,freq,d,x,y,title):
 tex=node(nt,'TexNoise',x,y,title)
 setval(nt,tex,'Vector',vec)
 tex.inputs['Scale'].default_value=freq
 tex.inputs['Detail'].default_value=d
 return tex.outputs['Fac']
def bump(nt,s,d,h,normal,x,y,title):
 m=node(nt,'Bump',x,y,title)
 for k,v in [('Distance',d),('Strength',s),('Height',h),('Normal',normal)]:
  if v is not None:setval(nt,m,k,v)
 return m.outputs[0]
def attributes(ob,shade):
 me=ob.data
 att=me.color_attributes.new(name='SkinTone',type='FLOAT_COLOR',domain='POINT')
 arr=np.ones((len(me.vertices),4),np.float32)
 arr[:,:3]=np.clip(shade.reshape(-1,3),.007,1.65)
 att.data.foreach_set('color',arr.ravel())
 me.update()
def flesh(m,body=True,paint=False):
 nt=m.node_tree;p=nt.nodes.get('Principled BSDF')
 for n in list(nt.nodes):
  if n.type in ('TEX_NOISE','BUMP','TEX_COORD'):nt.nodes.remove(n)
 p.location=(850,40);nt.nodes.get('Material Output').location=(1180,10)
 p.inputs['Subsurface Weight'].default_value=.064 if body else .075
 p.inputs['Subsurface Scale'].default_value=.031
 p.inputs['Specular IOR Level'].default_value=.342 if body else .29
 prev=tuple(p.inputs['Base Color'].default_value)
 co=node(nt,'TexCoord',-1500,-290).outputs['Object']
 if paint:
  att=node(nt,'VertexColor',-400,325,'肌腱、褶痕与疤痕色调');att.layer_name='SkinTone'
  prev=mixcol(nt,'MULTIPLY',1.,prev,att.outputs[0],-113,480,'局部肤色')
 fine=noise(nt,co,164,2.7,-1090,-300,'细微皮纹')
 med=noise(nt,co,44,3.,-1090,-585,'真皮起伏')
 spots=noise(nt,co,23,4.,-1090,49,'血色变化')
 cell=node(nt,'TexVoronoi',-1080,-915,'毛孔分布');cell.voronoi_dimensions='3D'
 setval(nt,cell,'Vector',co);cell.inputs['Scale'].default_value=137
 pore=op(nt,'SMOOTH_MIN',cell.outputs[0],.275,-776,-954)
 n=bump(nt,.28 if body else .12,.0021,med,None,-509,-618,'皮表')
 n=bump(nt,.31 if body else .105,.00165,pore,n,-241,-524,'毛孔')
 n=bump(nt,.238 if body else .105,.00126,fine,n,20,-509,'微细法线')
 setval(nt,p,'Normal',n)
 r=node(nt,'ValToRGB',-632,23,'冷暖细斑')
 r.color_ramp.elements[0].color=(.81,.61,.52,1)
 r.color_ramp.elements[1].color=(1.17,1.33,1.38,1)
 setval(nt,r,0,spots)
 col=mixcol(nt,'MULTIPLY',.39 if body else .135,prev,r.outputs[0],228,337,'肤色变化')
 setval(nt,p,'Base Color',col)
 rough=node(nt,'MapRange',268,-74,'高光微分')
 rough.inputs[3].default_value=.338 if body else .446
 rough.inputs[4].default_value=.586 if body else .635
 setval(nt,rough,0,med)
 setval(nt,p,'Roughness',rough.outputs[0])
def gaussian(x,w):return np.exp(-np.square(x/w))
def ease(x):
 x=np.clip(x,0,1);return x*x*(3-2*x)
def patina(rgb,amount,tint):
 rgb*=1+amount[...,None]*(np.array(tint)-1)
def vertex_data(ob):
 me=ob.data
 verts=np.empty(len(me.vertices)*3,dtype=np.float32);norms=np.empty_like(verts)
 me.vertices.foreach_get('co',verts);me.vertices.foreach_get('normal',norms)
 return verts.reshape(-1,3),norms.reshape(-1,3)
def move_surface(ob,points):
 ob.data.vertices.foreach_set('co',np.ascontiguousarray(points,dtype='f').ravel())
 ob.data.update()
def fold_profile(q,r):
 return -gaussian(q,r)+.34*gaussian(q-1.64*r,1.46*r)+.24*gaussian(q+1.84*r,1.4*r)
def crease(delta,rgb,q,r,dep,fade,strength=.5):
 delta+=dep*fold_profile(q,r)*fade
 patina(rgb,gaussian(q,r*1.12)*fade*strength,(.53,.304,.238))
 patina(rgb,gaussian(q-r*1.38,r*1.12)*fade*strength,(1.11,1.14,1.14))
def closed_grid(name,coords,ma,level=0):
 # numpy array [v,u,xyz], outward grid with end caps
 k,n,_=coords.shape
 faces=np.arange(n*(k-1),dtype='i')
 nn=np.where(faces%n==n-1,faces-(n-1),faces+1)
 fs=np.stack([faces,nn,nn+n,faces+n],axis=1).tolist()
 fs.extend([list(range(n-1,-1,-1)),list(range((k-1)*n,k*n))])
 return mesh(name,coords.reshape(-1,3).tolist(),fs,ma,level)

# Interlaced yarn: perpendicular curved threads alternate on top of each other.
def loom(m,name,spacing,ratio=1.0,satin=False):
 mm=m.copy();mm.name=name
 nt=mm.node_tree;p=nt.nodes.get('Principled BSDF')
 for n in list(nt.nodes):
  if n.type in ('TEX_COORD','TEX_NOISE','TEX_WAVE','BUMP'):nt.nodes.remove(n)
 p.location=(1340,126)
 nt.nodes.get('Material Output').location=(1680,98)
 for n in list(nt.nodes):
  if n.type in ('AMBIENT_OCCLUSION','VALTORGB'):n.location.y+=230
 prev=p.inputs['Base Color'].links[0].from_socket if p.inputs['Base Color'].is_linked else tuple(p.inputs['Base Color'].default_value)
 tex=node(nt,'TexCoord',-2440,-80,'裁片坐标')
 uv=tex.outputs['UV']
 fleck=noise(nt,uv,115,2.4,-2230,375,'纤维绒毛')
 wob=node(nt,'TexNoise',-2210,-361,'纱线松紧')
 setval(nt,wob,0,uv);wob.inputs['Scale'].default_value=13.3;wob.inputs['Detail'].default_value=3.0
 mul=node(nt,'VectorMath',-1980,-307)
 mul.operation='SCALE'
 setval(nt,mul,0,wob.outputs['Color']);mul.inputs['Scale'].default_value=.002 if satin else .0058
 rot=node(nt,'VectorMath',-1750,-49)
 rot.operation='ADD';setval(nt,rot,0,uv);setval(nt,rot,1,mul.outputs[0])
 split=node(nt,'SeparateXYZ',-1510,-90,'经纱与纬纱')
 setval(nt,split,0,rot.outputs[0])
 axes=[];phases=[]
 for i,pitch in enumerate([spacing,spacing*ratio]):
  y0=-30-425*i
  ang=op(nt,'MULTIPLY',split.outputs[i],pi/pitch,-1300,y0)
  c=op(nt,'COSINE',ang,None,-1090,y0)
  thread=op(nt,'ABSOLUTE',c,None,-886,y0)
  axes.append(thread);phases.append(c)
 inter=op(nt,'MULTIPLY',phases[0],phases[1],-861,-240)
 if satin:
  dia=op(nt,'ADD',split.outputs[0],split.outputs[1],-1200,-905)
  inter=op(nt,'SINE',op(nt,'MULTIPLY',dia,242.,-978,-905),None,-761,-905)
 join=op(nt,'ADD',op(nt,'MULTIPLY',inter,.46,-584,-275),.5,-382,-275)
 weave=mixcol(nt,'MIX',join,axes[0],axes[1],-115,-98,'经纬交错')
 slip=noise(nt,uv,19.,3.5,-253,292,'手染纱')
 dyed=mixcol(nt,'MULTIPLY',.113,prev,slip,258,687,'低频色差')
 dyed=mixcol(nt,'MULTIPLY',.148 if satin else .204,dyed,weave,540,570,'纱线间隙')
 c=mixcol(nt,'MULTIPLY',.095,dyed,fleck,774,514,'短纤维')
 setval(nt,p,'Base Color',c)
 nt0=bump(nt,.57 if not satin else .33,.0027 if not satin else .00178,weave,None,295,-392,'布面织纹')
 setval(nt,p,'Normal',bump(nt,.33,.00132,fleck,nt0,617,-384,'细密纤维'))
 rg=node(nt,'MapRange',887,-65,'反光与绒感')
 setval(nt,rg,'Value',weave)
 rg.inputs[3].default_value=.45 if satin else .839;rg.inputs[4].default_value=.251 if satin else .511
 setval(nt,p,'Roughness',rg.outputs[0])
 p.inputs['Sheen Weight'].default_value=.203 if satin else .255
 if satin:
  p.inputs['Anisotropic'].default_value=.48
  p.inputs['Metallic'].default_value=.07
  tangent=node(nt,'Tangent',842,-654,'缎面方向')
  tangent.direction_type='UV_MAP'
  setval(nt,p,'Tangent',tangent.outputs[0])
 return mm
def fit_uv(o,n,closed,ma):
 # Average arc lengths minimise stretching; each cylindrical piece has a seam at the back.
 me=o.data
 p,_=vertex_data(o)
 rows=p.reshape(-1,n,3)
 if closed:
  # Use the rear as a seam rather than the front of the leg
  rows=np.roll(rows,n//2,axis=1)
  rows=np.concatenate([rows,rows[:,:1,:]],axis=1)
 su=np.r_[0,np.cumsum(np.median(np.linalg.norm(np.diff(rows,axis=1),axis=2),axis=0))]
 sv=np.r_[0,np.cumsum(np.median(np.linalg.norm(np.diff(rows,axis=0),axis=2),axis=1))]
 ids=np.empty(len(me.loops),dtype='i');me.loops.foreach_get('vertex_index',ids)
 columns=(ids%n+n//2)%n if closed else ids%n
 if closed:
  col=columns[:(len(rows)-1)*n*4].reshape(-1,4)
  sel=col.max(axis=1)-col.min(axis=1)>1
  col[sel]=np.where(col[sel]==0,n,col[sel])
 uv=np.stack([su[columns],sv[ids//n]],axis=1).astype('f')
 me.uv_layers.new(name='裁片经纬').data.foreach_set('uv',uv.ravel())
 me.materials[0]=ma;me.update()
 return o
# small running stitches positioned with local fabric normals
def sew(name,points,ma,r=.003,stroke=.032,gap=.017):
 p=np.array(points)
 lens=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
 allv=[];faces=[];ns=7
 def oncurve(t):return V([float(np.interp(t,lens,p[:,i])) for i in range(3)])
 for a in np.arange(.002,lens[-1]-stroke,stroke+gap):
  start=oncurve(a);end=oncurve(a+stroke);ax=(end-start).normalized()
  side=ax.orthogonal().normalized();ac=ax.cross(side)
  j=len(allv)
  for q,w in [(0,.06),(.104,.86),(.5,1.),(.897,.86),(1,.06)]:
   for i in range(ns):
    allv.append(start.lerp(end,q)+w*r*(cos(tau*i/ns)*side+sin(tau*i/ns)*ac))
  for k in range(4):
   for i in range(ns):
    u=j+k*ns
    faces.append((u+i,u+(i+1)%ns,u+(i+1)%ns+ns,u+i+ns))
 return mesh(name,allv,faces,ma)
def raised(f,u,v,step=.0002,d=.023):
 u,v=float(u),float(v)
 p=V(f(u,v))
 a=V(f(u+step,v))-V(f(u-step,v))
 h=V(f(u,v+step))-V(f(u,v-step))
 N=a.cross(h).normalized()
 return p+N*d
def flyaway(o,wool):
 # Fibre loops on the cuffs. Sparse to keep the silhouette readable.
 prng=random.Random(470)
 vs,ns=vertex_data(o)
 positions=[];faces=[]
 for i in prng.sample(range(len(vs)),min(3700,len(vs))):
  p=V(vs[i]);n=V(ns[i]);a=prng.random()*tau
  u=n.orthogonal().normalized();v=n.cross(u)
  d=u*cos(a)+v*sin(a);b0=n.cross(d)
  h=prng.uniform(.003,.015);w=prng.uniform(.006,.021)
  count=len(positions)
  for j in range(5):
   t=j*.25
   pt=p+n*(h*sin(pi*t)-.002)+d*((t-.5)*w)+b0*(h*.3*sin(pi*t*2))
   delta=b0*.00168
   positions.extend([pt-delta,pt+delta])
   if j:faces.append((count+2*j-2,count+2*j-1,count+2*j+1,count+2*j))
 return mesh('表面 · 纤维圈绒',positions,faces,wool,orient=False)


def mat(name,h,kind='plain',rough=.54,metal=0.,pitch=.011,paint=False):
    """Mode-aware shader. Use fit_uv on woven panels and attributes on painted skin."""
    m=b.data.materials.new(name)
    m.diffuse_color=srgb(h)
    m.use_nodes=True
    nt=m.node_tree
    p=nt.nodes.get('Principled BSDF')
    base=srgb(h)
    p.inputs['Base Color'].default_value=base
    p.inputs['Roughness'].default_value=rough
    p.inputs['Metallic'].default_value=metal
    p.inputs['Specular IOR Level'].default_value=.28
    if kind=='ink':
        p.inputs['Specular IOR Level'].default_value=.04
    elif mode=='anime':
        # World normal ramp works in Cycles, including CPU and background renders.
        norm=node(nt,'NewGeometry',-990,110,'表面法线')
        dot=node(nt,'VectorMath',-777,120,'受光角')
        dot.operation='DOT_PRODUCT'
        setval(nt,dot,0,norm.outputs['Normal'])
        dot.inputs[1].default_value=(-.42,-.55,.72)
        ramp=node(nt,'ValToRGB',-483,120,'动漫 · 分层阴影')
        rc=ramp.color_ramp
        rc.interpolation='CONSTANT'
        rc.elements[0].color=tuple(c*f for c,f in zip(base[:3],(.52,.46,.64)))+(1.,)
        rc.elements[1].position=.55
        rc.elements[1].color=base
        rc.elements.new(.12).color=tuple(c*f for c,f in zip(base[:3],(.81,.75,.86)))+(1.,)
        setval(nt,ramp,0,dot.outputs['Value'])
        for target in ('Base Color','Emission Color'):setval(nt,p,target,ramp.outputs[0])
        p.inputs['Emission Strength'].default_value=.32
    elif kind in ('skin','face'):
        flesh(m,kind=='skin',paint)
    elif kind in ('cotton','silk'):
        satin=kind=='silk'
        if pitch<=0:raise ValueError('pitch must be positive')
        woven=loom(m,name+' / 织物',pitch,.64 if satin else 1.08,satin)
        b.data.materials.remove(m)
        woven.name=name
        return woven
    return m
