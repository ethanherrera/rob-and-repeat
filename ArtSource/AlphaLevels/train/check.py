"""Check the exported parked tour without Unity, a career, or other map files."""
import json
from math import ceil, dist, floor, hypot
from pathlib import Path

LAYOUT = Path(__file__).resolve().parents[3] / "Assets/Resources/AlphaLevels/train/Layout.json"


def xyz(value):
    return tuple(value[k] for k in "xyz")


def ray_hits(start, end, lo, hi):
    # Same tolerance for recessed handles as the common inspection service.
    near, far = 0, 1-.32/dist(start, end)
    for a, b, lower, upper in zip(start, end, lo, hi):
        if abs(a-b) < 1e-8:
            if a < lower or a > upper:
                return False
            continue
        t, u = (lower-a)/(b-a), (upper-a)/(b-a)
        near, far = max(near, min(t, u)), min(far, max(t, u))
        if near > far:
            return False
    return True


def check(data):
    bounds = []
    for box in data["boxes"]:
        assert not any(box.get(k) for k in ("yaw", "pitch", "roll"))
        center, size = xyz(box["center"]), xyz(box["size"])
        assert min(size) > 0
        lo, hi = [tuple(c+s*k for c, s in zip(center, size)) for k in (-.5, .5)]
        bounds.append((lo, hi, box["name"]))

    # Check the physical passage with every leaf in its actual open position.
    # Retain closed bounds separately for the reverse approach and reset.
    static = list(bounds)
    closed = []
    nodes, replaced = set(), []
    doors = []
    for action in data["actions"]:
        door = action["kind"] == "door"
        assert action["kind"] in ("door", "drawer", "lid")
        assert 1.8 <= action["radius"] <= 2.4 and 0 < len(action["label"]) < 34
        assert action["parts"] and not action.get("startOpen")
        if "inspection" in action:
            assert not door
            replaced.append(action["inspection"])
        leaves = []
        for part in action["parts"]:
            node = part["node"]
            assert node not in nodes and node.isalnum() and node[0].isalpha()
            nodes.add(node)
            assert ("slide" in part) != ("turn" in part)
            if "turn" in part:
                assert "pivot" in part
                assert sum(bool(a) for a in xyz(part["turn"])) == 1
                assert max(map(abs,xyz(part["turn"]))) <= 110
            else:
                assert max(map(abs,xyz(part["slide"]))) > .1
            if door:
                b = part["box"]
                c, s, slide = (xyz(a) for a in (b["center"], b["size"], part["slide"]))
                assert min(s) > 0 and s[1] > 2 and abs(slide[1]) < .001
                lo, hi = [tuple(x+d*k for x,d in zip(c,s)) for k in (-.5,.5)]
                leaves.append((lo,hi,node))
                closed.append((lo,hi,node))
                lo, hi = [tuple(x+offset for x,offset in zip(corner,slide)) for corner in (lo,hi)]
                bounds.append((lo,hi,node))
        if door:
            doors.append((action, leaves))
    assert len(doors) == 13
    assert sorted(replaced) == list(range(1,len(data["inspections"])+1)), replaced

    def clearance(p, stairs=False):
        x, y, z = p
        radius, obstacle, supported = 5, None, False
        for lo, hi, name in bounds:
            if x < lo[0]-1 or x > hi[0]+1 or z < lo[2]-1 or z > hi[2]+1:
                continue
            dx, dz = max(0, lo[0]-x, x-hi[0]), max(0, lo[2]-z, z-hi[2])
            # Waypoints interpolate a straight line between the top and bottom
            # treads. The real surface rises 92 mm at a time.
            if stairs and name in ("Lower landing", "Station step", "Platforms"):
                if not dx and not dz and abs(y-.03-hi[1]) < .06:
                    supported = True
                assert hi[1] <= y+.18 or dz >= .28, ("Excessive step", name, p)
                continue
            if not dx and not dz and abs(y-.03-hi[1]) < .001:
                supported = True
            if hi[1] > y and lo[1] < y+1.8 and hypot(dx, dz) < radius:
                radius, obstacle = hypot(dx, dz), name
        assert supported, ("Missing support", p)
        assert radius >= .28, ("Collision", obstacle, p, radius)
        return radius

    def visible(p, point, obstacles=bounds):
        x, y, z = p
        target = xyz(point["at"])
        if dist((x, y+1, z), target) > point["radius"]:
            return False
        eye = (x, y+1.62, z)
        return not any(ray_hits(eye, target, lo, hi) for lo, hi, _ in obstacles)

    poses = [xyz(data["spawn"])] + [xyz(v["at"]) for v in data["views"]]
    for p in poses:
        clearance(p)
    links = data["links"]
    assert len(links) == 10
    for i in range(0, len(links), 2):
        up, down = links[i:i+2]
        assert up["to"]["y"] > down["to"]["y"]+2
        for origin, destination in ((up, down), (down, up)):
            p = xyz(origin["to"])
            clearance(p)
            assert visible(p, destination), ("Cannot return", p, destination)
            assert not visible(p, origin), ("Link reaches across floors", origin)

    # Merge runs that meet, including mid-segment intersections. Roof and
    # interior walks must communicate via real landings on both levels.
    runs = []
    minimum = 5
    for walk in data["walks"]:
        stairs = walk["name"].endswith(" station steps")
        points = list(map(xyz, walk["points"]))
        path = []
        for start, end in zip(points, points[1:]):
            n = ceil(dist(start, end)/.04)
            assert n > 0 and (stairs or start[1] == end[1])
            for j in range(n):
                path.append(tuple(a+(b-a)*j/n for a, b in zip(start, end)))
        path.append(points[-1])
        minimum = min(minimum, min(clearance(p, stairs) for p in path))
        runs.append(path)
    assert runs[0][0] == poses[0]
    assert minimum >= .375-1e-5, ("Walkway pinch point", minimum)
    seen = set()

    def key(p):
        return tuple(floor(c*5) for c in p)

    def connected(p):
        x, y, z = key(p)
        return any((i, y, k) in seen for i in range(x-1, x+2) for k in range(z-1, z+2))

    seen.add(key(poses[0]))
    reached = set()
    while True:
        size = len(seen)
        for i, run in enumerate(runs):
            if i not in reached and any(map(connected, run)):
                reached.add(i)
                seen.update(map(key, run))
        for up, down in zip(links[::2], links[1::2]):
            if connected(xyz(down["to"])):
                seen.add(key(xyz(up["to"])))
        if size == len(seen):
            break
    assert len(reached) == len(runs), [w["name"] for i, w in enumerate(data["walks"]) if i not in reached]
    samples = [p for run in runs for p in run]
    for target in data["inspections"] + links:
        assert len(target["label"]) < 34 and len(target.get("detail", "")) < 88
        assert any(visible(p, target) for p in samples), ("Unreachable", target)
    for a in data["actions"]:
        assert any(visible(p,a) for p in samples), ("Handle unreachable", a["label"])
    for a, leaves in doors:
        lo, hi, name = leaves[0]
        normal = 0 if hi[0]-lo[0] < hi[2]-lo[2] else 2
        target = xyz(a["at"])
        # Actual walks must pass through each closed doorway. Both sides must
        # have an unobstructed latch approach even with all other doors shut.
        assert any(hypot(*[max(l[i]-p[i],p[i]-h[i],0) for i in (0,2)]) < .28
                   for p in samples if p[1] < .1 for l,h,_ in leaves), name
        for side in (-1,1):
            assert any(side*(p[normal]-target[normal]) > .36 and visible(p,a,static+closed)
                       for p in samples), ("Door side unreachable",name,side)
    for p in poses + [xyz(link["to"]) for link in links]:
        for lo, hi, name in closed:
            assert p[1] >= hi[1] or hypot(*[max(lo[i]-p[i],p[i]-hi[i],0) for i in (0,2)]) >= .28, name
    print(f"{len(doors)} two-sided doors, {len(data['actions'])-len(doors)} storage actions, "
          f"{len(nodes)} unique parts, all {len(replaced)} original inspections mapped")
    print(f'{len(data["boxes"])} boxes, {len(poses)} clear poses, {len(runs)} connected walks, '
          f'{len(samples)} supported samples, minimum side clearance {minimum:.3f} m')
    print(f'{len(links)} links and {len(data["inspections"])} inspections within sight and reach')


if __name__ == "__main__":
    check(json.loads(LAYOUT.read_text()))
