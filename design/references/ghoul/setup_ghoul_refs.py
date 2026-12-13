import math
import os
import bpy

# Exact Unity Enemy_Ghoul_Stalker.prefab CharacterController dimensions:
#   Height = 2.05 m, Radius = 0.50 m, Center Y = 1.025 m
# Image dimensions: 500x756 px; Ghoul spans y=60..705 (645 px).
# Computed so feet sit at Z = 0.00 m and top of head sits at Z = 2.05 m.
REF_DIR = r"c:\Users\karac\Desktop\graduation project\design\references\ghoul"
TARGET_HEIGHT = 2.05
TARGET_RADIUS = 0.50
EMPTY_SIZE = 2.4028
Z_CENTER = 1.0393
OFFSET_DIST = 1.50
OPACITY = 0.75

# Ensure dedicated collection
col_name = "Ref_Ghoul_Stalker"
col = bpy.data.collections.get(col_name)
if col is None:
    col = bpy.data.collections.new(col_name)
    bpy.context.scene.collection.children.link(col)

# Remove previous objects in this collection for idempotent re-runs
for obj in list(col.objects):
    bpy.data.objects.remove(obj, do_unlink=True)


def add_ref(name, filename, location, rotation_deg, flip_x=False):
    filepath = os.path.join(REF_DIR, filename)
    img = bpy.data.images.load(filepath, check_existing=True)

    empty = bpy.data.objects.new(name, None)
    empty.empty_display_type = "IMAGE"
    empty.data = img
    empty.empty_display_size = EMPTY_SIZE
    empty.location = location
    empty.rotation_euler = tuple(math.radians(a) for a in rotation_deg)
    if flip_x:
        empty.scale = (-1.0, 1.0, 1.0)

    empty.use_empty_image_alpha = True
    empty.color = (1.0, 1.0, 1.0, OPACITY)
    empty.show_empty_image_orthographic = True
    empty.show_empty_image_perspective = False
    empty.show_empty_image_only_axis_aligned = True
    empty.empty_image_side = "FRONT"
    empty.hide_select = True

    col.objects.link(empty)
    return empty


# Front (Numpad 1): character faces -Y (standard Blender front -> Unity +Z on FBX export)
add_ref("Ref_Ghoul_Front", "ghoul_front.png", (0.0, OFFSET_DIST, Z_CENTER), (90.0, 0.0, 0.0))

# Back (Ctrl+Numpad 1): faces +Y
add_ref("Ref_Ghoul_Back", "ghoul_back.png", (0.0, -OFFSET_DIST, Z_CENTER), (90.0, 0.0, 180.0))

# Right Side (Numpad 3): flipped horizontally so character faces -Y (left in Numpad 3), matching Front
add_ref("Ref_Ghoul_Side_Right", "ghoul_side.png", (-OFFSET_DIST, 0.0, Z_CENTER), (90.0, 0.0, 90.0), flip_x=True)

# Optional wireframe Unity CharacterController bounds guide (h=2.05m, r=0.50m)
bpy.ops.mesh.primitive_cylinder_add(
    vertices=16,
    radius=TARGET_RADIUS,
    depth=TARGET_HEIGHT,
    location=(0.0, 0.0, TARGET_HEIGHT * 0.5),
)
guide = bpy.context.active_object
guide.name = "Guide_Unity_CharController_2.05m"
guide.display_type = "WIRE"
guide.hide_render = True
guide.hide_select = True
for c in list(guide.users_collection):
    c.objects.unlink(guide)
col.objects.link(guide)

print("Ghoul Stalker orthographic references placed (Height = 2.05m, Feet Z = 0.0m).")
