# rts/docs/art/models/earth_fire_v2/Source/studio.py: Blender studio lighting and preview setup used by build.py --studio, as delivered with revision 2 (third-party art source, kept unedited below this line).
import bpy,math,os
from mathutils import Vector as V
from pathlib import Path
out=Path(__file__).resolve().parent.parent
def studio(objects):
    scene=bpy.context.scene
    scene.render.engine='CYCLES';scene.cycles.samples=10;scene.cycles.use_denoising=False;scene.cycles.max_bounces=3
    scene.render.resolution_percentage=100;scene.render.resolution_x=540;scene.render.resolution_y=540;scene.render.film_transparent=True
    scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
    scene.world=bpy.data.worlds.new('Fill');scene.world.use_nodes=True
    bg=scene.world.node_tree.nodes['Background'];bg.inputs['Color'].default_value=(.69,.74,.97,1);bg.inputs['Strength'].default_value=.46
    def aim(o,p):
        o.rotation_euler=(V(p)-o.location).to_track_quat('-Z','Y').to_euler()
    def area(p,e,size,c):
        bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.data.energy=e;o.data.shape='DISK';o.data.size=size;o.data.color=c;aim(o,(0,0,.47))
    area((-2.6,-3.3,4.5),293,3.1,(1,.89,.73))
    area((3.3,-2.2,1.85),71,3.2,(.74,.82,1))
    area((.3,2.8,3.6),370,2.65,(1,.74,.48))
    bpy.ops.object.camera_add();cam=bpy.context.object;cam.data.type='ORTHO';scene.camera=cam
    for o in objects.values():o.hide_render=True
    for id,o in reversed(list(objects.items())):
        o.hide_render=False
        cam.location=(2.64,-6.4,3.08);aim(cam,(0,0,0))
        mat=cam.rotation_euler.to_matrix()
        pts=[mat.transposed()@v.co for v in o.data.vertices]
        xmin,xmax=min(p.x for p in pts),max(p.x for p in pts);ymin,ymax=min(p.y for p in pts),max(p.y for p in pts)
        cam.location+=mat@V(((xmin+xmax)*.5,(ymin+ymax)*.5,0))
        cam.data.ortho_scale=max(xmax-xmin,ymax-ymin)*1.13
        scene.render.filepath=str(out/'Previews'/ (id+'.png'))
        bpy.ops.render.render(write_still=True)
        o.hide_render=True
