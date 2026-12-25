"""Verbundene Mauerbilder (Palisade, Steinmauer) als 3D-Stücke rendern.

    blender -b --factory-startup -P tools/bilder/mauern_blender.py -- <ausgabe> [art_zeitalter …] [masken=5,10]

Je Art und Zeitalter 16 Bilder, eins je Nachbarmaske (N=1, O=2, S=4, W=8 - dort steht eine weitere Mauer).
Die Kamera schaut von Süden schräg herab; der Boden bleibt quadratisch wie die Kacheln, Höhen stehen 1:1
nach oben. Die Bildunterkante ist die Unterkante der Kachel, links und rechts sind die Kachelränder. Das Muster
wiederholt sich je Kachel und die Arme laufen nach Osten und Westen über den Rand hinaus - darum passen
Nachbarn ohne Naht aneinander. Gerendert wird vierfach so groß, `mauern_fertig.py` verkleinert und schneidet zu.
"""
import bpy, math, random, sys
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
out = args[0]
masks = next((list(map(int, a[7:].split(","))) for a in args if a.startswith("masken=")), range(16))
wanted = [a for a in args[1:] if "=" not in a]

N, E, S, W = 1, 2, 4, 8
RX, RY = 512, 770          # Renderbild; RY/RX*Wurzel(2) = 2,127 Kacheln hoch

# Farben linear: Stein bzw. Holz, Fuge/Beschlag
STONE = {
    "feudal":   dict(col=(.36, .28, .175), mortar=(.12, .10, .07), courses=6, blocks=3, merlon=False, rough=.018),
    "ritter":   dict(col=(.20, .205, .225), mortar=(.055, .055, .06), courses=7, blocks=3, merlon=True, rough=.011),
    "imperial": dict(col=(.47, .40, .28), mortar=(.27, .22, .15), courses=7, blocks=4, merlon=True, rough=.006),
}
WOOD = {
    "dunkel":   dict(col=(.23, .125, .055), rail="rope", base=None),
    "feudal":   dict(col=(.29, .145, .055), rail="plank", base=None),
    "ritter":   dict(col=(.20, .10, .045), rail="iron", base=(.24, .235, .23)),
    "imperial": dict(col=(.25, .13, .06), rail="iron", base=(.50, .44, .33)),
}


def material(name, rough, stretch, bump, spread, dark):
    """Grundfarbe aus obj.color, Flecken und Relief aus Rauschen im eigenen Koordinatensystem des Stücks -
    dasselbe Stück sieht in jeder Kachel gleich aus (pass_index statt Weltlage)."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    n, l = t.nodes, t.links
    bsdf = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = rough
    info, tc, mp = n.new("ShaderNodeObjectInfo"), n.new("ShaderNodeTexCoord"), n.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = stretch
    l.new(tc.outputs["Object"], mp.inputs["Vector"])

    def noise(scale, detail):
        x = n.new("ShaderNodeTexNoise")
        x.noise_dimensions = "4D"
        x.inputs["Scale"].default_value = scale
        x.inputs["Detail"].default_value = detail
        l.new(mp.outputs["Vector"], x.inputs["Vector"])
        l.new(info.outputs["Object Index"], x.inputs["W"])
        return x

    big, fine = noise(7, 5), noise(34, 4)
    ramp = n.new("ShaderNodeMapRange")
    ramp.inputs["From Min"].default_value, ramp.inputs["From Max"].default_value = .3, .7
    ramp.inputs["To Min"].default_value, ramp.inputs["To Max"].default_value = dark, 1 + spread
    l.new(big.outputs[0], ramp.inputs["Value"])
    ramp2 = n.new("ShaderNodeMapRange")
    ramp2.inputs["From Min"].default_value, ramp2.inputs["From Max"].default_value = .3, .7
    ramp2.inputs["To Min"].default_value, ramp2.inputs["To Max"].default_value = .72, 1.2
    l.new(fine.outputs[0], ramp2.inputs["Value"])
    mul = n.new("ShaderNodeMath"); mul.operation = "MULTIPLY"
    l.new(ramp.outputs[0], mul.inputs[0]); l.new(ramp2.outputs[0], mul.inputs[1])
    sc = n.new("ShaderNodeVectorMath"); sc.operation = "SCALE"
    l.new(info.outputs["Color"], sc.inputs[0]); l.new(mul.outputs[0], sc.inputs["Scale"])
    l.new(sc.outputs[0], bsdf.inputs["Base Color"])
    bp = n.new("ShaderNodeBump")
    bp.inputs["Strength"].default_value = bump
    bp.inputs["Distance"].default_value = .02
    l.new(fine.outputs[0], bp.inputs["Height"])
    l.new(bp.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def add(mesh, loc, col, mat, seed, rot=(0, 0, 0), camera=True):
    o = bpy.data.objects.new("s", mesh)
    o.location, o.rotation_euler = loc, rot
    o.color = (*col, 1)
    o.pass_index = seed % 997
    o.visible_camera = camera
    if not mesh.materials:
        mesh.materials.append(mat)
    bpy.context.scene.collection.objects.link(o)
    return o


def box(size, loc, col, mat, seed, bevel=.012, camera=True):
    x, y, z = (max(s, .004) / 2 for s in size)
    me = bpy.data.meshes.new("b")
    v = [(sx * x, sy * y, sz * z) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    me.from_pydata(v, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    o = add(me, loc, col, mat, seed, camera=camera)
    if bevel:
        b = o.modifiers.new("b", "BEVEL")
        b.width, b.segments = min(bevel, min(x, y, z) * .8), 2
    return o


def tint(col, r, spread=.16, warm=.05):
    f, w = 1 + r.uniform(-spread, spread), r.uniform(-warm, warm)
    return (col[0] * f * (1 + w), col[1] * f, col[2] * f * (1 - w))


def seen(axis, s):
    """Nach Norden und Süden wirft die Verlängerung nur Schatten - gezeichnet wird sie vom Nachbarn."""
    return axis == "x" or -.5 < s < .5


def place(axis, s, t, z):
    return (s, t, z) if axis == "x" else (t, s, z)


def dims(axis, along, across, h):
    return (along, across, h) if axis == "x" else (across, along, h)


def runs(mask, half):
    """Läufe entlang x und y: von der Mitte (oder dem Rand der Mitte) bis zum Nachbarn, 1 Kachel weit."""
    r = []
    if mask & (E | W) or not mask & (N | S):
        r.append(("x", -1.0 if mask & W else -half, 1.0 if mask & E else half))
    if mask & (N | S):
        r.append(("y", -1.0 if mask & S else -half, 1.0 if mask & N else half))
    return r


def pieces(axis, lo, hi, period, shift, jitter, key):
    """Abschnitte eines Laufs mit Fugen, die sich je Kachel wiederholen; an ±0,5 geteilt nur beim y-Lauf."""
    joints = []
    for i in range(-2 * period, 2 * period + 1):
        r = random.Random(f"{key}/{i % period}")
        joints.append(((i + shift) / period + r.uniform(-jitter, jitter) / period, i % period))
    for (a, i), (b, _) in zip(joints, joints[1:]):
        cuts = [a, b]
        if axis == "y":
            cuts = sorted([a, b] + [c for c in (-.5, .5) if a + .01 < c < b - .01])
        for p, q in zip(cuts, cuts[1:]):
            p2, q2 = max(p, lo), min(q, hi)
            if q2 - p2 > .02:
                yield p2, q2, i


def stone(age, mask, m):
    k = STONE[age]
    half, top = .25, .74
    straight = mask in (N | S, E | W)
    pillar = mask in (0, N, E, S, W)
    ch = top / k["courses"]
    gap = .010
    full, high = half, top
    for axis, lo, hi in runs(mask, half):
        # Der y-Lauf ein Haar kleiner: deckungsgleiche Flächen an Ecken würden schwarz
        half, top = (full, high) if axis == "x" else (full - .006, high - .004)
        ch = top / k["courses"]
        if axis == "y":
            # ... und an der Ecke hinter den Steinen des x-Laufs zurück
            end = half - (.03 if mask & (E | W) else 0)
            lo, hi = max(lo, -end), min(hi, end) if hi < 1 else hi
            if mask & S:
                lo = -.5   # nicht darüber hinaus: die Stirnseite soll Licht bekommen
        cam_lo, cam_hi = (lo, hi) if axis == "x" else (max(lo, -.5), min(hi, .5))
        # Kern in Fugenfarbe
        box(dims(axis, cam_hi - cam_lo - .02, 2 * half - .035, top - .01),
            place(axis, (cam_lo + cam_hi) / 2, 0, top / 2 - .01), k["mortar"], m["stone"], 1, 0)
        for c in range(k["courses"]):
            for a, b, i in pieces(axis, lo, hi, k["blocks"], .5 * (c % 2), .22, f"{age}{c}"):
                r = random.Random(f"{age}/{c}/{i}/{axis}")
                foot = .02 if c == 0 else 0
                # vorn und hinten je eine Reihe, dazwischen bleibt der Wehrgang
                for side in (-1, 1):
                    d = half + r.uniform(-k["rough"], k["rough"]) + foot
                    box(dims(axis, b - a - gap, .17, ch - gap),
                        place(axis, (a + b) / 2, side * (d - .085), (c + .5) * ch),
                        tint(k["col"], r), m["stone"], r.randrange(997), .014, seen(axis, (a + b) / 2))
        # Stirnseite im Süden: sichtbar, wo eine schmalere Palisade anschließt
        if axis == "y" and mask & S:
            for c in range(k["courses"]):
                cut = .08 if c % 2 else -.08
                for a, b in ((-half + .012, cut), (cut, half - .012)):
                    r = random.Random(f"{age}/stirn/{c}/{a < 0}/{b < 0}")
                    box((b - a - gap, .09, ch - gap), ((a + b) / 2, -.459, (c + .5) * ch), tint(k["col"], r), m["stone"],
                        r.randrange(997), .014)
        # Platten des Wehrgangs
        for a, b, i in pieces(axis, lo, hi, k["blocks"], .25, .12, age + "platte"):
            r = random.Random(f"{age}/p/{i}")
            box(dims(axis, b - a - gap, 2 * half - .12, .04), place(axis, (a + b) / 2, 0, top + .005),
                tint(tuple(x * 1.06 for x in k["col"]), r, .10), m["stone"], r.randrange(997), .01, seen(axis, (a + b) / 2))
        # Brüstung und Zinnen am Rand, offen, wo der andere Lauf abzweigt
        near, far = ((S, N) if axis == "x" else (W, E))
        for side, arm in ((-1, near), (1, far)):
            def frei(a, b):
                if mask & arm and not (axis == "x" and straight):
                    return [(a, min(b, -half)), (max(a, half), b)]
                return [(a, b)]
            rim = .07 if k["merlon"] else .10
            for a0, b0, i in pieces(axis, lo, hi, k["blocks"], 0, .10, age + "rand"):
                r = random.Random(f"{age}/r/{i}/{side}")
                for a, b in frei(a0, b0):
                    if b - a > .02:
                        box(dims(axis, b - a - gap * .7, .115, rim), place(axis, (a + b) / 2, side * (half - .035), top + rim / 2 + .015),
                            tint(tuple(x * 1.1 for x in k["col"]), r, .09), m["stone"], r.randrange(997), .012, seen(axis, (a + b) / 2))
            if k["merlon"]:
                for i in range(-4, 5):
                    s = i / 4 + .125
                    r = random.Random(f"{age}/z/{i % 4}/{side}")
                    a, b = s - .072, s + .072
                    if a < lo - .03 or b > hi + .03 or any(q - p < b - a - .001 and q > p for p, q in frei(a, b)) \
                            or not any(q - p > .1 for p, q in frei(a, b)):
                        continue
                    if pillar and abs(s) < half:
                        continue
                    box(dims(axis, b - a, .105, .125), place(axis, s, side * (half - .035), top + rim + .015 + .0625),
                        tint(tuple(x * 1.12 for x in k["col"]), r, .08), m["stone"], r.randrange(997), .012, seen(axis, s))
    half, top = full, high
    if pillar:   # Ende oder Einzelstück: ein Pfeiler, etwas breiter und höher als die Mauer
        w, ph = .285, top + .09
        n = k["courses"] + 1
        box((2 * w - .035, 2 * w - .035, ph - .01), (0, 0, ph / 2), k["mortar"], m["stone"], 2, 0)
        for c in range(n):
            for side in range(4):
                r = random.Random(f"{age}/e/{c}/{side}")
                cut = r.uniform(-.06, .06) + (.10 if c % 2 else -.10)
                for a, b in ((-w, cut), (cut, w)):
                    d = w - .07 + r.uniform(-k["rough"], k["rough"]) + (.02 if c == 0 else 0)
                    size = (b - a - gap, .15, ph / n - gap)
                    loc = ((a + b) / 2, d * (-1 if side < 2 else 1))
                    if side % 2:
                        size, loc = (size[1], size[0], size[2]), (loc[1], loc[0])
                    box(size, (*loc, (c + .5) * ph / n), tint(k["col"], r), m["stone"], r.randrange(997), .014)
        r = random.Random(age + "deckel")
        box((2 * w + .03, 2 * w + .03, .05), (0, 0, ph + .025), tint(tuple(x * 1.08 for x in k["col"]), r, .05), m["stone"], 5, .015)
        if k["merlon"]:
            for x in (-1, 0, 1):
                for y in (-1, 0, 1):
                    if x or y:
                        r = random.Random(f"{age}/ez/{x}/{y}")
                        box((.14, .14, .12), (x * (w - .06), y * (w - .06), ph + .11), tint(tuple(q * 1.12 for q in k["col"]), r, .08),
                            m["stone"], r.randrange(997), .012)


_logs = {}


def log_mesh(radius, h, key):
    if key in _logs:
        return _logs[key]
    r = random.Random(key)
    seg, me = 16, bpy.data.meshes.new("l")
    tip = .15
    rings = [(0, 1.04), (h * .3, 1.0), (h * .65, .97), (h - tip, .95), (h - tip + .012, .86), (h - .012, .13)]
    wob = [1 + r.uniform(-.05, .05) for _ in range(seg)]
    v = [(math.cos(2 * math.pi * i / seg) * radius * f * wob[i], math.sin(2 * math.pi * i / seg) * radius * f * wob[i], z)
         for z, f in rings for i in range(seg)] + [(r.uniform(-.006, .006), r.uniform(-.006, .006), h)]
    fc = [(k * seg + i, k * seg + (i + 1) % seg, (k + 1) * seg + (i + 1) % seg, (k + 1) * seg + i)
          for k in range(len(rings) - 1) for i in range(seg)]
    last = (len(rings) - 1) * seg
    fc += [(last + i, last + (i + 1) % seg, len(v) - 1) for i in range(seg)]
    me.from_pydata(v, [], fc)
    for i, p in enumerate(me.polygons):
        p.use_smooth = True
        p.material_index = 1 if i >= 3 * seg else 0
    _logs[key] = me
    return me


def wood(age, mask, m):
    k = WOOD[age]
    straight = mask in (N | S, E | W)
    cnt, rad, h = 6, .086, .80

    def log(x, y, key, radius, height, camera=True):
        r = random.Random(key)
        me = log_mesh(radius, height + r.uniform(-.035, .035), key)
        if not me.materials:
            me.materials.append(m["wood"]); me.materials.append(m["tip"])
        add(me, (x, y, 0), tint(k["col"], r, .22, .08), None, r.randrange(997),
            (r.uniform(-.018, .018), r.uniform(-.018, .018), r.uniform(0, 6)), camera)

    for axis, lo, hi in runs(mask, 0 if mask else .25):
        for i in range(-cnt, cnt):
            s = (i + .5) / cnt
            if not lo <= s <= hi or (not straight and abs(s) < .13):
                continue
            r = random.Random(f"{age}/v/{i % cnt}")
            t = r.uniform(-.012, .012)
            log(*place(axis, s, t, 0)[:2], f"{age}/{i % cnt}", rad, h, seen(axis, s))
        # Querhölzer, Seile oder Eisenbänder auf beiden Seiten
        a, b = (lo, hi) if axis == "x" else (max(lo, -.5), min(hi, .5))
        for z in (.24, .55):
            for side in (-1, 1):
                if k["rail"] == "plank":
                    box(dims(axis, b - a, .04, .075), place(axis, (a + b) / 2, side * (rad + .015), z),
                        tuple(x * 1.25 for x in k["col"]), m["wood_x" if axis == "x" else "wood_y"], 31, .008)
                elif k["rail"] == "iron":
                    box(dims(axis, b - a, .022, .045), place(axis, (a + b) / 2, side * (rad + .012), z), (.035, .036, .042), m["iron"], 32, .005)
                    for i in range(-cnt // 2, cnt // 2 + 1):
                        s = i * 2 / cnt + 1 / cnt * .5
                        if a < s < b:
                            box((.03, .03, .03), place(axis, s, side * (rad + .024), z), (.07, .07, .08), m["iron"], 33, .012)
                else:
                    for dz in (-.022, 0, .022):
                        box(dims(axis, b - a, .026, .02), place(axis, (a + b) / 2, side * (rad + .006), z + dz), (.34, .25, .13), m["rope"], 34 + int(dz * 100), .009)
        if k["base"]:
            for p, q, i in pieces(axis, lo, hi, 4, 0, .15, age + "sockel"):
                r = random.Random(f"{age}/s/{i}")
                for side in (-1, 1):
                    box(dims(axis, q - p - .008, .11, .10 + r.uniform(-.012, .012)), place(axis, (p + q) / 2, side * (rad + .03), .05),
                        tint(k["base"], r, .15), m["stone"], r.randrange(997), .018, seen(axis, (p + q) / 2))
    if not straight:
        log(0, 0, f"{age}/pfosten", .125, h + .10)
        for z in (.24, .55):
            col, mat = {"rope": ((.34, .25, .13), "rope"), "plank": ((.05, .05, .055), "iron"), "iron": ((.035, .036, .042), "iron")}[k["rail"]]
            bpy.ops.mesh.primitive_torus_add(major_radius=.128, minor_radius=.02, location=(0, 0, z), major_segments=32, minor_segments=8)
            o = bpy.context.object
            o.color, o.pass_index = (*col, 1), 40
            o.scale.z = 1.4
            o.data.materials.append(m[mat])
        if k["base"]:
            for i in range(8):
                r = random.Random(f"{age}/ps/{i}")
                w = i * math.pi / 4
                o = box((.12, .11, .12), (math.cos(w) * .155, math.sin(w) * .155, .06), tint(k["base"], r, .15), m["stone"], r.randrange(997), .02)
                o.rotation_euler.z = w + math.pi / 2


def scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _logs.clear()
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 48
    sc.cycles.use_denoising = False
    sc.cycles.seed = 1
    sc.render.threads_mode, sc.render.threads = "FIXED", 4
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y = RX, RY
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    w = bpy.data.worlds.new("w"); sc.world = w
    w.use_nodes = True
    bg = next(x for x in w.node_tree.nodes if x.type == "BACKGROUND")
    bg.inputs[0].default_value, bg.inputs[1].default_value = (.62, .74, 1, 1), .75
    # Sonne von links vorn wie bei den übrigen Gebäudebildern
    sun = bpy.data.objects.new("sonne", bpy.data.lights.new("sonne", "SUN"))
    sun.data.energy, sun.data.angle, sun.data.color = 4.2, .06, (1, .93, .80)
    sun.rotation_euler = Vector((.62, .50, -1.0)).to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(sun)
    c = bpy.data.cameras.new("k"); c.type = "ORTHO"; c.ortho_scale = RY / RX
    q = math.sqrt(.5)
    cam = bpy.data.objects.new("k", c)
    u = -.5 * q + RY / RX / 2
    cam.location = (0, u * q - 10 * q, u * q + 10 * q)
    cam.rotation_euler = (math.pi / 4, 0, 0)
    sc.collection.objects.link(cam); sc.camera = cam
    return sc, dict(
        stone=material("stein", .92, (1, 1, 1), .55, .22, .72),
        wood=material("holz", .85, (3.5, 3.5, .35), .7, .30, .55),
        wood_x=material("holzx", .85, (.35, 3.5, 3.5), .6, .25, .6),
        wood_y=material("holzy", .85, (3.5, .35, 3.5), .6, .25, .6),
        tip=material("spitze", .8, (3, 3, .5), .4, .9, 1.25),
        iron=material("eisen", .45, (1, 1, 1), .3, .3, .7),
        rope=material("seil", .95, (6, 6, 1), .8, .3, .6))


for kind, table, build in (("palisade", WOOD, wood), ("steinmauer", STONE, stone)):
    for age in table:
        if wanted and f"{kind}_{age}" not in wanted:
            continue
        for mask in masks:
            sc, mats = scene()
            build(age, mask, mats)
            sc.render.filepath = f"{out}/{kind}_{age}_{mask:02d}.png"
            bpy.ops.render.render(write_still=True)
