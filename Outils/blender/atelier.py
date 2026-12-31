"""Boîte à outils Blender du jeu : formes, matières, usure, ombres cuites et export .glb.

Coordonnées du jeu : x à droite, y en haut, z vers le fond ; la façade regarde -z. Un modèle sort avec
un seul maillage et une seule texture, pour se dessiner en un appel. La texture est un fichier à part
(Resources/Textures/Modeles) : Unity la compresse alors pour le téléphone, ce qu'il ne fait pas dans un .glb.
"""
import math
import os
import re
from contextlib import contextmanager

import bpy  # avant bmesh, qui en dépend
import bmesh
import numpy as np
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUTPUT = os.path.join(ROOT, 'Assets/SimsBabi/Resources/Modeles')
SKINS = os.path.join(ROOT, 'Assets/SimsBabi/Resources/Textures/Modeles')
FONT = os.path.join(ROOT, 'Assets/SimsBabi/Resources/Police/Baloo2.ttf')
PAINTS = dict(re.findall(r'(\w+), // ([0-9A-F]{6})', open(os.path.join(ROOT, 'Assets/SimsBabi/Scripts/Game/Paint.cs')).read()))
PAINTS.update(Tire='1B1B1E', Rim='9A9EA3', Chrome='C9CDD1', Lamp='FFF3C4', RedLamp='C6202A', Void='14161A', Skin='6B4630', Tile='B4552F',
              Roof='8C4A32', Cloth='D8D2C4', Leaf2='4C8A34', Leaf3='6FA53C', Leaf4='2F6B34',
              RoseGlass='94697A', RoseShine='B48E98', DarkGlass='22282E', GoldGlass='A08A5C', Slate='8FA0A8', Brick='9C4A33', Straw='D9C45A', Travertine='D9CDB8', Bulb='FFF6DC',
              # Enseignes des supermarchés : teintes voisines des vraies, jamais les mêmes.
              EuxBlue='1B4C8C', EuxCoral='E2553F', FieldRed='C93A34', FieldGreen='5E9B3A', RingBlue='22509A', RingRed='D8413A', MarketGreen='3B8F5A',
              EchoYellow='F2BE22', EchoViolet='4A2F7A', NutGreen='1F5B41', NutBrown='8A5630', SokoTerra='B9573A', CashBlue='23406B', HeartRed='D23A4A',
              KingGold='EDB52A', KingPlum='5A2348', PrisOrange='EB7A25', IciGreen='2F7D4C', DejaSky='2E8FC0', DejaPink='D8437F', HasteRed='B82A2E',
              Inside='F3E7CB', Cladding='D9DCDD', Anthracite='34383D', Asphalt='4A4B4E', Cardboard='B98B57', Olive='C3B93A',
              # Terrains vierges : herbe rase et sèche, terre nue.
              Scrub='74803F', ScrubDry='94863F', Laterite='B16842', EarthScrub='A27441', EarthGrass='8E7840')
# Matières au fini particulier.
LETTERS, SWATCH = 'lettres ', .04
SHEETS, PANES = {'Tin', 'Rust'}, {'Glass', 'LightGlass', 'RoseGlass', 'DarkGlass', 'GoldGlass'}


def point(p):
    return Vector((-p[0], -p[2], p[1]))


def linear(value):
    channels = [int(value[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in channels] + [1]


class Model:
    def __init__(self, name, size=1024, smooth=35, dirt=1.0, tall=False):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.name, self.size, self.smooth, self.dirt, self.tall = name, size, smooth, dirt, tall
        self.parts, self.materials = [], {}
        self.frame = Matrix.Identity(4)

    # ------------------------------------------------------------ Matières

    def material(self, paint):
        if paint in self.materials:
            return self.materials[paint]
        m = self.materials[paint] = bpy.data.materials.new(paint)
        m.use_nodes = True
        tree = m.node_tree
        tree.nodes.clear()

        def node(kind, inputs=None, **settings):
            n = tree.nodes.new('ShaderNode' + kind)
            for key, value in settings.items():
                setattr(n, key, value)
            for key, value in (inputs or {}).items():
                if hasattr(value, 'is_output'):
                    tree.links.new(value, n.inputs[key])
                else:
                    n.inputs[key].default_value = value
            return n

        def scale(value, low, high, a=0., b=1.):
            return node('MapRange', {0: value, 1: low, 2: high, 3: a, 4: b}).outputs[0]

        def times(a, b):
            return node('Math', {0: a, 1: b}, operation='MULTIPLY').outputs[0]

        def mix(factor, a, b, blend='MIX'):
            n = node('Mix', data_type='RGBA', blend_type=blend)
            for socket, value in ((n.inputs[0], factor), (n.inputs[6], a), (n.inputs[7], b)):
                if hasattr(value, 'is_output'):
                    tree.links.new(value, socket)
                else:
                    socket.default_value = value
            return n.outputs[2]

        where = node('NewGeometry')
        position = where.outputs['Position']
        axes = node('SeparateXYZ', {0: position})
        height = axes.outputs[2]

        def noise(size, detail=3., stretch=None):
            vector = position
            if stretch:
                vector = node('Mapping', {'Vector': position, 'Scale': stretch}).outputs[0]
            return node('TexNoise', {'Vector': vector, 'Scale': size, 'Detail': detail}).outputs['Fac']

        color = tuple(linear(PAINTS[paint]))
        if paint in PANES:
            # Reflet du ciel, en bandes obliques.
            slant = node('Math', {0: times(axes.outputs[0], .5), 1: times(axes.outputs[1], .5)}, operation='ADD').outputs[0]
            slant = node('Math', {0: slant, 1: times(height, .55)}, operation='ADD').outputs[0]
            # Sur une tour, un reflet large et doux : des bandes serrées feraient des rayures.
            wide = paint in ('RoseGlass', 'DarkGlass') or self.tall
            wave = node('Math', {0: times(slant, .16 if wide else 2.1)}, operation='SINE').outputs[0]
            shine = times(scale(wave, -.6, 1.), .3) if wide else times(scale(wave, .25, .75), .45)
            color = mix(shine, color, tuple(linear('BFE0F0' if paint != 'RoseGlass' else 'D9B4BC')))
        elif paint not in ('Void', 'Lamp', 'RedLamp', 'Bulb'):
            color = mix(1., color, node('CombineColor', {i: scale(noise(1.3), .3, .7, .9, 1.06) for i in range(3)}).outputs[0], 'MULTIPLY')
            if paint in SHEETS:
                # Ondes de la tôle et coulures de rouille.
                ridge = node('Math', {0: times(axes.outputs[0], 24.)}, operation='SINE').outputs[0]
                color = mix(1., color, node('CombineColor', {i: scale(ridge, -1., 1., .78, 1.06) for i in range(3)}).outputs[0], 'MULTIPLY')
                color = mix(times(scale(noise(.8, 5.), .5, .72), .6), color, tuple(linear('8A4F33')))
            if self.dirt:
                streaks = scale(noise(1., 4., (5., 5., .35)), .52, .78)
                color = mix(times(streaks, .22 * self.dirt), color, tuple(linear('6B5B4C')))
                # Éclaboussures de latérite au pied des murs.
                splash = times(scale(height, .05, 1.1, 1., 0.), scale(noise(2.2, 4.), .3, .65))
                color = mix(times(splash, .5 * self.dirt), color, tuple(linear('9A5A3A')))
            # Arêtes éclaircies par l'usure.
            bevel = node('Bevel', {'Radius': .035}, samples=2)
            edge = node('VectorMath', {0: bevel.outputs[0], 1: where.outputs['Normal']}, operation='DOT_PRODUCT').outputs['Value']
            color = mix(times(scale(edge, .98, .8), .22), color, (1, 1, 1, 1))
        near = scale(node('AmbientOcclusion', {'Distance': 1.6}, samples=3).outputs['AO'], 0., 1., .3, 1.02)
        color = mix(1., color, node('CombineColor', {0: near, 1: near, 2: node('Math', {0: near, 1: .94}, operation='POWER').outputs[0]}).outputs[0], 'MULTIPLY')
        shine = node('Emission', {0: color})
        tree.links.new(shine.outputs[0], node('OutputMaterial').inputs[0])
        return m

    # ------------------------------------------------------------ Formes

    @contextmanager
    def at(self, x=0., y=0., z=0., yaw=0.):
        """Déplace et tourne tout ce qui est dessiné dans le bloc « with »."""
        before = self.frame
        self.frame = before @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, 'Y')
        yield self
        self.frame = before

    def mesh(self, paint, points, faces, bevel=0., segments=1, native=False, recalc=True, taper=None):
        bm = bmesh.new()
        vertices = [bm.verts.new(p if native else point(self.frame @ Vector(p))) for p in points]
        for face in faces:
            if len({tuple(round(c, 5) for c in vertices[i].co) for i in face}) > 2:
                try:
                    bm.faces.new([vertices[i] for i in face])
                except ValueError:
                    pass
        if recalc:
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if bevel:
            edges = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > .5]
            bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=segments, affect='EDGES', profile=.5, clamp_overlap=True)
        self.keep(bm, paint)

    def keep(self, bm, paint):
        data = bpy.data.meshes.new(paint)
        bm.to_mesh(data)
        bm.free()
        item = bpy.data.objects.new(paint, data)
        data.materials.append(self.material(paint))
        bpy.context.scene.collection.objects.link(item)
        self.parts.append(item)
        return item

    def box(self, paint, center, size, bevel=0., segments=1, turn=None):
        """Pavé ; turn = (lacet, tangage, roulis) en degrés, dans le repère du jeu."""
        h = [v / 2 for v in size]
        corners = [Vector((sx * h[0], sy * h[1], sz * h[2])) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
        if turn:
            spin = Matrix.Rotation(math.radians(turn[0]), 3, 'Y') @ Matrix.Rotation(math.radians(turn[1]), 3, 'X') @ Matrix.Rotation(math.radians(turn[2]), 3, 'Z')
            corners = [spin @ c for c in corners]
        points = [(c.x + center[0], c.y + center[1], c.z + center[2]) for c in corners]
        self.mesh(paint, points, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], bevel, segments)

    def block(self, paint, x, y, z, sx, sy, sz, bevel=0., segments=1):
        self.box(paint, (x, y + sy / 2, z), (sx, sy, sz), bevel, segments)

    def beam(self, paint, start, end, width, height, bevel=0.):
        a, b = Vector(start), Vector(end)
        along = (b - a).normalized()
        side = along.cross(Vector((0, 1, 0)))
        side = side.normalized() if side.length > .01 else Vector((1, 0, 0))
        up = side.cross(along)
        points = [p + side * sx * width / 2 + up * sy * height / 2 for p in (a, b) for sx in (-1, 1) for sy in (-1, 1)]
        self.mesh(paint, points, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], bevel)

    def lathe(self, paint, center, rings, sides=16, axis='y', squash=1.):
        """Solide de révolution ; rings = [(rayon, hauteur), ...]."""
        points, faces = [], []
        for radius, h in rings:
            for i in range(sides):
                a = 2 * math.pi * i / sides
                u, v = math.cos(a) * radius, math.sin(a) * radius * squash
                offset = (u, h, v) if axis == 'y' else (h, u, v) if axis == 'x' else (u, v, h)
                points.append(tuple(c + o for c, o in zip(center, offset)))
        for r in range(len(rings) - 1):
            for i in range(sides):
                j = (i + 1) % sides
                faces.append((r * sides + i, r * sides + j, (r + 1) * sides + j, (r + 1) * sides + i))
        faces += [tuple(range(sides)), tuple((len(rings) - 1) * sides + i for i in range(sides))]
        self.mesh(paint, points, faces)

    def column(self, paint, x, y, z, bottom, top, height, sides=12):
        self.lathe(paint, (x, y, z), [(bottom, 0), (top, height)], sides)

    def dome(self, paint, x, y, z, radius, height, sides=20, onion=0.):
        rings = []
        for i in range(9):
            a = math.pi / 2 * i / 8
            rings.append((max(.002, radius * math.cos(a) * (1 + onion * math.sin(2 * a))), height * math.sin(a)))
        self.lathe(paint, (x, y, z), rings, sides)

    def prism(self, paint, outline, x0, x1, bevel=0., segments=1, taper=None):
        """Silhouette (z, y) étirée de x0 à x1. taper(y) resserre la largeur selon la hauteur."""
        taper = taper or (lambda y: 1.)
        middle, half = (x0 + x1) / 2, (x1 - x0) / 2
        n = len(outline)
        points = [(middle + side * half * taper(y), y, z) for side in (-1, 1) for z, y in outline]
        faces = [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        self.mesh(paint, points, faces, bevel, segments)

    def front(self, paint, outline, z0, z1, bevel=0., segments=1):
        """Silhouette (x, y) vue de face, étirée de z0 à z1."""
        n = len(outline)
        points = [(x, y, z) for z in (z0, z1) for x, y in outline]
        self.mesh(paint, points, [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], bevel, segments)

    def panel(self, paint, corners, thickness=.02):
        """Plaque mince à quatre coins ou plus, dans le sens horaire vu de l'extérieur."""
        c = [Vector(p) for p in corners]
        normal = (c[2] - c[0]).cross(c[1] - c[0]).normalized() * -thickness
        n = len(c)
        points = [tuple(p) for p in c] + [tuple(p + normal) for p in c]
        self.mesh(paint, points, [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])

    def arch(self, width, height, spring=.62, steps=5, x=0., y=0.):
        """Contour d'une ogive, à passer à front()."""
        half, base = width / 2, height * spring
        curve = [(half * math.cos(a) ** .8 if a < math.pi / 2 - .01 else 0., base + (height - base) * math.sin(a) ** 1.1)
                 for a in (math.pi / 2 * i / steps for i in range(steps + 1))]
        return [(x - half, y)] + [(x - u, y + v) for u, v in curve] + [(x + u, y + v) for u, v in reversed(curve[:-1])] + [(x + half, y)]

    def text(self, paint, words, x, y, z, height, yaw=0., width=None):
        curve = bpy.data.curves.new('texte', 'FONT')
        curve.body, curve.size, curve.align_x, curve.align_y = words, height * 1.5, 'CENTER', 'CENTER'
        curve.resolution_u, curve.extrude = 1, .008
        if os.path.exists(FONT):
            curve.font = bpy.data.fonts.load(FONT, check_existing=True)
        item = bpy.data.objects.new('texte', curve)
        bpy.context.scene.collection.objects.link(item)
        bpy.context.view_layer.update()
        fit = min(1., width / max(.01, item.dimensions.x)) if width else 1.
        data = bpy.data.meshes.new_from_object(item.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(item)
        base = Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0)))
        base = Matrix.Rotation(-math.radians(yaw), 3, 'Z') @ base
        data.transform(Matrix.Translation(point(self.frame @ Vector((x, y, z)))) @ base.to_4x4() @ Matrix.Scale(fit, 4))
        bm = bmesh.new()
        bm.from_mesh(data)
        # Matière à part : save() leur réserve une couleur nette dans la texture.
        letters = self.keep(bm, paint).data
        plain = bpy.data.materials.get(LETTERS + paint) or self.material(paint).copy()
        plain.name = LETTERS + paint
        letters.materials[0] = plain

    def blob(self, paint, center, radius, squash=.8, rough=.28, seed=0, detail=2):
        """Touffe de feuillage bosselée."""
        from mathutils import noise
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1.)
        for v in bm.verts:
            bump = 1 + rough * noise.noise(v.co * 1.9 + Vector((seed * 7.3, seed, 0))) * 1.6
            v.co = Vector((v.co.x * radius * bump, v.co.y * radius * bump, v.co.z * radius * squash * bump)) + point(center)
        self.keep(bm, paint)

    def wheel(self, x, y, z, radius, width):
        side = 1 if x > 0 else -1
        w = width / 2
        self.lathe('Tire', (x, y, z), [(radius * .62, -w), (radius * .93, -w), (radius, -w * .6), (radius, w * .6), (radius * .93, w), (radius * .62, w)], 18, 'x')
        self.lathe('Rim', (x + side * (w - .03), y, z), [(radius * .62, 0), (radius * .55, side * .02), (radius * .2, side * -.03), (radius * .12, side * .03)] if side > 0 else
                   [(radius * .62, 0), (radius * .55, -.02), (radius * .2, .03), (radius * .12, -.03)], 14, 'x')

    # ------------------------------------------------------------ Sortie

    @staticmethod
    def reserve_letters(mesh):
        """Une lettre ne couvre que quelques pixels et se brouille : toutes visent une pastille unie, en haut de la texture."""
        paints = [m.name[len(LETTERS):] if m.name.startswith(LETTERS) else None for m in mesh.materials]
        signs = [p for p in paints if p]
        if signs:
            uv = mesh.uv_layers.active.data
            for face in mesh.polygons:
                paint = paints[face.material_index]
                for k in face.loop_indices:
                    uv[k].uv = ((signs.index(paint) + .5) * SWATCH, 1 - SWATCH * .4) if paint else (uv[k].uv[0], uv[k].uv[1] * (1 - SWATCH))
        return signs

    def save(self, keep_blend=False):
        scene = bpy.context.scene
        bpy.ops.object.select_all(action='DESELECT')
        for part in self.parts:
            part.select_set(True)
        bpy.context.view_layer.objects.active = self.parts[0]
        bpy.ops.object.join()
        body = bpy.context.object
        body.name = body.data.name = self.name
        # Les faces posées au sol ne se voient jamais.
        bm = bmesh.new()
        bm.from_mesh(body.data)
        if self.dirt:  # Sans salissure, l'objet se tient à la main : tout se voit.
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -.9 and max(v.co.z for v in f.verts) < .02], context='FACES')
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        bm.to_mesh(body.data)
        bm.free()
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(self.smooth))
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.0015, area_weight=.3, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode='OBJECT')
        signs = self.reserve_letters(body.data)

        # Un sol provisoire donne l'ombre de contact.
        reach = max(body.dimensions) * 3
        ground = bpy.data.meshes.new('sol')
        ground.from_pydata([(-reach, -reach, -.01), (reach, -reach, -.01), (reach, reach, -.01), (-reach, reach, -.01)], [], [(0, 1, 2, 3)])
        if self.dirt:
            scene.collection.objects.link(bpy.data.objects.new('sol', ground))

        image = bpy.data.images.new(self.name, self.size, self.size)
        for m in body.data.materials:
            n = m.node_tree.nodes.new('ShaderNodeTexImage')
            n.image = image
            m.node_tree.nodes.active = n
        scene.render.engine = 'CYCLES'
        scene.cycles.device, scene.cycles.samples = 'CPU', int(os.environ.get('RAYONS', '16'))
        scene.render.bake.margin = 6
        scene.render.threads_mode, scene.render.threads = 'FIXED', int(os.environ.get('FILS', '2'))
        bpy.ops.object.select_all(action='DESELECT')
        body.select_set(True)
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.bake(type='EMIT')

        if signs:
            pixels = np.array(image.pixels[:], dtype=np.float32).reshape(self.size, self.size, 4)
            for i, paint in enumerate(signs):
                left = int(i * SWATCH * self.size)
                pixels[int((1 - SWATCH * .8) * self.size):, left:left + int(SWATCH * self.size)] = [int(PAINTS[paint][k:k + 2], 16) / 255 for k in (0, 2, 4)] + [1]
            image.pixels.foreach_set(pixels.ravel())
            image.update()

        final = bpy.data.materials.new(self.name)
        os.makedirs(SKINS, exist_ok=True)
        image.file_format = 'JPEG'
        image.save(filepath=os.path.join(SKINS, self.name + '.jpg'), quality=88)
        final.use_backface_culling = True
        body.data.materials.clear()
        body.data.materials.append(final)
        body.data.polygons.foreach_set('material_index', np.zeros(len(body.data.polygons), dtype=np.int32))
        path = os.path.join(OUTPUT, self.name + '.glb')
        bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True, export_animations=False,
                                  export_image_format='NONE', export_yup=True)
        body.data.calc_loop_triangles()
        print(f'MODELE {self.name} : {len(body.data.loop_triangles)} triangles, {os.path.getsize(path) // 1024} Ko', flush=True)
