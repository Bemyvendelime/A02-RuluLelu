"""Holiday window display. Run through tailor.py with STUDIO set to an output path.
The left two fifths of the card are for Unity's live text and menu.
"""
coll=bpy.data.collections.new('The post office window')
scene.collection.children.link(coll)
group=empty('Window',None)
frame=group

def finish(o,label,col,parent=None,edge=0):
    o.name=label
    o.parent=parent or frame
    o.data.materials.append(mats[col])
    if edge:
        m=o.modifiers.new('Rolled corners','BEVEL')
        m.segments=4;m.width=edge;m.harden_normals=True
        o.modifiers.new('Flat faces','WEIGHTED_NORMAL')
    return o

def block(label,col,p,size,parent=None,edge=.01):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object
    o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,label,col,parent,edge)

def disc(label,col,p,r,d,vertical=False,edge=.008):
    bpy.ops.mesh.primitive_cylinder_add(vertices=160,radius=r,depth=d,location=p)
    o=bpy.context.object
    if vertical:o.rotation_euler.x=pi/2
    return finish(o,label,col,edge=edge)

def ribbon(col,parent,knots,thick):
    curve=bpy.data.curves.new('Taffeta','CURVE')
    curve.dimensions='3D';curve.resolution_u=12
    curve.bevel_depth=thick;curve.bevel_resolution=3
    stroke=curve.splines.new('BEZIER')
    stroke.bezier_points.add(len(knots)-1)
    for pt,v in zip(stroke.bezier_points,knots):
        pt.co=v;pt.handle_left_type=pt.handle_right_type='AUTO'
    o=bpy.data.objects.new('Bow',curve);coll.objects.link(o)
    return finish(o,'Bow',col,parent)

def parcel(col,band,x,y,z,w,h,turn,roll=0):
    p=empty('Package',frame)
    p.location=(x,y,z);p.rotation_euler=(0,radians(roll),radians(turn))
    block('Parcel',col,(0,0,h*.45),(w,w,h*.9),p,.024)
    block('Lid',col,(0,0,h*.9),(w*1.07,w*1.07,h*.22),p,.014)
    for s in [1,-1]:
        block('Satin',band,(0,0,h*.45),(w*.182,w*1.014,h*.89) if s==1 else (w*1.014,w*.182,h*.89),p,.004)
        block('Satin',band,(0,0,h*.9),(w*.182,w*1.08,h*.239) if s==1 else (w*1.08,w*.182,h*.239),p,.004)
        ribbon(band,p,[(s*w*a,w*b,h+w*c) for a,b,c in [
            (0,0,.058),(.18,.012,.201),(.338,.071,.214),(.34,.10,.145),(.24,.09,.081),(.0,.0,.068)]],w*.041)
    block('Knot',band,(0,0,h+w*.079),(w*.184,w*.183,w*.125),p,w*.053)
    return p

# Emissive paper sweep. A low contrast halo is printed behind the figures.
def card(name,hex,strength):
    mat=mats[name]=bpy.data.materials.new(name);mat.use_nodes=True
    t=mat.node_tree
    em=t.nodes.new('ShaderNodeEmission')
    em.inputs['Color'].default_value=(*rgb(hex),1);em.inputs['Strength'].default_value=strength
    t.links.new(em.outputs[0],t.nodes['Material Output'].inputs['Surface'])
    return mat
ink=card('pine paper','0b3833',1.0)
tree=ink.node_tree
coord=tree.nodes.new('ShaderNodeTexCoord')
d=tree.nodes.new('ShaderNodeVectorMath');d.operation='DISTANCE'
tree.links.new(coord.outputs['Object'],d.inputs[0])
d.inputs[1].default_value=(.8,-.02,.55)
fade=tree.nodes.new('ShaderNodeMapRange')
fade.inputs['From Max'].default_value=3.9
fade.inputs['To Min'].default_value=1.77;fade.inputs['To Max'].default_value=.31
tree.links.new(d.outputs['Value'],fade.inputs['Value'])
tree.links.new(fade.outputs[0],tree.nodes['Emission'].inputs['Strength'])
block('Forest','pine paper',(0,2.62,.5),(12,.03,9),edge=0)
card('ochre','f8af46',1.25)
card('peach','ed683a',1.05)
card('pin light','ffcc72',2.1)
disc('Sun','peach',(.99,2.1,.606),1.205,.038,True)
bpy.ops.mesh.primitive_torus_add(major_radius=1.267,minor_radius=.0056,major_segments=192,
    minor_segments=8,location=(.99,2.12,.606),rotation=(pi/2,0,0))
finish(bpy.context.object,'Gold leaf','ochre')
for x,z,r in [(-.37,1.74,.087),(-.24,1.88,.027),(.998,1.788,.061),(.908,1.701,.021),
              (2.14,1.79,.044),(2.31,1.54,.089),(2.34,.94,.029),(-.47,.55,.035),(-.32,.45,.024)]:
    star('Glint','pin light',(x,z,-1.45),r,4,.28,0,.012)
# A small wooden music box, lacquered and edged with two fine brass bands.
for label,col,z,r,thick,bevel in [
    ('Bottom','needle',-.27,1.61,.28,.035),('Foot','gold',-.178,1.63,.028,.009),
    ('Drum','berry',-.116,1.598,.103,.016),('Rim','gold',-.07,1.631,.045,.012),
    ('Sugar','cream',-.027,1.617,.054,.02)]:
    o=disc(label,col,(1.01,.01,z),r,thick,edge=bevel);o.scale.y=.694
for i in range(-14,15):
    a=i*pi/30
    star('Inlay','cream',(1.01+1.604*sin(a),-.117,1.114*cos(a)-.01),.031 if i%2==0 else .012,4,.4,0,.009)

# One courier waves and the other sets down the last parcel.
for red,(root,p) in zip((True,False),actors.values()):
    root.location=(.37,-.078,.003) if red else (1.556,.125,.003)
    root.rotation_euler.z=radians(14 if red else -22)
    root.scale=(1.04,)*3 if red else (.97,)*3
    tilt=radians(7 if red else -6)
    for part in ('Cap','Head'):
        p[part].rotation_euler.y=tilt
        p[part].rotation_euler.z=radians(-7 if red else 11)
    p['Cap'].location.x+=.215*sin(tilt)
    p['SleeveL'].rotation_euler=(radians(-10 if red else -6),radians(139 if red else 6),0)
    p['SleeveR'].rotation_euler=(radians(-40 if red else -16),radians(-7 if red else -40),0)
    if red:
        # Give the lead courier a single crinkled eye for the title portrait.
        group=p['Eyes']
        for ob in group.children:
            if sum(v.co.x for v in ob.data.vertices)<0:ob.hide_render=True
        sweep('Wink','iris',[(-.175,-.004,.279,.002,.002),(-.148,.020,.299,.009,.009),
              (-.12,.024,.311,.01,.009),(-.094,.018,.318,.009,.009),(-.075,.0,.321,.003,.003)],10)
        group=frame
    p['BootL'].rotation_euler.z=radians(-12)
    p['BootR'].rotation_euler.z=radians(12)
parcel('ocean','gold',.968,-.758,.012,.40,.365,19)
parcel('cherry','glint',2.054,-.445,.007,.444,.53,-18)
parcel('flax','cranberry',-.204,-.448,.007,.339,.272,12)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.235
bpy.data.objects['Softbox'].data.energy=273
bpy.data.objects['Rim'].data.energy=266
bpy.data.objects['Bounce'].data.energy=67
light('Edge of the window',(-.95,1.15,2.72),174,1.35,'ffcc86',(.32,0,1))
camera((0,-10,2.68),(0,0,.919),4.86)
scene.cycles.max_bounces=5
if os.environ.get('QUICK'):render(os.environ['STUDIO'],960,540,6)
else:render(os.environ['STUDIO'],1920,1080,32)
