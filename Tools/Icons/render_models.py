"""
Chụp icon màu từ chính model đồ vật của game (Blender nền, nền trong), cộng 3 hình nặn bằng khối cơ bản (bong bóng chat, Coin, dấu chân).
    blender -b --python Tools/Icons/render_models.py -- <thư mục ra> <phần> <số phần> [tên icon ...]     (vd "ra 0 1" = chụp hết 1 lượt)
Sau đó chạy Tools/Icons/sticker.py để viền giấy.
Chụp vật phẩm xoay (GDD G89): thêm biến SPIN=<số khung>,<độ lệch mỗi bên>,<cỡ ảnh>: mỗi món ra <tên>_00.png ... đèn đứng yên theo mắt nhìn, món quay, mặt ngoài phủ bóng
nên vệt sáng trượt theo. Ghép thành 1 tấm bằng Tools/Icons/item_sheets.py.
"""
import bpy,sys,math
from mathutils import Vector,Matrix
import os
P=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/PawAI/Resources/Garden/Props/')
SPIN=[int(v) for v in os.environ['SPIN'].split(',')] if 'SPIN' in os.environ else None
ARG=sys.argv[sys.argv.index('--')+1:]; OUT=ARG[0]; ONLY=set(ARG[3:])   # tên icon, bỏ trống = tất cả
part,parts=int(ARG[1]),int(ARG[2])
J=[('feed','Prop_FoodBowl+Prop_Kibble',25,32),('ball','Toy_Ball',25,20),('out','Walk_Signpost',20,10,.42),('train','Dummy_0',20,8,.3),('diary','NotebookStump',12,52,.45),('mail','Mailbox',38,14,.45),
('kibble','Shop_Kibble',25,12),('fish','Shop_Fish',25,30),('apple','Prop_Apple',25,20),('milk','Shop_Milk',25,12),('pate','Shop_Pate',25,25),('porridge','Shop_Porridge',25,30),
('fire','Shop_FireworksBig',25,15),('lantern','Shop_SkyLantern',25,8),('med','Shop_Medicine',25,12),('vita','Shop_Vitamin',25,12),('energy','Shop_EnergyDrink',25,12),('bag','Prop_FruitBasket',25,25),('chest','Prop_TreasureChest',30,20),
('chat',None,-14,6),('coin',None,24,8),('paw',None,-12,14),('gift','GiftBox',30,20),
('strawberry','Prop_Strawberry',25,12),('carrot','Prop_Carrot',25,12),('blueberry','Prop_Blueberry',25,22),('pumpkin','Prop_Pumpkin',25,24),
('fireworksmall','Shop_FireworksSmall',25,15),('strongmedicine','Shop_StrongMedicine',25,12),('bubbletoy','Toy_BubbleMachine',35,12),('bath',None,0,8),('feather',None,-12,6)]
FACE={'med':8,'strongmedicine':8,'energy':10,'vita':15,'apple':8,'coin':0,'pate':15}   # xoay: mặt nhãn nằm giữa quãng xoay
def mat(c,rough=.5):
    m=bpy.data.materials.new('m'); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*[((int(c[i:i+2],16)/255)**2.2) for i in (1,3,5)],1); b.inputs['Roughness'].default_value=rough; return m
def blob(loc,sc,m,seg=48):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=24,location=loc); o=bpy.context.object; o.scale=sc; bpy.ops.object.shade_smooth(); o.data.materials.append(m); return o
def slab(pts,depth,bev,m,y=0):
    c=bpy.data.curves.new('c','CURVE'); c.dimensions='2D'; c.fill_mode='BOTH'; c.extrude=depth; c.bevel_depth=bev; c.bevel_resolution=6
    s=c.splines.new('POLY'); s.points.add(len(pts)-1); s.use_cyclic_u=True
    for p,q in zip(s.points,pts): p.co=(*q,0,1)
    o=bpy.data.objects.new('s',c); bpy.context.collection.objects.link(o); o.rotation_euler=(math.pi/2,0,0); o.location=(0,y,0); c.materials.append(m); return o
def rrect(w,h,r,n=12):
    out=[]
    for cx,cy,a in ((w-r,h-r,0),(-w+r,h-r,90),(-w+r,-h+r,180),(w-r,-h+r,270)):
        out+=[(cx+r*math.cos(math.radians(a+90*i/n)),cy+r*math.sin(math.radians(a+90*i/n))) for i in range(n+1)]
    return out
def paw(m,s,y,dep=.16):
    blob((0,y,-.28*s),(.46*s,dep,.36*s),m); blob((-.22*s,y,-.4*s),(.24*s,dep*.95,.22*s),m); blob((.22*s,y,-.4*s),(.24*s,dep*.95,.22*s),m)
    for x,z,r in ((-.56,.12,.19),(-.21,.42,.21),(.21,.42,.21),(.56,.12,.19)): blob((x*s,y,z*s),(r*s,dep*.9,r*1.22*s),m)
def build(n):
    if n=='chat':
        w=mat('#7CC4DE'); d=mat('#FFFFFF')
        p=rrect(1,.72,.42); 
        i=max(range(len(p)),key=lambda k:-p[k][1]*10-abs(p[k][0]+.58)); p=p[:i+1]+[(-.78,-1.12),(-.16,-.72)]+p[i+1:] if False else p
        slab(p,.16,.08,w); slab([(-.62,-.5),(-.1,-.6),(-.72,-1.1)],.12,.08,w)
        for x in (-.46,0,.46): blob((x,-.26,0),(.15,.08,.15),d)
    if n=='coin':
        g=mat('#F4B02E',.3); l=mat('#FFD66B',.3); c=[(math.cos(t*math.tau/64),math.sin(t*math.tau/64)) for t in range(64)]
        slab(c,.12,.07,g); slab([(.8*x,.8*y) for x,y in c],.02,.02,l,-.19); paw(mat('#C97A12',.4),.78,-.2,.08)
    if n=='bath':   # cụm bọt xà phòng: quả lớn + vài quả nhỏ, chấm sáng góc trên trái
        w=mat('#A9DDF5',.12); w2=mat('#CDEDFB',.12); s=mat('#FFFFFF',.2)
        for x,z,r,m in ((-.2,-.12,.6,w),(.52,.12,.42,w2),(.12,.62,.32,w),(-.68,.52,.2,w2),(.62,-.52,.22,w)): blob((x,0,z),(r,r*.7,r),m); blob((x-.38*r,-.66*r,z+.42*r),(.2*r,.08*r,.15*r),s)
    if n=='feather':   # cần lông vũ: cán gỗ chéo, chùm lông hồng tím
        st=blob((-.38,0,-.42),(.07,.07,.78),mat('#B5763F')); st.rotation_euler=(0,math.radians(42),0)
        blob((.13,-.02,.13),(.13,.12,.13),mat('#F6C945'))
        for a,l,c in ((12,.62,'#F06FA8'),(48,.74,'#F9A3C8'),(84,.62,'#8E6FF0')):
            t=math.radians(a); o=blob((.13+math.sin(t)*l*.75,-.03*(a/40),.13+math.cos(t)*l*.75),(.17,.07,l*.72),mat(c)); o.rotation_euler=(0,t,0)
    if n=='paw': paw(mat('#6B3F1E'),1,0,.2)
for k,row in enumerate(J):
    if k%parts!=part: continue
    name,f,yaw,pitch=row[:4]
    if ONLY and name not in ONLY: continue
    cut=row[4] if len(row)>4 else 0
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene
    if f:
        for g in f.split('+'): bpy.ops.import_scene.fbx(filepath=P+g+'.fbx')
        if '+' in f:
            for o in bpy.data.objects:
                if o.name.startswith('Bite'): o.scale=[o.scale[0]*1.55,o.scale[1]*1.55,o.scale[2]*1.3]; o.location.z+=.035
            ob=[]; print('##',[(o.name,[round(v,2) for v in o.dimensions],[round(v,2) for v in o.location]) for o in ob])
    else: build(name)
    for im in bpy.data.images:   # model mới để ảnh ở ModelTextures, không kèm trong FBX
        q=os.path.join(P,'../../ModelTextures',os.path.basename(im.filepath.replace('\\','/')))
        if im.source=='FILE' and not im.packed_file and not os.path.exists(bpy.path.abspath(im.filepath)) and os.path.exists(q): im.filepath=os.path.abspath(q); im.reload()
    bpy.context.view_layer.update()
    pts=[]
    if cut:
        import bmesh
        ob=[o for o in bpy.data.objects if o.type=='MESH']; zs=[(o.matrix_world@v.co).z for o in ob for v in o.data.vertices]; z0=min(zs)+(max(zs)-min(zs))*cut
        for o in ob:
            b=bmesh.new(); b.from_mesh(o.data); iv=o.matrix_world.inverted(); r=bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=iv@Vector((0,0,z0)),plane_no=(o.matrix_world.transposed().to_3x3()@Vector((0,0,1))),clear_inner=True)
            try: bmesh.ops.edgeloop_fill(b,edges=[e for e in r['geom_cut'] if isinstance(e,bmesh.types.BMEdge)])
            except Exception as ex: print(ex)
            b.to_mesh(o.data); b.free()
        bpy.context.view_layer.update()
    dg=bpy.context.evaluated_depsgraph_get()
    for o in list(bpy.data.objects):
        if o.type in('MESH','CURVE'):
            e=o.evaluated_get(dg); me=e.to_mesh(); pts+=[o.matrix_world@v.co for v in me.vertices]
            if o.type=='MESH' and f:
                bpy.context.view_layer.objects.active=o
                for p in o.data.polygons: p.use_smooth=True
                o.data.use_auto_smooth=True; o.data.auto_smooth_angle=1.0
        elif o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
    for m in bpy.data.materials:
        if f and m.use_nodes:
            b=[n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED']
            if b:
                b=b[0]; b.inputs['Metallic'].default_value=0
                for l in list(b.inputs['Metallic'].links)+list(b.inputs['Roughness'].links): m.node_tree.links.remove(l)
                b.inputs['Roughness'].default_value=.55
                a=b.inputs['Base Color'].links
                if a:
                    s=a[0].from_socket; h=m.node_tree.nodes.new('ShaderNodeHueSaturation'); h.inputs['Saturation'].default_value=1.2; h.inputs['Value'].default_value=1.05 if SPIN else 1.25
                    m.node_tree.links.new(s,h.inputs['Color']); m.node_tree.links.new(h.outputs['Color'],b.inputs['Base Color'])
    def sun(v,e,col=(1,1,1)):
        l=bpy.data.lights.new('l','SUN'); l.energy=e; l.angle=.5; l.color=col; o=bpy.data.objects.new('l',l); sc.collection.objects.link(o); o.rotation_euler=(R@Vector(v)).to_track_quat('Z','Y').to_euler()
    w=bpy.data.worlds.new('w'); w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,.97,.92,1); w.node_tree.nodes['Background'].inputs[1].default_value=.75; sc.world=w
    sc.render.engine='CYCLES'; sc.cycles.samples=56 if SPIN else 40; sc.cycles.max_bounces=3 if SPIN else 12; sc.cycles.use_adaptive_sampling=True; sc.cycles.adaptive_threshold=.03 if SPIN else .01; sc.cycles.use_denoising=False; sc.render.film_transparent=True; sc.view_settings.view_transform='Standard'; sc.render.use_persistent_data=bool(SPIN)
    sc.render.resolution_x=sc.render.resolution_y=SPIN[2] if SPIN else 320; sc.render.threads_mode='FIXED'; sc.render.threads=1; sc.render.image_settings.color_mode='RGBA'
    def view(yaw):
        y,p=math.radians(yaw),math.radians(pitch)
        d=Vector((math.sin(y)*math.cos(p),-math.cos(y)*math.cos(p),math.sin(p))); return d,d.to_track_quat('Z','Y').to_matrix()
    def box(R):
        L=[R.transposed()@v for v in pts]; return [min(v[i] for v in L) for i in range(3)],[max(v[i] for v in L) for i in range(3)]
    def shoot(d,R,c,size,file):
        for o in list(bpy.data.objects):
            if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
        cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=size*1.06; co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co)
        co.matrix_world=Matrix.Translation(c+d*size*4)@R.to_4x4(); cam.clip_end=size*20; cam.clip_start=size*.01; sc.camera=co
        sun((-.6,.9,.8),2.2 if SPIN else 2.6,(1,.96,.88)); sun((.9,.1,.5),.7,(1,.9,.8))
        if SPIN:   # dải đèn studio hẹp, đứng yên theo mắt nhìn: chỉ thấy trong lớp phủ bóng
            l=bpy.data.lights.new('l','AREA'); l.shape='RECTANGLE'; l.size=size*.35; l.size_y=size*3.2; l.energy=size*size*150; o=bpy.data.objects.new('l',l); sc.collection.objects.link(o); o.visible_diffuse=False
            at=Vector((-.75,.35,1)).normalized()*size*2.2; o.matrix_world=Matrix.Translation(c+R@at)@(R@at.to_track_quat('Z','Y').to_matrix()@Matrix.Rotation(math.radians(-18),3,'Z')).to_4x4()
        sc.render.filepath=os.path.join(OUT,file+'.png'); bpy.ops.render.render(write_still=True)
    if not SPIN:
        d,R=view(yaw); lo,hi=box(R)
        shoot(d,R,R@Vector([(a+b)/2 for a,b in zip(lo,hi)]),max(hi[0]-lo[0],hi[1]-lo[1]),name); continue
    for m in bpy.data.materials:
        b=[n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'] if m.use_nodes else []
        if b: b[0].inputs['Coat Weight'].default_value=.55; b[0].inputs['Coat Roughness'].default_value=.16; b[0].inputs['Roughness'].default_value=min(.5,b[0].inputs['Roughness'].default_value)
    yaw=FACE.get(name,yaw)
    n,wide,_=SPIN; views=[view(yaw-wide+2*wide*k/(n-1)) for k in range(n)]
    axis=Vector([(min(v[i] for v in pts)+max(v[i] for v in pts))/2 for i in range(3)])   # trục xoay giữa món, mọi khung cùng cỡ
    half=0
    for d,R in views:
        lo,hi=box(R); q=R.transposed()@axis; half=max(half,hi[0]-q.x,q.x-lo[0],hi[1]-q.y,q.y-lo[1])
    for k,(d,R) in enumerate(views): shoot(d,R,axis,half*2,'%s_%02d'%(name,k))
