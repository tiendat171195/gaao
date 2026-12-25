"""
Hình mặt ô vuông "Săn quái" của thẻ Ra ngoài (Resources/UI/Tiles/hunt.jpg): Chúa Nấm + đàn quái chương 1, dựng từ model của game.
    blender -b --python Tools/Icons/render_tiles.py -- <file ra .png>
Hình "Đi dạo" (walk.jpg) cắt từ ảnh Docs/art/41_sau_goc_may.jpg, ô "Trước mặt".
"""
import bpy,sys,math,os,random
from mathutils import Vector
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/PawAI/Resources/')
OUT=sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; random.seed(4)
def add(path,x,y,h,yaw=0,tex=None,tint=None):
    old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=R+path+'.fbx'); new=[o for o in bpy.data.objects if o not in old]
    for o in [o for o in new if o.type in('LIGHT','CAMERA')]: bpy.data.objects.remove(o); 
    new=[o for o in bpy.data.objects if o not in old]; ms=[o for o in new if o.type=='MESH']
    lods=[o for o in ms if 'LOD' in o.name and not 'LOD0' in o.name]
    for o in lods: bpy.data.objects.remove(o)
    new=[o for o in bpy.data.objects if o not in old]; ms=[o for o in new if o.type=='MESH']; bpy.context.view_layer.update()
    t=os.path.join(R,'ModelTextures',(tex or os.path.basename(path))+'_Albedo.jpg')
    for o in ms:
        for p in o.data.polygons: p.use_smooth=True
        if os.path.exists(t):
            m=bpy.data.materials.new(path); m.use_nodes=True; n=m.node_tree; b=n.nodes['Principled BSDF']; i=n.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(t)
            s=n.nodes.new('ShaderNodeHueSaturation'); s.inputs['Saturation'].default_value=1.15; s.inputs['Value'].default_value=1.2
            n.links.new(i.outputs[0],s.inputs['Color']); mul=n.nodes.new('ShaderNodeMixRGB'); mul.blend_type='MULTIPLY'; mul.inputs[0].default_value=1 if tint else 0; mul.inputs[2].default_value=(*(tint or (1,1,1)),1); n.links.new(s.outputs[0],mul.inputs[1]); n.links.new(mul.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.6; o.data.materials.clear(); o.data.materials.append(m)
    c=[o.matrix_world@Vector(v) for o in ms for v in o.bound_box]; lo=[min(v[k] for v in c) for k in range(3)]; hi=[max(v[k] for v in c) for k in range(3)]
    e=bpy.data.objects.new('e',None); sc.collection.objects.link(e); e.location=((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]); bpy.context.view_layer.update()
    for o in new:
        if o.parent is None and o is not e: o.parent=e; o.matrix_parent_inverse=e.matrix_world.inverted()
    k=h/(hi[2]-lo[2]); e.scale=(k,k,k); e.rotation_euler=(0,0,math.radians(yaw)); e.location=(x,y,0)
    print('##',path,[round(b-a,2) for a,b in zip(lo,hi)],os.path.exists(t))
g=bpy.data.materials.new('g'); g.use_nodes=True; n=g.node_tree; b=n.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=1
z=n.nodes.new('ShaderNodeTexNoise'); z.inputs['Scale'].default_value=5; z.inputs['Detail'].default_value=8; r=n.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color=(.045,.13,.025,1); r.color_ramp.elements[1].color=(.16,.34,.06,1); r.color_ramp.elements[0].position=.35; r.color_ramp.elements[1].position=.68
n.links.new(z.outputs[0],r.inputs[0]); n.links.new(r.outputs[0],b.inputs['Base Color'])
bpy.ops.mesh.primitive_plane_add(size=60,location=(0,18,0)); bpy.context.object.data.materials.append(g)
M='Battle/Monsters/'
add(M+'Mon_MushroomKing',0,1.2,2.3,0); 
for f,x,y,h,a,t in (('Mon_Mushroom',-1.2,-.3,.95,18,(1,.3,.22)),('Mon_Mushroom',1.28,-.15,.88,-22,(1,.42,.2)),('Mon_Slime',-.42,-1.2,.62,10,(.42,.95,.4)),('Mon_Bat',.72,-1.0,.6,-18,(.66,.5,1))): add(M+f,x,y,h,a,tint=t)
for x,y,h in ((-2.9,3.4,3.1),(2.9,3.2,2.9),(-1.7,5.4,3.6),(1.8,5.6,3.4),(-4.6,6,3.9),(4.6,6,3.8),(-2.6,1.4,1.0),(2.6,1.2,.9),(0,8,4.4)): add('Garden/Models/Plant_Mushroom',x,y,h,random.uniform(0,360))
w=bpy.data.worlds.new('w'); w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.36,.55,.42,1); w.node_tree.nodes['Background'].inputs[1].default_value=1.0; sc.world=w
def sun(rot,e,col): l=bpy.data.lights.new('l','SUN'); l.energy=e; l.angle=.15; l.color=col; o=bpy.data.objects.new('l',l); o.rotation_euler=[math.radians(v) for v in rot]; sc.collection.objects.link(o)
sun((48,8,-38),3.4,(1,.93,.78)); sun((60,0,150),.8,(.7,.85,1))
cam=bpy.data.cameras.new('c'); cam.lens=60; co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); co.location=(0,-7.2,2.1); co.rotation_euler=(Vector((0,1,.92))-co.location).to_track_quat('-Z','Y').to_euler(); sc.camera=co
sc.render.engine='CYCLES'; sc.cycles.samples=int(os.environ.get('SPP','48')); sc.cycles.use_denoising=False; sc.view_settings.view_transform='Standard'
sc.view_layers[0].use_pass_mist=True; w.mist_settings.start=8; w.mist_settings.depth=14
sc.use_nodes=True; t=sc.node_tree; rl=[x for x in t.nodes if x.type=='R_LAYERS'][0]; cp=[x for x in t.nodes if x.type=='COMPOSITE'][0]; mx=t.nodes.new('CompositorNodeMixRGB'); mx.inputs[2].default_value=(.42,.62,.5,1); ml=t.nodes.new('CompositorNodeMath'); ml.operation='MULTIPLY'; ml.inputs[1].default_value=.85
t.links.new(rl.outputs['Mist'],ml.inputs[0]); t.links.new(ml.outputs[0],mx.inputs[0]); t.links.new(rl.outputs['Image'],mx.inputs[1]); t.links.new(mx.outputs[0],cp.inputs[0])
sc.render.resolution_x,sc.render.resolution_y=768,680; sc.render.filepath=OUT; bpy.ops.render.render(write_still=True)
