"""Blender 4.5 • Two Santas. Run with blender -b -t 6 -P tailor.py.
The artist file retains the labelled pieces and cloth materials. Export a copy
of each moving part, with soft contact shading baked into the palette UVs.
"""
import bpy, bmesh, sys, os, math
from math import sin, cos, pi, sqrt, atan2, radians
from mathutils import Vector as Vec
from pathlib import Path

HERE=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
def rgb(h):
    return tuple(((n/255+.055)/1.055)**2.4 if n>10 else n/3294.6 for n in bytes.fromhex(h))
palette=dict(
    cherry='c9293b',cranberry='85192e',candy='ff5342',spruce='087167',needle='074644',mint='35ac8e',
    cream='fff1cd',flax='edc694',fur='fff5e3',curl='f4ddbf',shade='c5a28d',gold='f4ad35',glint='ffdb73',
    amber='bb6023',boot='392231',leather='673033',edge='944532',sole='251d2a',
    skin='ffbb87',rose='f6826d',blush='ff9574',berry='d73338',iris='2a1924',white='fffdf0',
    mouth='65182b',tongue='fd7164',holly='1b6641',leaf='4e9e55',flame='f27927',moss='164446',
    ocean='18455a',scarf='f8a22c',sea='41c3aa',paper='f4c889',blue='3d899a')
mats={}
for name,h in palette.items():
    m=bpy.data.materials.new(name);m.use_nodes=True
    m.diffuse_color=(*rgb(h),1)
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value=.83
    if name in ('gold','glint','amber'):
        bs.inputs['Metallic'].default_value=.61
        bs.inputs['Roughness'].default_value=.30
    elif name in ('iris','rose','berry','boot','leather'):
        bs.inputs['Roughness'].default_value=.31 if name=='iris' else .54
    elif name in ('fur','cream','curl','cherry','spruce','scarf','needle','ocean'):
        bs.inputs['Sheen Weight'].default_value=.18
        # Short pile cut in the light rather than painted into the albedo.
        tree=m.node_tree
        noise=tree.nodes.new("ShaderNodeTexNoise");noise.inputs['Scale'].default_value=164
        noise.inputs['Detail'].default_value=1.6
        coords=tree.nodes.new('ShaderNodeTexCoord')
        bump=tree.nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value=.24;bump.inputs['Distance'].default_value=.0021
        tree.links.new(coords.outputs['Object'],noise.inputs['Vector'])
        tree.links.new(noise.outputs['Fac'],bump.inputs['Height'])
        tree.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
    mats[name]=m

# Art coordinates: y measures height; positive z points toward the face.
def xyz(p):return (p[0],-p[2],p[1])
def mesh(label,col,verts,faces,smooth=True):
    data=bpy.data.meshes.new(label)
    data.from_pydata([xyz(v) for v in verts],[],faces)
    bm=bmesh.new();bm.from_mesh(data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000005)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(data);bm.free()
    for f in data.polygons:f.use_smooth=smooth
    data.materials.append(mats[col]);data.update()
    ob=bpy.data.objects.new(label,data);group.users_collection[0].objects.link(ob)
    ob.parent=group
    return ob
def empty(name,parent,at=(0,0,0)):
    ob=bpy.data.objects.new(name,None);coll.objects.link(ob);ob.empty_display_size=.055
    ob.parent=parent;ob.location=xyz(at)
    return ob
def part(name,at=(0,0,0),parent=None):
    global group
    group=empty(role+' • '+name,parent or root,at)
    pieces[name]=group
    return group
def rings(label,col,rows,smooth=True):
    n=len(rows[0]);v=[p for row in rows for p in row];f=[]
    for j in range(len(rows)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n
            f.append((a,b,b+n,a+n))
    f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))])
    return mesh(label,col,v,f,smooth)
def loft(label,col,profile,n=20,pleats=0,amount=.024,power=1):
    rows=[]
    for row in profile:
        y,rx,rz,x,z,lean=(list(row)+[0]*3)[:6]
        sl=radians(lean)
        ring=[]
        for i in range(n):
            a=2*pi*i/n
            def signed(u):return math.copysign(abs(u)**power,u)
            r=1+amount*cos(a*pleats) if pleats else 1
            u=rx*r*signed(cos(a));v=rz*r*signed(sin(a))
            ring.append((x+u*cos(sl),y+u*sin(sl),z+v))
        rows.append(ring)
    return rings(label,col,rows)
def bead(label,col,p,r,ang=0,n=12,turn=0,power=1):
    if isinstance(r,(float,int)):r=(r,r,r)
    a=radians(ang);b=radians(turn);rows=[]
    def sp(u):return math.copysign(abs(u)**power,u)
    for j in range(n//2+1):
        t=pi*(j/(n//2)-.5);row=[]
        for i in range(n):
            f=2*pi*i/n
            x=r[0]*sp(cos(t)*cos(f));y=r[1]*sp(sin(t));z=r[2]*sp(cos(t)*sin(f))
            x,y=x*cos(a)-y*sin(a),x*sin(a)+y*cos(a)
            row.append((p[0]+x*cos(b)+z*sin(b),p[1]+y,p[2]+z*cos(b)-x*sin(b)))
        rows.append(row)
    return rings(label,col,rows)
def sweep(label,col,path,n=12):
    # Each guide supplies the radius in the silhouette plane and in depth.
    rows=[]
    for i,p in enumerate(path):
        a=path[max(0,i-1)];b=path[min(len(path)-1,i+1)]
        angle=atan2(b[1]-a[1],b[0]-a[0])+pi*.5
        row=[]
        for k in range(n):
            t=k*2*pi/n
            row.append((p[0]+p[3]*cos(angle)*cos(t),p[1]+p[3]*sin(angle)*cos(t),p[2]+p[4]*sin(t)))
        rows.append(row)
    return rings(label,col,rows)
def star(label,col,p,r,points=4,ratio=.43,turn=0,depth=.022):
    ring=[]
    for i in range(2*points):
        a=i*pi/points+radians(turn);d=r if i%2==0 else r*ratio
        ring.append((p[0]+d*sin(a),p[1]+d*cos(a),p[2]))
    v=ring+[(p[0],p[1],p[2]-depth),(p[0],p[1],p[2]+depth)]
    f=[]
    for i in range(len(ring)):
        j=(i+1)%len(ring);f.extend([(i,j,len(ring)),(j,i,len(ring)+1)])
    return mesh(label,col,v,f,False)
def band(label,col,y,rx,rz,h,z=.0,n=32):
    return loft(label,col,[(y-h,rx-.007,rz-.007,0,z),(y-h*.66,rx,rz,0,z),
        (y+h*.66,rx,rz,0,z),(y+h,rx-.007,rz-.007,0,z)],n)

def make_coat():
    coat=part('Suit',(0,.69,0))
    coat.scale=(.91,.91,1.075)
    loft('Double faced wool',wool,[(-.414,.23,.22),(-.39,.37,.37),(-.31,.455,.441),
        (-.235,.489,.482),(-.165,.498,.495,0,.008),(-.045,.493,.488,0,.014),
        (.075,.492,.464,0,.012),(.172,.458,.421,0,-.003),(.264,.383,.343,0,-.024),
        (.325,.287,.254,0,-.024),(.365,.155,.15)],32)
    loft('Turned fleece hem','cream',[(-.428,.33,.33),(-.412,.42,.404),(-.385,.467,.447),
        (-.343,.481,.466),(-.319,.469,.456),(-.308,.446,.435)],48,24,.009)
    band('Lower piping','gold',-.308,.475,.461,.012)
    band('Woven hem',dark,-.265,.489,.48,.033)
    for i in range(24):
        a=i*2*pi/24
        bead('Argyle','glint',(.493*sin(a),-.265,.484*cos(a)),(.017,.021,.006),0,8,math.degrees(a),.74)
    # Narrow, shaped front placket.
    for y,z in [(.046,.488),(.143,.439)]:
        bead('Brass button','gold',(0,y,z),(.035,.034,.023),n=12)
    band('Harness','boot',-.125,.513,.511,.074,.008)
    for y in [-.179,-.071]:
        band('Saddle stitching','edge',y,.516,.514,.005,.009)
    for s in [-1,1]:
        for face in [-1,1]:
            bead('Leather keeper','leather',(s*.266,-.125,face*.443+.008),(.034,.085,.023),0,10,s*face*31,.35)
        for i in range(2):
            x=s*(.17+.05*i)
            bead('Rivet','gold',(x,-.118,.014+sqrt(.512**2-x*x)),.012,n=8)
    bead('Raised clasp','gold',(0,-.123,.532),(.148,.093,.028),n=20,power=.32)
    bead('Buckle enamel','boot',(0,-.123,.554),(.119,.065,.012),n=16,power=.32)
    star('North star','glint',(0,-.123,.57),.061,4,.39,depth=.012)
    # A brass keeper on the reverse holds a miniature letter case.
    bead('Post bag','leather',(.235,-.128,-.447),(.117,.086,.048),0,16,-28,.3)
    bead('Foldover','edge',(.24,-.094,-.48),(.119,.047,.029),0,14,-28,.36)
    bead('Press stud','gold',(.252,-.124,-.503),.017,n=8)
    wrap=part('Collar',parent=coat)
    loft('Merino collar',scarf,[(.246,.265,.247,0,-.064),(.26,.36,.319,0,-.063),(.292,.388,.345,0,-.064),
        (.331,.392,.331,0,-.064,3),(.352,.374,.321,0,-.058,4),(.38,.351,.287,0,-.055),(.391,.276,.251)],32)
    loft('Rolled edge',stripe,[(.282,.382,.346,0,-.064,-3),(.294,.391,.349,0,-.064,-3),(.302,.385,.346,0,-.064,-3)],32)
    part('Tail',(0,.30,-.32),coat)
    for s in [-1,1]:
        length=.358 if s==-1 else .246
        def profile(t,wide=1):
            k=t*length
            return (-k,(.088+.014*t)*wide,.035*wide,s*(.034+.14*t)-.065*t,-.086-.094*(2*t-t*t)-.012*t,(-6 if s==1 else 9)*t)
        loft('Scarf end',scarf,[profile(t) for t in [1,.91,.84,.73,.59,.38,.25,.12,0]],12,power=.57)
        for a,col in [(.813,stripe),(.73,accent)]:
            loft('Woven stripe',col,[profile(a+.034,1.04),profile(a-.034,1.04)],12,power=.55)
        for k in range(-2,3):
            p=profile(1)
            bead('Fringe',stripe,(p[3]+k*.036,p[0]-.015+k*.004,p[4]),(.014,.032,.021),s*9,8)

def make_head():
    head=part('Head',(0,1.231,.016))
    bead('Face','skin',(0,-.005,.028),(.325,.288,.291),n=28,power=.92)
    bead('Hair','curl',(0,-.002,-.084),(.343,.262,.248),n=24)
    # Offset, curved locks rather than equally spaced beads around the head.
    for s in [-1,1]:
        bead('Ear','skin',(s*.318,-.016,.02),(.072,.092,.062),s*8)
        bead('Inner ear','rose',(s*.35,-.017,.058),(.029,.055,.023))
        sweep('Sidelock','fur',[(s*.242,.164,.1,.046,.087),(s*.295,.065,.119,.061,.082),
           (s*.304,-.062,.112,.049,.085),(s*.267,-.158,.12,.031,.045),(s*.23,-.17,.146,.005,.008)])
        bead('Apple cheek','blush',(s*.203,-.042,.256),(.079,.044,.014),s*14,14,s*34)
        for i in range(2):
            bead('Freckle','rose',(s*(.201+i*.022),-.039+i*.009,.277-i*.012),.006,n=8)
        sweep('Brow','fur',[(s*.054,.113,.288,.008,.008),(s*.087,.135,.286,.024,.021),
           (s*.129,.142,.273,.025,.021),(s*.171,.13,.25,.013,.012),(s*.186,.118,.238,.003,.004)],10)
    for i in range(-2,3):
        a=i*.49
        p=.243*sin(a);z=-.091-.177*cos(a)
        sweep('Swept hair','fur' if i%2==0 else 'cream',[(p-.035,.133,z,.065,.048),
           (p+.017,.055,z-.014,.098,.075),(p+.023,-.04,z-.009,.097,.068),
           (p,-.115,z,.077,.042),(p-.066,-.174+.02*abs(i),z+.026,.004,.009)])
    part('Beard',(0,0,.018),head)
    bead('Underbeard','curl',(0,-.193,.14),(.324,.193,.22),n=20)
    for i in range(-2,3):
        d=abs(i);x=i*.102;z=.267-.033*d
        sweep('Chin wave','cream' if d==2 else 'fur',[(x*1.07,-.105,z,.054,.066),
           (x*1.08,-.193,z+.013,.094,.094),(x*.95,-.286+d*.02,z+.01,.092,.086),
           (x*.8,-.35+d*.026,z-.004,.065,.055),(x*.57+.033,-.405+d*.038,z-.054,.009,.012)],14)
    bead('Smile','mouth',(0,-.167,.371),(.072,.067,.022),n=16)
    bead('Tongue','tongue',(0,-.194,.392),(.038,.022,.008),n=12)
    for s in [-1,1]:
        sweep('Handlebar moustache','fur',[(s*.004,-.077,.357,.022,.051),
           (s*.063,-.097,.379,.067,.08),(s*.123,-.126,.366,.059,.064),
           (s*.188,-.145,.335,.043,.045),(s*.236,-.129,.301,.031,.031),
           (s*.262,-.085,.277,.003,.008)],16)
    part('Eyes',(0,.029,0),head)
    for s in [-1,1]:
        bead('Glass eye','iris',(s*.117,.008,.3),(.039,.056,.025),0,16,s*19)
        bead('Eye glint','white',(s*.117-.007,.026,.324-s*.002),.0105,n=8)
        bead('Catch light','flax',(s*.117+.008,-.012,.323-s*.003),.005,n=8)
    global group
    group=head
    bead('Nose','rose',(0,-.038,.364),(.097,.076,.092),n=20)
    bead('Nose light','skin',(-.024,-.009,.444),(.024,.012,.006),-16,10)

def make_hat():
    part('Cap',(0,1.447,.016))
    s=-1 if red else 1
    # A single long, bent cone. Ring normals follow the fold at the tip.
    loft('Stocking cap',wool,[(-.018,.335,.326),(.081,.327,.314,.008*s,-.015,-s*6),
        (.176,.295,.281,.027*s,-.04,-s*14),(.254,.238,.224,.085*s,-.072,-s*32),
        (.321,.169,.169,.174*s,-.112,-s*57),(.334,.13,.139,.276*s,-.159,-s*87),
        (.315,.103,.106,.353*s,-.194,-s*116),(.265,.073,.084,.402*s,-.221,-s*142),
        (.194,.046,.052,.43*s,-.243,-s*167),(.145,.018,.022,.435*s,-.259,-s*178)],28,5,.032)
    loft('Shearling','fur',[(-.067,.288,.276),(-.062,.339,.319),(-.038,.37,.345),
        (.015,.382,.358),(.073,.37,.346),(.097,.336,.32),(.102,.281,.266)],64,16,.013)
    band('Cap piping',dark,.11,.325,.316,.009,-.023)
    p=(s*.435,.113,-.258)
    if red:
        bead('Pom centre','cream',p,.126,n=16)
        for i in range(9):
            a=2.4*i;h=(i-4)/5;r=sqrt(1-h*h)
            bead('Bobble','fur',(p[0]+.082*r*sin(a),p[1]+.091*h,p[2]+.082*r*cos(a)),.068,n=10)
    else:
        bead('Bell stem','amber',(p[0],p[1]+.052,p[2]),(.045,.072,.049))
        star('Guiding star','amber',p,.171,5,.56,-13,.062)
        for d in (-1,1):
            star('Star face','glint',(p[0],p[1],p[2]+d*.021),.15,5,.54,-13,.061)
    # Holly sprig and a pair of berries pinned to the rolled brim.
    side=-s
    for i,(xx,yy,r) in enumerate([(.262,.079,41),(.18,.111,-18),(.297,.014,76)]):
        bead('Holly leaf','holly' if i==0 else 'leaf',(side*xx,yy,.358-xx*.29),
             (.044,.099,.023),-side*r,12,side*38)
    for i,(xx,yy) in enumerate([(.187,.014),(.248,.004),(.219,.051)]):
        bead('Holly berry','berry' if i!=2 else 'candy',(side*xx,yy,.383-xx*.30),.037,n=12)
    # Matching brass embroidery on the reverse.
    star('Crown crest','gold',(-s*.038,.203,-.312),.061,4,.34,0,.014)

def make_limb(s):
    part('SleeveL' if s<0 else 'SleeveR',(s*.441,.84,0))
    loft('Raglan sleeve',wool,[(-.245,.095,.098),(-.202,.13,.126),(-.106,.14,.145),
        (-.042,.144,.144),(.033,.126,.133),(.088,.078,.081),(.104,.022,.022)],18)
    band('Braid','gold',-.162,.14,.141,.014,n=20)
    loft('Cuff','fur',[(-.287,.091,.097),(-.266,.132,.136),(-.224,.145,.146),
        (-.188,.14,.14),(-.178,.12,.12)],32,8,.024)
    bead('Mitten','boot',(0,-.353,.025),(.121,.132,.133),n=16,power=.88)
    bead('Thumb','leather',(-s*.083,-.327,.131),(.065,.082,.064),s*14)
    bead('Seam','leather',(s*.084,-.354,.03),(.042,.075,.074),n=12)
    part('BootL' if s<0 else 'BootR',(s*.175,.306,0))
    bead('Wool trousers',dark,(0,.009,0),(.116,.141,.117),n=12)
    loft('Boot','boot',[(-.256,.139,.18,0,.053),(-.223,.146,.192,0,.061),
        (-.173,.14,.182,0,.057),(-.141,.129,.142,0,.019),
        (-.109,.122,.122),(-.07,.127,.129),(-.034,.121,.124)],20,power=.83)
    loft('Sole','sole',[(-.303,.126,.184,0,.058),(-.297,.148,.203,0,.058),
         (-.258,.149,.204,0,.058),(-.246,.136,.197,0,.058)],20,power=.77)
    band('Ankle binding','leather',-.087,.138,.14,.032,n=18)
    band('Piping','edge',-.246,.147,.198,.008,.058,n=24)
    bead('Button','gold',(s*.134,-.083,.043),(.019,.033,.033),n=10)
    star('Inlay','gold',(0,-.088,.146),.029,4,.47,0,.01)

actors={}
for red in [True,False]:
    role='Cranberry' if red else 'Spruce'
    wool,dark,accent,scarf,stripe=('cherry','cranberry','amber','ocean','scarf') if red else ('spruce','needle','cream','berry','glint')
    coll=bpy.data.collections.new(role);scene.collection.children.link(coll)
    root=empty(role,None,(-.71 if red else .71,0,0))
    pieces={}
    make_coat();make_head();make_hat();make_limb(-1);make_limb(1)
    actors[role]=(root,pieces)
bpy.context.view_layer.update()
scene.unit_settings.system='METRIC'
scene.render.engine='CYCLES'
scene.cycles.samples=20
scene.cycles.use_denoising=True
scene.cycles.max_bounces=4
scene.world=bpy.data.worlds.new('Studio');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.71,.78,.9,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.39
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def camera(at,look,w):
    c=bpy.data.cameras.new('Portrait')
    ob=bpy.data.objects.new('Portrait',c);scene.collection.objects.link(ob);scene.camera=ob
    ob.location=at;ob.rotation_euler=(Vec(look)-Vec(at)).to_track_quat('-Z','Y').to_euler()
    c.type='ORTHO';c.ortho_scale=w
def light(label,p,power,size,h,look=(0,0,1)):
    l=bpy.data.lights.new(label,'AREA')
    l.energy=power;l.shape='DISK';l.size=size;l.color=rgb(h)
    o=bpy.data.objects.new(label,l);scene.collection.objects.link(o)
    o.location=p;o.rotation_euler=(Vec(look)-Vec(p)).to_track_quat('-Z','Y').to_euler()
    return o
camera((0,-7,2.45),(0,0,.94),3.32)
light('Softbox',(-3,-3,5),360,4,'fff0d4')
light('Rim',(2,1,3.6),340,2.1,'ffcb90')
light('Bounce',(2,-3,1.4),98,2.8,'cedfff')
def render(path,w,h,samples=16):
    scene.cycles.samples=samples;scene.render.resolution_x=w;scene.render.resolution_y=h
    scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG'
    scene.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)
def pair_pose():
    for red,(root,p) in zip((True,False),actors.values()):
        root.rotation_euler.z=radians(14 if red else -18)
        for i,key in enumerate(['SleeveL','SleeveR']):
            p[key].rotation_euler.y=radians((1 if i==0 else -1)*(13 if red else 18))
            p[key].rotation_euler.x=radians(-16)
pair_pose()
if os.environ.get('PROOF'):
    render(os.environ['PROOF'],980,690,10)
if os.environ.get('STUDIO'):
    exec((HERE/'postcard.py').read_text())
    sys.exit(0)
if not os.environ.get('EXPORT'):sys.exit(0)

# Source meshes remain independent and selectable in the .blend.
scene.render.resolution_x=1600;scene.render.resolution_y=1080
bpy.ops.object.select_all(action='DESELECT')
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        view=area.spaces.active
        view.shading.color_type='MATERIAL'
        view.overlay.show_extras=False
        view.region_3d.view_perspective='ORTHO'
        view.region_3d.view_location=(0,0,.94)
        view.region_3d.view_distance=3.55
        view.region_3d.view_rotation=scene.camera.rotation_euler.to_quaternion()
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'TwoSantas.blend'),compress=True)
exec((HERE/'export_costumes.py').read_text())
