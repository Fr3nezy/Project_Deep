# Esporta gli assembly di Props.blend (collezioni KA_* e la T-04) come FBX uniti per materiale.
# In Blender gli assembly restano istanze del kit (Alt+D) modificabili pezzo per pezzo; qui ogni
# collezione con oggetti propri diventa una sola mesh (1 draw call per materiale in Unity) con
# collider UBX_ generati, scritta in Assets/_Project/Assets/Models/Assembly/SM_<nome>_low.fbx.
# Le sottocollezioni (es. *_Carico dei T02) sono FBX separati con il pivot della collezione madre:
# in Unity il carico si mette dentro il container a posizione zero.
# Uso: Text Editor > Run Script in Props.blend (sessione aperta, legge anche le modifiche non salvate),
# oppure exec(open(<questo file>).read()) via MCP. Per esportarne solo alcune, definire prima
# ASSEMBLY_ONLY = ["KA_T04", ...] nei globals. Props.blend resta com'era: tutto il temporaneo
# viene cancellato. Gate e muro hanno il loro script (Wall_Merge_Export.py), qui non c'entrano.
import os
import bpy
import numpy as np
from mathutils import Matrix, Vector

# shortcut: percorso assoluto del progetto, da cambiare se il repo si sposta
OUT_DIR = r"Z:\_PROJECTS\Unity\Project_Deep\Assets\_Project\Assets\Models\Assembly"
RENAME = {}                                  # nome della collezione in Blender -> nome dell'FBX, se diverso
EXCLUDE = {"KA_Hub",                         # kit degli hub, non un assembly
           "KA_Carrello",                    # parti mobili composte in Unity
           "KA_Hub_FondazioneCementata"}     # sottocollezione del kit KA_Hub, non usata
PIECES = {"KA_T04"}                          # un box per pezzo (il diver entra sotto la tettoia)
NO_COLLIDER = {"KA_Avamposto_T01"}           # niente UBX_: MeshCollider sul prefab in Unity (il diver entra)
MIN_HALF = 0.005                             # spessore minimo dei box su pezzi piatti


def assembly_collections():
    names = [c.name for c in bpy.data.collections
             if (c.name.startswith("KA_") or c.name in RENAME) and c.name not in EXCLUDE]
    return [bpy.data.collections[n] for n in sorted(names) if mesh_objects(bpy.data.collections[n])]


def mesh_objects(coll):
    # solo gli oggetti propri: le sottocollezioni sono FBX a parte
    return [o for o in coll.objects if o.type == 'MESH' and not o.hide_render
            and "_ND" not in o.name and "_old" not in o.name]


def parent_of(coll):
    for c in bpy.data.collections:
        if coll.name in c.children:
            return c
    return None


def world_bbox(coll, depsgraph):
    mn, mx = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for obj in mesh_objects(coll):
        me = obj.evaluated_get(depsgraph).data
        co = np.empty(len(me.vertices) * 3, dtype=np.float32)
        me.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3) @ np.array(obj.matrix_world.to_3x3()).T + np.array(obj.matrix_world.translation)
        mn = Vector(np.minimum(mn, co.min(axis=0)))
        mx = Vector(np.maximum(mx, co.max(axis=0)))
    return mn, mx


def pivot_of(coll, depsgraph):
    # pivot = centro della base (x/y al centro, z minima), assi del mondo; il carico (*_Carico) usa quello
    # della madre, le altre sottocollezioni (es. KA_Crate_* dentro KA_Cassa_100) il proprio
    src = coll
    p = parent_of(coll)
    if coll.name.endswith("_Carico") and p is not None and mesh_objects(p):
        src = p
    mn, mx = world_bbox(src, depsgraph)
    return Matrix.Translation(Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z)))


def box_mesh(name, half):
    me = bpy.data.meshes.new(name)
    v = [(sx * half.x, sy * half.y, sz * half.z) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    me.from_pydata(v, [], f)
    return me


def piece_box(obj, depsgraph, to_root):
    # box orientato sul pezzo, con scala 1: Unity non accetta BoxCollider con scala negativa
    # (Manu specchia con la scala negativa) e il box è simmetrico, quindi basta girare un asse.
    bb = [Vector(c) for c in obj.evaluated_get(depsgraph).bound_box]
    mn = Vector((min(c[i] for c in bb) for i in range(3)))
    mx = Vector((max(c[i] for c in bb) for i in range(3)))
    m = to_root @ obj.matrix_world
    cols = [m.to_3x3().col[i].copy() for i in range(3)]
    half = Vector((max(cols[i].length * (mx[i] - mn[i]) / 2, MIN_HALF) for i in range(3)))
    axes = [c.normalized() for c in cols]
    if axes[0].cross(axes[1]).dot(axes[2]) < 0:
        axes[2].negate()
    rot = Matrix((axes[0], axes[1], axes[2])).transposed().to_4x4()
    return Matrix.Translation(m @ ((mn + mx) / 2)) @ rot, half


def export_one(coll, depsgraph):
    base = RENAME.get(coll.name, coll.name)
    sm = "SM_" + base + "_low"
    fbx = os.path.join(OUT_DIR, sm + ".fbx")
    pivot = pivot_of(coll, depsgraph)
    to_root = pivot.inverted()

    tmp = bpy.data.collections.new("_AssemblyExport_tmp")
    bpy.context.scene.collection.children.link(tmp)
    try:
        parts = []
        for obj in mesh_objects(coll):
            me = bpy.data.meshes.new_from_object(obj.evaluated_get(depsgraph), depsgraph=depsgraph)
            m = to_root @ obj.matrix_world
            me.transform(m)
            if m.determinant() < 0:
                me.flip_normals()
            part = bpy.data.objects.new("_part", me)
            for i, slot in enumerate(obj.material_slots):
                if i < len(part.material_slots):
                    part.material_slots[i].link = 'OBJECT'
                    part.material_slots[i].material = slot.material
            tmp.objects.link(part)
            parts.append(part)

        # join: unisce i materiali per nome di slot e conserva UV e normali custom
        root = parts[0]
        with bpy.context.temp_override(active_object=root, selected_editable_objects=parts,
                                       selected_objects=parts, object=root):
            bpy.ops.object.join()
        # gli slot OBJECT passano sui dati, così l'FBX li porta come materiali della mesh
        mats = [s.material for s in root.material_slots]
        for s in root.material_slots:
            s.link = 'DATA'
        for i, m in enumerate(mats):
            root.material_slots[i].material = m
        root.name = sm
        root.data.name = sm

        cols = []  # (oggetto, matrice nello spazio del pivot)
        if coll.name in NO_COLLIDER:
            pass
        elif coll.name in PIECES:
            for obj in mesh_objects(coll):
                mw, half = piece_box(obj, depsgraph, to_root)
                c = bpy.data.objects.new("UBX_" + obj.name, box_mesh("UBX_" + obj.name, half))
                cols.append((c, mw))
        else:
            co = np.empty(len(root.data.vertices) * 3, dtype=np.float32)
            root.data.vertices.foreach_get("co", co)
            co = co.reshape(-1, 3)
            mn, mx = Vector(co.min(axis=0)), Vector(co.max(axis=0))
            c = bpy.data.objects.new("UBX_" + base, box_mesh("UBX_" + base, (mx - mn) / 2))
            cols.append((c, Matrix.Translation((mn + mx) / 2)))
        # la radice ha matrice identità: la posa locale del collider è la sua matrice nello spazio del pivot
        # (matrix_world riletto prima del depsgraph torna identità, quindi non si usa)
        for c, m in cols:
            tmp.objects.link(c)
            c.parent = root
            c.matrix_parent_inverse.identity()
            c.matrix_basis = m

        layer = bpy.context.view_layer.layer_collection.children[tmp.name]
        bpy.context.view_layer.active_layer_collection = layer
        bpy.ops.export_scene.fbx(
            filepath=fbx, use_active_collection=True, apply_scale_options='FBX_SCALE_UNITS',
            global_scale=1.0, axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
            bake_space_transform=False, use_mesh_modifiers=True, mesh_smooth_type='OFF',
            object_types={'MESH', 'EMPTY', 'OTHER'}, add_leaf_bones=False, bake_anim=False)

        co = np.empty(len(root.data.vertices) * 3, dtype=np.float32)
        root.data.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3)
        info = dict(name=sm, src=coll.name, pieces=len(parts),
                    tris=sum(len(p.vertices) - 2 for p in root.data.polygons),
                    mats=[m.name if m else None for m in mats], uv=len(root.data.uv_layers),
                    colliders=len(cols), min=[round(float(x), 3) for x in co.min(axis=0)],
                    max=[round(float(x), 3) for x in co.max(axis=0)], fbx=fbx)
        print("ASSEMBLY_OK", info)
        return info
    finally:
        for o in list(tmp.objects):
            me = o.data
            bpy.data.objects.remove(o)
            if me and me.users == 0:
                bpy.data.meshes.remove(me)
        bpy.data.collections.remove(tmp)


def layer_path(lc, name):
    if lc.collection.name == name:
        return [lc]
    for ch in lc.children:
        p = layer_path(ch, name)
        if p:
            return [lc] + p
    return None


def run():
    os.makedirs(OUT_DIR, exist_ok=True)
    vl = bpy.context.view_layer
    active = vl.active_layer_collection
    only = globals().get("ASSEMBLY_ONLY")
    colls = [c for c in assembly_collections() if not only or c.name in only]
    # una collezione esclusa dal view layer (es. 20_Prove) non viene valutata: matrici ferme a identità
    # e modificatori non applicati. Si include per l'export e si rimette com'era.
    reincluded = []
    for c in colls:
        for lc in layer_path(vl.layer_collection, c.name) or []:
            if lc.exclude:
                lc.exclude = False
                reincluded.append(lc)
    out = []
    try:
        vl.update()
        depsgraph = bpy.context.evaluated_depsgraph_get()
        for coll in colls:
            missing = [o.name for o in mesh_objects(coll) if o.name not in vl.objects]
            if missing:
                raise RuntimeError(f"{coll.name}: oggetti fuori dal view layer {missing[:5]}")
            out.append(export_one(coll, depsgraph))
    finally:
        for lc in reversed(reincluded):
            lc.exclude = True
        vl.active_layer_collection = active
    return out


ASSEMBLY_RESULT = run()
