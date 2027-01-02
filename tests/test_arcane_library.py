"""Checks that the buried library ruin is sealed, walkable, bookless, and up to date."""

from __future__ import annotations

import base64
import json
import sys
import unittest
from collections import defaultdict, deque
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

import build_arcane_library as library  # noqa: E402

STRUCTURES = library.ASSETS / "worldgen" / "structures.json"
# Blocks a player can stand in: they have no collision box, or one flat against a wall.
OPEN = ("meta-filler", "sign-wall", "painting", "spiderweb")

# Walking is checked on a grid of eighths of a block, the finest step the curved parts use.
GRID = 8
FOOTPRINT = range(-2, 3)  # a player is 0.6 wide
HEADROOM = (1 << 15) - 1  # and 1.85 tall
STEP = 4  # and steps up 0.6


def is_open(code: str | None) -> bool:
    return code is not None and code.split(":")[1].startswith(OPEN)


def solid_columns(hall) -> dict[tuple[int, int], int]:
    """A bitmask over height of what blocks a player, for every eighth-block column."""
    columns: dict[tuple[int, int], int] = defaultdict(int)
    for (x, y, z), code in hall.cells.items():
        if is_open(code):
            continue
        if (x, y, z) in hall.voxels:
            n, grid = hall.voxels[x, y, z]
            for i, j, k in grid:
                column = x * GRID + i * GRID // n, z * GRID + k * GRID // n
                columns[column] |= 1 << y * GRID + j * GRID // n
            continue
        # Furniture counts as a full block, which can only make the walk harder.
        mask = (15 if "slab" in code else 255) << y * GRID
        for i in range(GRID):
            for k in range(GRID):
                columns[x * GRID + i, z * GRID + k] |= mask
    return columns


def walk(hall, start: tuple[int, int, int]) -> set[tuple[int, int, float]]:
    """Every (x cell, z cell, feet height) reachable on foot, without jumping, from a cell."""
    columns, blocked = solid_columns(hall), {}

    def around(x, z):
        if (x, z) not in blocked:
            mask = 0
            for i in FOOTPRINT:
                for k in FOOTPRINT:
                    # Off the edge of the schematic is unknown terrain, so treat it as solid.
                    mask |= columns.get((x + i, z + k), 0) if (
                        ((x + i) // GRID, 0, (z + k) // GRID) in hall.cells) else -1
            blocked[x, z] = mask
        return blocked[x, z]

    def fits(x, feet, z):
        mask = around(x, z)
        return not mask >> feet & HEADROOM and mask >> feet - 1 & 1

    sx, sy, sz = (c * GRID for c in start)
    queue = deque((sx + i, feet, sz + k) for i in range(GRID) for k in range(GRID)
                  for feet in range(sy, sy + GRID + 1) if fits(sx + i, feet, sz + k))
    seen = set(queue)
    while queue:
        x, feet, z = queue.popleft()
        for nx, nz in ((x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1)):
            for to in range(feet - STEP, feet + STEP + 1):
                if (nx, to, nz) not in seen and fits(nx, to, nz):
                    seen.add((nx, to, nz))
                    queue.append((nx, to, nz))
    return {(x // GRID, z // GRID, feet / GRID) for x, feet, z in seen}


class ArcaneLibraryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.hall = library.Hall().build()
        cls.cells = cls.hall.cells
        cls.reached = walk(cls.hall, (2, 21, 10))

    def test_committed_schematic_matches_the_generator(self):
        self.assertEqual(library.SCHEMATIC.read_bytes(), library.render(),
                         "run tools/build_arcane_library.py")

    def test_only_vanilla_blocks_are_used(self):
        codes = library.schematic(self.hall)["BlockCodes"].values()
        self.assertEqual([code for code in codes if not code.startswith("game:")], [])

    def test_chiselled_boxes_reproduce_the_voxels(self):
        self.assertGreater(len(self.hall.voxels), 1000)
        for cell, (n, grid) in self.hall.voxels.items():
            entity, scale, seen = self.hall.entities[cell], 16 // n, {}
            for box in entity["cuboids"]:
                x0, y0, z0, x1, y1, z1 = (box >> shift & 15 for shift in range(0, 24, 4))
                for i in range(x0 // scale, x1 // scale + 1):
                    for j in range(y0 // scale, y1 // scale + 1):
                        for k in range(z0 // scale, z1 // scale + 1):
                            self.assertNotIn((i, j, k), seen)
                            seen[i, j, k] = entity["materials"][box >> 24]
            self.assertEqual(seen, grid, cell)

    def test_hall_is_sealed_from_the_surrounding_rock(self):
        # An opening beside an absent cell would show raw terrain. Only the tower may.
        def open_toward(cell, step):
            if cell not in self.hall.voxels:
                return is_open(self.cells[cell])
            n, grid = self.hall.voxels[cell]
            axis = next(a for a in range(3) if step[a])
            edge = n - 1 if step[axis] > 0 else 0
            return sum(voxel[axis] == edge for voxel in grid) < n * n

        steps = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))
        leaks = [
            (cell, step) for cell in self.cells if cell[0] > 4 for step in steps
            if tuple(c + s for c, s in zip(cell, step)) not in self.cells
            and open_toward(cell, step)
        ]
        self.assertEqual(leaks, [])

    def test_vault_stays_below_the_surface(self):
        highest = max(y for x, y, _ in self.cells if x > 4)
        self.assertLess(highest, library.SURFACE)
        entry = json.loads(STRUCTURES.read_text(encoding="utf-8"))["structures"][0]
        self.assertEqual(entry["offsetY"], -(library.SURFACE + 1))

    def test_worldgen_water_stays_out(self):
        entry = json.loads(STRUCTURES.read_text(encoding="utf-8"))["structures"][0]
        self.assertTrue(entry["suppressWaterfalls"])

        # The game's pond pass floods a level unless some cell of it has a floor that leaks.
        # Counting chiselled cells as watertight floors and walls makes this the stricter check.
        def watertight(cell):
            code = self.cells.get(cell, library.COBBLE)
            return cell in self.hall.voxels or not (
                is_open(code) or any(word in code for word in (
                    "slab", "clutter", "table", "chair", "chandelier", "lamp", "painting")))

        def pond(start):
            level, queue = {start}, deque([start])
            while queue:
                x, y, z = queue.popleft()
                for cell in ((x + 1, y, z), (x - 1, y, z), (x, y, z + 1), (x, y, z - 1)):
                    if cell in level:
                        continue
                    if not watertight((cell[0], y - 1, cell[2])):
                        return set()
                    if not watertight(cell):
                        level.add(cell)
                        queue.append(cell)
            return level

        # It starts from the block under any air, which may itself be a stair tread, or from
        # the air above that.
        flooded = set()
        for x, y, z in self.cells:
            if x <= 4 or self.cells.get((x, y + 1, z)) != library.AIR:
                continue
            start = (x, y, z)
            if start in self.hall.voxels or not watertight(start):
                flooded |= pond(start)
            flooded |= pond((x, y + 1, z))
        self.assertEqual(sorted(flooded), [])

    def test_both_floors_can_be_walked_from_the_tower(self):
        landing, nave, gallery = (y + 1.0 for y in (library.LANDING, library.FLOOR, library.GALLERY))
        for name, place in {
            "landing": (8, 9, landing),
            "nave": (30, 9, nave),
            "far door": (52, 9, nave),
            "north gallery": (30, 3, gallery),
            "south gallery": (30, 15, gallery),
            "end gallery": (52, 9, gallery),
        }.items():
            with self.subTest(place=name):
                self.assertIn(place, self.reached)

    def test_every_bookcase_is_labelled_and_reachable(self):
        labels = {}
        for (x, _, z), entity in self.hall.entities.items():
            if "\n" in entity.get("text", ""):
                labels[entity["text"][:2]] = (x, z)
        expected = {f"1{c}" for c in library.GROUND_SECTIONS}
        expected |= {f"2{c}" for c in library.GALLERY_SECTIONS}
        self.assertEqual(set(labels), expected)
        for label, (x, z) in labels.items():
            with self.subTest(section=label):
                floor = library.FLOOR if label[0] == "1" else library.GALLERY
                self.assertIn((x, z, floor + 1.0), self.reached)

    def test_there_are_no_books(self):
        kinds = {entity["type"] for entity in self.hall.entities.values() if "type" in entity}
        for kind in kinds:
            with self.subTest(kind=kind):
                if "bookshelves/" in kind:
                    self.assertEqual(kind, "bookshelves/bookshelf-empty")
                else:
                    self.assertNotIn("book", kind)

    def test_block_entities_sit_on_their_blocks(self):
        document = library.schematic(self.hall)
        blocks = dict(zip(document["Indices"], document["BlockIds"]))
        self.assertEqual(len(blocks), len(document["Indices"]))
        for index, data in document["BlockEntities"].items():
            code = document["BlockCodes"][str(blocks[int(index)])]
            self.assertIn(code.split(":")[1].encode(), base64.a85decode(data))


if __name__ == "__main__":
    unittest.main()
