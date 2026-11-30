# Genera un muro de cementerio low poly (bloques de piedra + reja de picos) y lo exporta a gltf.
# Mismo estilo que FenceSection: colores planos (Stone / Metall), sin texturas, ~2.8 m de largo.
# Uso (desde Assets/Models/low_poly_graveyard/separados):
#   blender -b -P ../../../../Tools/make_wall_piojosa.py -- wall_piojosa.gltf
import bpy, bmesh, sys, random, os, math
from mathutils import Vector, Matrix

dst = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
random.seed(13)   # siempre el mismo muro

bpy.ops.wm.read_factory_settings(use_empty=True)

def material(nombre, color, metal, rough):
    m = bpy.data.materials.new(nombre)
    m.use_backface_culling = False   # doubleSided como los demas
    bsdf = m.node_tree.nodes["Principled BSDF"] if m.node_tree else None
    if bsdf is None:
        m.use_nodes = True
        bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough
    return m

# Stone y Metall: los mismos valores que en FenceSection.gltf; StoneLight es el mismo gris azulado, un poco mas oscuro
STONE = material("Stone", (0.267, 0.267, 0.302), 0.0, 0.85)
STONE_L = material("StoneLight", (0.17, 0.17, 0.195), 0.0, 0.85)
METAL = material("Metall", (0.0385, 0.0385, 0.0478), 0.9, 0.45)
MATS = [STONE_L, STONE, METAL]   # indices de material dentro de cada malla

# Medidas (metros, Z arriba en Blender; el exportador lo pasa a Y arriba)
LARGO = 2.8          # igual que FenceSection
GROSOR = 0.38
ALTO_MURO = 1.4       # hasta donde llegaba la reja antes

def caja(bm, centro, tam, mat, rot_z=0.0, rot_x=0.0, rot_y=0.0, encoger_arriba=0.0):
    """Caja con material; encoger_arriba > 0 la hace un poco piramidal (piedra gastada)."""
    r = bmesh.ops.create_cube(bm, size=1.0)
    vs = r["verts"]
    for v in vs:
        k = 1.0 - encoger_arriba if v.co.z > 0 else 1.0
        v.co = Vector((v.co.x * tam[0] * k, v.co.y * tam[1] * k, v.co.z * tam[2]))
    m = Matrix.Translation(centro) @ (Matrix.Rotation(rot_z, 4, 'Z') @ Matrix.Rotation(rot_x, 4, 'X') @ Matrix.Rotation(rot_y, 4, 'Y'))
    bmesh.ops.transform(bm, matrix=m, verts=vs)
    for f in {f for v in vs for f in v.link_faces}:
        f.material_index = mat
    return vs

def piedra(bm, centro, tam, mat=None):
    """Bloque de piedra: tamano y giro un poquito al azar, nunca perfecto."""
    if mat is None:
        mat = 0 if random.random() < 0.62 else 1
    j = lambda a, p: a * (1 + random.uniform(-p, p))
    tam = (j(tam[0], 0.04), j(tam[1], 0.05), j(tam[2], 0.06))
    c = centro + Vector((random.uniform(-0.01, 0.01), random.uniform(-0.015, 0.015), 0))
    caja(bm, c, tam, mat, rot_z=random.uniform(-0.03, 0.03), rot_x=random.uniform(-0.02, 0.02),
         rot_y=random.uniform(-0.02, 0.02), encoger_arriba=random.uniform(0.0, 0.05))

bm = bmesh.new()

# ---- muro de bloques (hiladas trabadas) ----
x0, x1 = -LARGO / 2, LARGO / 2
hiladas = 7
alto_h = ALTO_MURO / hiladas
for h in range(hiladas):
    z = alto_h * (h + 0.5)
    ultima = h == hiladas - 1
    xs = [x0]
    paso = 0.42
    x = x0 + (paso / 2 if h % 2 else 0)   # trabado: media pieza de corrimiento
    while x + paso < x1 - 0.05:
        x += paso * random.uniform(0.8, 1.2)
        if x < x1 - 0.08: xs.append(x)
    xs.append(x1)
    xs = sorted(set(xs))
    for a, b in zip(xs, xs[1:]):
        largo = b - a - 0.012
        if largo < 0.08: continue
        # en la ultima hilada faltan algunos bloques (muro piojoso)
        if ultima and random.random() < 0.18:   # bloque desportillado (mas bajito), sin dejar la corona flotando
            piedra(bm, Vector(((a + b) / 2, 0, z - 0.025)), (largo, GROSOR * 0.9, alto_h - 0.06)); continue
        piedra(bm, Vector(((a + b) / 2, 0, z)), (largo, GROSOR, alto_h - 0.012))

# remate/corona del muro (piezas mas delgadas y un poco mas anchas), con huecos
zc = ALTO_MURO + 0.045
xs = [x0]
while xs[-1] < x1 - 0.1:
    xs.append(min(x1, xs[-1] + random.uniform(0.35, 0.55)))
for a, b in zip(xs, xs[1:]):
    if random.random() < 0.15: continue
    piedra(bm, Vector(((a + b) / 2, 0, zc)), (b - a - 0.015, GROSOR + 0.06, 0.09), mat=0)


# ---- reja de hierro encima del muro ----
zr = ALTO_MURO + 0.09          # arriba de la corona
ALTO_REJA = 0.48
xa, xb = x0 + 0.06, x1 - 0.06
largo_reja = xb - xa
for zz, inc in ((zr + 0.10, 0.012), (zr + ALTO_REJA * 0.72, -0.02)):
    # barras horizontales, una un poco chueca
    caja(bm, Vector(((xa + xb) / 2, 0, zz)), (largo_reja, 0.03, 0.025), 2, rot_y=inc)

n_barras = 13
for i in range(n_barras):
    x = xa + largo_reja * (i + 0.5) / n_barras
    if random.random() < 0.12: continue                       # barra que ya se cayo
    alto = ALTO_REJA * random.uniform(0.85, 1.12)
    if random.random() < 0.15: alto *= 0.55                    # barra rota
    lean_y = random.uniform(-0.07, 0.07)                       # chuecas hacia los lados
    lean_x = random.uniform(-0.04, 0.04)                       # y hacia adelante/atras
    rot = Matrix.Rotation(lean_y, 4, 'Y') @ Matrix.Rotation(lean_x, 4, 'X')
    base = Vector((x, 0, zr))
    centro = base + rot @ Vector((0, 0, alto / 2))
    caja(bm, centro, (0.026, 0.026, alto), 2, rot_y=lean_y, rot_x=lean_x)
    # punta de lanza (piramide de 4 lados) si la barra no esta rota
    if alto > ALTO_REJA * 0.7:
        punta = base + rot @ Vector((0, 0, alto))
        r = bmesh.ops.create_cone(bm, cap_ends=True, segments=4, radius1=0.035, radius2=0.0, depth=0.12)
        m = Matrix.Translation(punta) @ rot @ Matrix.Translation((0, 0, 0.06)) @ Matrix.Rotation(math.pi / 4, 4, 'Z')
        bmesh.ops.transform(bm, matrix=m, verts=r["verts"])
        for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = 2

# ---- objeto, sombreado plano ----
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("wall_piojosa")
bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = False
for m in MATS: me.materials.append(m)

obj = bpy.data.objects.new("wall_piojosa", me)
bpy.context.scene.collection.objects.link(obj)
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
# UV simple para que tenga TEXCOORD_0 como los demas
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.cube_project(cube_size=1.0)
bpy.ops.object.mode_set(mode='OBJECT')

bpy.ops.export_scene.gltf(filepath=dst, export_format='GLTF_SEPARATE', use_selection=True)
print("OK", dst, len(me.polygons), "caras")
