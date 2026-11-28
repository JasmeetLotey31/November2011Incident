"""Pose the textured astronaut as dead crew lying on the floor, for the armory's corpse prefabs.

  blender -b --python pose_astro_bodies.py

Reads Assets/Models/Astronaut/Astronaut.fbx (never changed) and writes two posed, static meshes
next to it, already lying on the floor at a person's size:
  Astronaut_Prone.fbx  face down, one arm thrown out ahead, a leg hooked sideways (dragged)
  Astronaut_Back.fbx   on its back, arms flung wide, one knee out
The model has no skeleton, so limbs are bent here: every point of an arm or leg is turned about its
shoulder / elbow / hip / knee, blending over a few centimetres at the joint so the mesh does not tear.
Bends stay in the plane of the body, so everything rests flat on the floor. UVs are untouched: the
same texture and material (Astronaut_PS1) fit.
"""
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
MODEL_DIR = HERE.parent.parent / "Assets" / "Models" / "Astronaut"
PERSON_HEIGHT = 1.85

# Joints of the standing model (it faces +X, is 2.56 tall, arms hang at its sides).
HIP_Z, KNEE_Z = 1.04, 0.54
SHOULDER_Z, ELBOW_Z = 1.80, 1.44
ARM_Y = 0.37        # further out than this (below the shoulder) is arm
ARM_LOW_Z = 0.86    # ...but not below the hands (the boots are as wide as the arms)
LEG_SPLIT = 0.02    # legs are either side of the middle
NECK_Z = 1.98
BLEND = 0.09        # metres over which a joint blends

AX_FORWARD = Vector((1, 0, 0))   # turning about this swings a limb sideways (in the body's plane)
AX_UP = Vector((0, 0, 1))


def ramp(value, start, end):
    """0 at start, 1 at end, smooth between."""
    if start == end:
        return 1.0 if value >= end else 0.0
    t = min(max((value - start) / (end - start), 0.0), 1.0)
    return t * t * (3 - 2 * t)


def turn(points, rest, weight, pivot, axis, degrees):
    """Turn the weighted points about a pivot. Weights come from the rest pose."""
    if abs(degrees) < 1e-4:
        return
    for i, r in enumerate(rest):
        w = weight(r)
        if w <= 0:
            continue
        rot = Matrix.Rotation(math.radians(degrees) * w, 4, axis)
        points[i] = pivot + rot @ (points[i] - pivot)


def pose(rest, p):
    """p: dict of angles in degrees. Positive 'out' angles move a limb away from the body."""
    pts = [v.copy() for v in rest]
    for side, sign in (("l", 1.0), ("r", -1.0)):
        is_arm = lambda r, s=sign: r.y * s > ARM_Y and ARM_LOW_Z < r.z < SHOULDER_Z + BLEND
        is_leg = lambda r, s=sign: r.y * s > LEG_SPLIT and r.z < HIP_Z + BLEND

        # Children first (still in the rest pose), then the parent carries them along.
        elbow = Vector((-0.2, sign * 0.47, ELBOW_Z))
        turn(pts, rest, lambda r: ramp(ELBOW_Z + BLEND - r.z, 0, 2 * BLEND) if is_arm(r) else 0.0,
             elbow, AX_FORWARD, sign * p.get(side + "_elbow", 0))
        shoulder = Vector((-0.2, sign * 0.40, SHOULDER_Z))
        turn(pts, rest, lambda r, s=sign: ramp(r.y * s, ARM_Y - 0.02, ARM_Y + 0.06) * ramp(SHOULDER_Z + BLEND - r.z, 0, 2 * BLEND)
             if ARM_LOW_Z < r.z < SHOULDER_Z + BLEND else 0.0,
             shoulder, AX_FORWARD, sign * p.get(side + "_arm", 0))

        knee = Vector((-0.18, sign * 0.2, KNEE_Z))
        turn(pts, rest, lambda r: ramp(KNEE_Z + BLEND - r.z, 0, 2 * BLEND) if is_leg(r) else 0.0,
             knee, AX_FORWARD, sign * p.get(side + "_knee", 0))
        hip = Vector((-0.18, sign * 0.17, HIP_Z))
        turn(pts, rest, lambda r, s=sign: ramp(r.y * s, 0.0, 0.05) * ramp(HIP_Z + BLEND - r.z, 0, 2 * BLEND),
             hip, AX_FORWARD, sign * p.get(side + "_leg", 0))

    # Head and helmet (not the backpack behind them) turned on the neck.
    turn(pts, rest, lambda r: ramp(r.z, NECK_Z - 0.05, NECK_Z + 0.08) * ramp(r.x, -0.52, -0.42),
         Vector((-0.2, 0, NECK_Z)), AX_UP, p.get("head", 0))
    return pts


POSES = {
    # Dragged face down: left arm thrown out past the head, right arm bent at its side, right leg hooked out.
    "Astronaut_Prone": dict(face_down=True, l_arm=152, l_elbow=-28, r_arm=38, r_elbow=64,
                            l_leg=7, l_knee=-10, r_leg=30, r_knee=-62, head=38),
    # On its back, eaten: arms flung wide, one bent up by the head, left knee out.
    "Astronaut_Back": dict(face_down=False, l_arm=96, l_elbow=72, r_arm=62, r_elbow=-18,
                           l_leg=34, l_knee=-70, r_leg=11, r_knee=6, head=-30),
}


def build(name, p):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(MODEL_DIR / "Astronaut.fbx"))
    ob = next(o for o in bpy.data.objects if o.type == "MESH")
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    me = ob.data
    rest = [v.co.copy() for v in me.vertices]
    pts = pose(rest, p)

    # Lay it down (head towards +X), shrink to a person's size, rest it on the floor, centre it.
    lay = Matrix.Rotation(math.radians(90 if p["face_down"] else -90), 4, "Y")
    if not p["face_down"]:
        lay = Matrix.Rotation(math.radians(180), 4, "Z") @ lay    # keep the head towards +X
    scale = PERSON_HEIGHT / (max(v.z for v in rest) - min(v.z for v in rest))
    pts = [(lay @ v) * scale for v in pts]
    lo = Vector(min(v[i] for v in pts) for i in range(3))
    hi = Vector(max(v[i] for v in pts) for i in range(3))
    shift = Vector((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z))
    for v, co in zip(me.vertices, pts):
        v.co = co + shift
    me.update()
    ob.name = me.name = name

    bpy.ops.export_scene.fbx(
        filepath=str(MODEL_DIR / (name + ".fbx")), use_selection=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", path_mode="STRIP",
    )
    print("POSED", name, "size", tuple(round(hi[i] - lo[i], 2) for i in range(3)), "verts", len(me.vertices))

    # A quick look from above for checking the pose.
    preview = Path(bpy.app.tempdir) / "pose_previews"   # not kept with the project
    preview.mkdir(exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light, sc.display.shading.color_type = "STUDIO", "TEXTURE"
    sc.render.resolution_x, sc.render.resolution_y = 640, 480
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type, cam.data.ortho_scale = "ORTHO", 2.9
    cam.location, cam.rotation_euler = (0.9, -2.2, 3.2), (math.radians(38), 0, math.radians(22))
    sc.render.filepath = str(preview / (name + ".png"))
    bpy.ops.render.render(write_still=True)


for pose_name, angles in POSES.items():
    build(pose_name, angles)
