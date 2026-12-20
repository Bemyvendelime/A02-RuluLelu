"""Export the current Blender scene's Santa costumes into Unity.
Usage from ArtSource: blender -b TwoSantas.blend -P export_costumes.py
"""
import bpy
from math import sin, cos, sqrt
from mathutils import Vector as Vec
from mathutils.bvhtree import BVHTree
from pathlib import Path

OUT=Path(__file__).resolve().parents[1]/'Assets/_Game/Resources/Tailor'
OUT.mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene
bpy.context.view_layer.update()
names=('Suit','Collar','Tail','Head','Beard','Eyes','Cap','SleeveL','BootL','SleeveR','BootR')
costumes={name:{key:scene.objects[name+' • '+key] for key in names}
          for name in ('Cranberry','Spruce')}
mats=sorted({mat.name for parts in costumes.values() for parent in parts.values()
             for ob in parent.children if ob.type=='MESH' for mat in ob.data.materials})
if len(mats)>42:raise ValueError('The wool palette holds up to 42 dyes')

def dye(name):
    mat=bpy.data.materials[name]
    bs=mat.node_tree.nodes.get('Principled BSDF') if mat.use_nodes else None
    return (bs.inputs['Base Color'].default_value if bs else mat.diffuse_color)[:3]

# Export a material palette sampled along the V axis for soft vertex occlusion.
width,height=256,64
atlas=bpy.data.images.new('Wool',width=width,height=height,alpha=False)
atlas.colorspace_settings.name='sRGB'
# A generated 8-bit Blender image accepts display-encoded values. Trace
# occlusion in linear light, then encode exactly once for Unity's sRGB sampler.
def srgb(v):return 12.92*v if v<=.0031308 else 1.055*v**(1/2.4)-.055
colors=[dye(name) for name in mats]
pixels=[]
for y in range(height):
    strength=.35+.65*y/(height-1)
    for x in range(width):
        ink=colors[min(len(colors)-1,x//6)]
        pixels.extend([srgb(c*strength) for c in ink]+[1.])
atlas.pixels.foreach_set(pixels)
atlas.filepath_raw=str(OUT/'Wool.png');atlas.file_format='PNG';atlas.save()

def export(name,pivots):
    # Trace in the neutral pose. Ignore distant blockers so joints remain
    # free to move without leaving hard cast shadows on the wool.
    src=[];polys=[]
    for pivot in pivots.values():
        for ob in pivot.children:
            if ob.type!='MESH':continue
            base=len(src)
            src.extend(ob.matrix_world@v.co for v in ob.data.vertices)
            polys.extend([tuple(base+i for i in f.vertices) for f in ob.data.polygons])
    bvh=BVHTree.FromPolygons(src,polys)
    rays=[]
    for j in range(12):
        z=sqrt((j+.5)/12);r=sqrt(1-z*z)
        rays.append(Vec((r*cos(j*2.4),r*sin(j*2.4),z)))
    bpy.ops.object.select_all(action='DESELECT')
    created=[]
    for key,pivot in pivots.items():
        xyzs=[];norms=[];tri=[];uv=[]
        for o in pivot.children:
            if o.type!='MESH':continue
            m=o.data;m.calc_loop_triangles()
            local=o.matrix_local
            normals=local.to_3x3().inverted().transposed()
            normal_mat=o.matrix_world.to_3x3().inverted().transposed()
            lighting={}
            for f in m.loop_triangles:
                u=(mats.index(m.materials[f.material_index].name)*6+3)/width
                t=[]
                for idx in f.loops:
                    vi=m.loops[idx].vertex_index
                    n=m.corner_normals[idx].vector
                    co=m.vertices[vi].co
                    # Preserve hard facets on the pressed brass star.
                    k=(vi,tuple(n),u)
                    if k not in lighting:
                        nw=(normal_mat@n).normalized()
                        p=o.matrix_world@co+nw*.001
                        basis=nw.to_track_quat('Z','Y')
                        amount=0
                        for ray in rays:
                            hit=bvh.ray_cast(p,basis@ray,.125)[3]
                            if hit is not None:amount+=1-hit/.125
                        y=.97-.72*amount/len(rays)-.085*max(0,-nw.z)
                        lighting[k]=len(xyzs)
                        xyzs.append(tuple(local@co))
                        norms.append(tuple((normals@n).normalized()))
                        uv.append((u,y))
                    t.append(lighting[k])
                tri.append(t if not local.is_negative else t[::-1])
        m=bpy.data.meshes.new(name+'_'+key);m.from_pydata(xyzs,[],tri)
        m.update()
        for f in m.polygons:f.use_smooth=True
        m.normals_split_custom_set_from_vertices(norms)
        layer=m.uv_layers.new(name='Palette')
        for i,l in enumerate(m.loops):layer.data[i].uv=uv[l.vertex_index]
        ob=bpy.data.objects.new(key,m)
        scene.collection.objects.link(ob);created.append(ob)
        ob.select_set(True)
    print(name, len(created),'joints', sum(len(ob.data.polygons) for ob in created),'triangles')
    bpy.context.view_layer.objects.active=created[0]
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,
        bake_anim=False,add_leaf_bones=False,mesh_smooth_type='OFF',use_tspace=False)
    for ob in created:bpy.data.objects.remove(ob,do_unlink=True)
for name,joints in costumes.items():export(name,joints)
