"""Rendu Blender de la scène écrite par enfants.py. Usage : python enfants_rendu.py <dossier>    (module bpy)"""
import sys

import bpy
import numpy as np
from mathutils import Vector

FOLDER = sys.argv[1] + '/'


def place(p):
    return (-p[0], -p[2], p[1])


def material(texture, color, is_hair):
    m = bpy.data.materials.new('m')
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    skin = nodes['Principled BSDF']
    skin.inputs['Roughness'].default_value = .6
    image = nodes.new('ShaderNodeTexImage')
    image.image = bpy.data.images.load(str(texture), check_existing=True)
    tint = nodes.new('ShaderNodeMix')
    tint.data_type, tint.blend_type = 'RGBA', 'MULTIPLY'
    tint.inputs[0].default_value = 1
    links.new(image.outputs[0], tint.inputs[6])
    tint.inputs[7].default_value = (*(float(c) ** 2.2 for c in color), 1)
    links.new(tint.outputs[2], skin.inputs[0])
    if is_hair:
        cut = nodes.new('ShaderNodeMath')
        cut.operation = 'GREATER_THAN'
        cut.inputs[1].default_value = .35
        links.new(image.outputs[1], cut.inputs[0])
        links.new(cut.outputs[0], skin.inputs['Alpha'])
    return m


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
data = np.load(FOLDER + 'scene.npz')
for i in range(int(data['count'])):
    v, t, uv = data[f'v{i}'], data[f't{i}'], data[f'uv{i}']
    mesh = bpy.data.meshes.new('m')
    mesh.from_pydata([place(p) for p in v.tolist()], [], t[:, ::-1].astype(int).tolist())
    layer = mesh.uv_layers.new()
    index = np.array([loop.vertex_index for loop in mesh.loops])
    layer.data.foreach_set('uv', uv[index].ravel())
    mesh.normals_split_custom_set_from_vertices([place(n) for n in data[f'n{i}'].tolist()])
    mesh.materials.append(material(data[f'tex{i}'], data[f'c{i}'], bool(data[f'hair{i}'])))
    scene.collection.objects.link(bpy.data.objects.new('m', mesh))

bpy.ops.mesh.primitive_plane_add(size=60)
floor = bpy.data.materials.new('sol')
floor.use_nodes = True
floor.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.62, .55, .46, 1)
bpy.context.object.data.materials.append(floor)
world = scene.world = bpy.data.worlds.new('ciel')
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (.70, .82, 1, 1)
world.node_tree.nodes['Background'].inputs[1].default_value = .8
sun = bpy.data.objects.new('soleil', bpy.data.lights.new('soleil', 'SUN'))
sun.data.energy, sun.data.angle, sun.rotation_euler = 2.8, .15, (.85, .1, -.5)
scene.collection.objects.link(sun)
camera = scene.camera = bpy.data.objects.new('camera', bpy.data.cameras.new('camera'))
scene.collection.objects.link(camera)
scene.render.engine, scene.cycles.samples, scene.cycles.use_denoising = 'CYCLES', 20, False
scene.cycles.transparent_max_bounces = 16
scene.view_settings.view_transform = 'Standard'


def shot(name, eye, target, lens, size):
    camera.location = place(eye)
    camera.rotation_euler = (Vector(place(target)) - Vector(place(eye))).to_track_quat('-Z', 'Y').to_euler()
    camera.data.lens = lens
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = FOLDER + name
    bpy.ops.render.render(write_still=True)


shot('groupe.png', (0, 1.2, 7.2), (0, .80, 0), 62, (1400, 700))
shot('visages.png', (1.05, 1.15, 2.6), (1.05, .92, 0), 50, (1100, 600))
shot('visages_ados.png', (-1.4, 1.55, 2.6), (-1.4, 1.34, 0), 50, (1100, 600))
