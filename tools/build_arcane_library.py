"""Generate the buried arcane library ruin as a worldgen schematic.

The hall is an homage to the two-storey library in "Librarian: Tidy Up the Arcane Library!",
rebuilt from that game's floor plans at one bay per six blocks. It holds no books on purpose:
every bookcase is an empty vanilla shelf.

Only vanilla blocks are used. Curves are vanilla chiselled blocks: each curved part below is one
continuous shape in world coordinates, and `Hall.sculpt` cuts it into cells of voxels.

    python tools/build_arcane_library.py

Axes: +x runs from the entrance apse to the far door, z runs across the nave, y is up.
Everything is mirrored about z = 9.5. The script only needs the standard library.
"""

from __future__ import annotations

import base64
import json
import math
import random
import struct
from pathlib import Path
from typing import Callable

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "mod" / "assets" / "liberterra"
SCHEMATIC = ASSETS / "worldgen" / "schematics" / "arcanelibrary" / "hall.json"

SIZE = (57, 29, 19)
MID = 9  # the middle row of cells
CENTRE = 9.5  # the centre line itself
APSE_X, APSE_R = 13.5, 8.5  # centre and radius of the entrance apse
LAST_X = 55  # last interior column; 56 is the end wall
STAIR_X, NAVE_X = 13, 18  # first columns of the broad stair and of the nave floor
FLOOR, LANDING, GALLERY = 1, 4, 7  # y of each walking surface's block
SPRING, RISE = 12.5, 4.5  # the vault springs from here and rises this far
# The layer that replaces the lowest sampled surface block. structures.json must use
# offsetY = -(SURFACE + 1), which tests/test_arcane_library.py asserts.
SURFACE = 21

PIERS = (21, 33, 45)  # three-sided cases that stand out into the nave
FLATS = (27, 39)  # single cases set against the wall
END_BAY = 50

GROUND_SECTIONS = {
    "A": "Monsterology", "B": "Astrology and Divination", "C": "Curses and Dispels",
    "D": "Bard and Music", "E": "Necromancy", "F": "Transfiguration",
    "G": "Artifacts and Enchanting", "H": "Stealth", "I": "Illusion", "J": "Summoning",
    "K": "Healing", "L": "Holy Magic", "M": "Destruction", "N": "Alchemy and Potions",
}
GALLERY_SECTIONS = {
    "A": "Warrior", "B": "Archery", "C": "Daily Magic", "D": "Mathematics", "E": "Art",
    "F": "Management", "G": "Economics", "H": "Sociology", "I": "Psychology",
    "J": "Philosophy", "K": "Jurisprudence", "L": "Romance", "M": "Mystery", "N": "History",
    "O": "Travels of Otherworld", "P": "Dungeons", "Q": "Language",
}

AIR = "game:meta-filler"  # written as air by worldgen; an absent cell would keep the terrain
COBBLE = "game:cobblestone-granite"
BRICK = "game:stonebricks-granite"
CRACKED = "game:crackedstonebricks-granite"
OAK = "game:planks-oak-we"
MAHOGANY = "game:planks-acacia-ud"
REDWOOD = "game:planks-redwood-ud"
EBONY = "game:planks-ebony-ud"
BIRCH = "game:planks-birch-ud"
AGED = "game:planks-aged-ud"
# Rotten half-height boards. Besides looking ruined, they keep the hall dry: worldgen fills any
# closed-off level whose whole floor is watertight with a pond, and one of these stops it.
SUNKEN = "game:plankslab-aged-down-free"
WALL = "game:daub-green-normal"
PARCHMENT = "game:daub-yellow-normal"
# Blue glass over black stone is the closest vanilla gets to a painted night sky.
NIGHT, GLASS = "game:rockpolished-basalt", "game:glass-blue"
GOLD, SILVER = "game:metalblock-new-plain-gold", "game:metalblock-new-plain-silver"

NORTH, EAST, SOUTH, WEST = (0, -1), (1, 0), (0, 1), (-1, 0)
SIDE = {NORTH: "north", EAST: "east", SOUTH: "south", WEST: "west"}
# Clutter shapes face +z at angle 0 and turn counter-clockwise seen from above.
ANGLE = {SOUTH: 0.0, EAST: math.pi / 2, NORTH: math.pi, WEST: -math.pi / 2}

EMPTY_SHELF = "bookshelves/bookshelf-empty"


# --- Block entity encoding -------------------------------------------------------------------

def _string(text: str) -> bytes:
    raw = text.encode("utf-8")
    length, prefix = len(raw), b""
    while length > 127:
        prefix += bytes([length & 127 | 128])
        length >>= 7
    return prefix + bytes([length]) + raw


def encode_tree(tree: dict) -> str:
    """Serialize a flat TreeAttribute the way BlockSchematic.StringEncodeTreeAttribute does."""
    out = b""
    for key, value in tree.items():
        if isinstance(value, bool):
            out += b"\x09" + _string(key) + bytes([value])
        elif isinstance(value, int):
            out += b"\x01" + _string(key) + struct.pack("<i", value)
        elif isinstance(value, bytes):
            out += b"\x08" + _string(key) + struct.pack("<H", len(value)) + value
        elif isinstance(value, list):
            out += b"\x0b" + _string(key) + struct.pack(f"<i{len(value)}I", len(value), *value)
        elif isinstance(value, float):
            out += b"\x04" + _string(key) + struct.pack("<f", value)
        else:
            out += b"\x05" + _string(key) + _string(value)
    return base64.a85encode(out + b"\x00").decode("ascii")


# --- Shapes, in continuous block coordinates -------------------------------------------------

Shape = Callable[[float, float, float], "str | None"]


def radius(x: float, z: float) -> float:
    """Distance from the vault's ridge: radial in the apse, straight across elsewhere."""
    return math.hypot(x - APSE_X, z - CENTRE) if x < APSE_X else abs(z - CENTRE)


def is_wall(x: float, z: float) -> bool:
    """The apse is a half circle with a shallow flat niche at its back for the tower door."""
    if not 1 <= z <= 18 or not 5 <= x <= LAST_X + 1:
        return True
    return radius(x, z) > APSE_R and abs(z - CENTRE) > 2.5


def vault_height(x: float, z: float, outward: float = 0.0) -> float:
    across = min(1.0, (radius(x, z) + outward) / APSE_R)
    return SPRING + RISE * math.sqrt(1 - across * across)


def rib_depth(x: float, z: float) -> float:
    """How far the ribs hang below the vault here; zero between them."""
    across = abs(z - CENTRE)
    if x < APSE_X:
        for bearing in (0, 36, 72):
            angle = math.radians(bearing)
            along = (APSE_X - x) * math.cos(angle) + across * math.sin(angle)
            aside = abs((APSE_X - x) * math.sin(angle) - across * math.cos(angle))
            if along > 0 and aside < 0.2:
                return 0.25
        return 0.0
    bay = (x - PIERS[0] - 0.5) % 6
    if min(bay, 6 - bay) < 0.25:
        return 0.375
    if across < 0.19:
        return 0.25
    # Cross ribs run corner to corner of each bay, so they meet at the ridge.
    slope = APSE_R / 3
    if x > PIERS[0] - 5.5 and abs(across - slope * abs(bay - 3)) < 0.2 * math.hypot(1, slope):
        return 0.25
    return 0.0


def is_star(x: float, z: float) -> bool:
    """A five-point cross of gold on every other square of a one-block grid."""
    column, row = math.floor(x), math.floor(z)
    if (column + row) % 2:
        return False
    dx, dz = abs(x - column - 0.4375), abs(z - row - 0.4375)
    return dx + dz < 0.15


def vault(x: float, y: float, z: float) -> str | None:
    if is_wall(x, z):
        return WALL
    # A moulding hides the line where the painted sky meets the wall.
    if SPRING - 0.25 <= y < SPRING + 0.5 and radius(x, z) > APSE_R - (0.25 if y < SPRING else 0.5):
        return MAHOGANY
    under = math.floor(vault_height(x, z) * 8) / 8
    depth = rib_depth(x, z)
    if y < under - depth:
        return None
    if depth:
        return MAHOGANY
    if is_star(x, z) and y < under + 0.125:
        return GOLD
    steepness = vault_height(x, z) - vault_height(x, z, 0.25)
    return GLASS if y < under + 0.25 + max(0.0, steepness) else NIGHT


def apse_wall(x: float, y: float, z: float) -> str | None:
    """Curved green wall with mahogany skirting, string course, and the feet of the dome's ribs."""
    if y >= SPRING - 0.5:
        return vault(x, y, z)
    trim = 0.125 if y < 5.5 or 7.75 <= y < 8 else 0.0
    if is_wall(x, z):
        return MAHOGANY if trim else WALL
    if x < APSE_X and abs(z - CENTRE) > 2.5:
        if radius(x, z) > APSE_R - trim or (rib_depth(x, z) and radius(x, z) > APSE_R - 0.25):
            return MAHOGANY
    return None


def broad_stair(x: float, y: float, z: float) -> str | None:
    """Six half-block risers on concentric arcs, bowing toward the nave."""
    reach = math.hypot(x - 4, z - CENTRE)
    steps = 0 if reach < 10 else math.floor((reach - 10) / 0.8) + 1
    top = LANDING + 1 - steps * 0.5
    if y >= top or y < 2:
        return None
    return OAK if y >= top - 0.125 else MAHOGANY


def side_flight(x: float, y: float, z: float) -> str | None:
    top = LANDING + 1.5 + math.floor((x - 10) * 2) * 0.5
    if y < top:
        return OAK if y >= top - 0.125 else MAHOGANY
    return apse_wall(x, y, z)


def gallery_inset(x: float, z: float) -> float:
    """Distance inside the balcony's edge; negative over the void.

    The edge swells toward the nave at each pier, and the corners before the end balcony are
    rounded off.
    """
    width = 4.5 + 0.5 * math.cos(math.tau * (x - PIERS[0] - 0.5) / 12)
    side = width - min(z - 1, 18 - z)
    end = x - (LAST_X - 5.5)
    inset = max(side, end)
    if side > -1 and end > -1:
        inset = max(inset, math.hypot(1 + side, 1 + end) - 1)
    return inset


def gallery_floor(x: float, y: float, z: float) -> str | None:
    inset, part = gallery_inset(x, z), y - GALLERY
    if inset < (0.25 if part < 0.25 else 0.125 if part < 0.5 else 0.0):
        return None
    return MAHOGANY if inset < 0.375 else OAK


def railing(x: float, y: float, z: float) -> str | None:
    inset, part = gallery_inset(x, z), y - GALLERY - 1
    from_line = abs(inset - 0.3125)
    along = z if x > LAST_X - 6 and inset == x - (LAST_X - 5.5) else x
    newel = (along - PIERS[0] - 0.5 + 1.5) % 3
    if from_line < 0.2 and min(newel, 3 - newel) < 0.1875:
        return MAHOGANY
    if part >= 0.8125:
        return REDWOOD if from_line < 0.19 else None
    if part < 0.125:
        return MAHOGANY if from_line < 0.19 else None
    return REDWOOD if from_line < 0.0626 and math.floor(along * 8) % 4 == 0 else None


def far_door(x: float, y: float, z: float) -> str | None:
    """Round-headed blue glass door with a silver wheel, in a deep mahogany arch."""
    depth, across, head = x - 54, z - CENTRE, 4.25
    rim = abs(across) if y < head else math.hypot(across, y - head)
    if rim > 1.25:
        return MAHOGANY if depth >= 0.125 or rim < 1.375 else None
    if not 0.375 <= depth < 0.5625:
        return None
    hub = math.hypot(across, y - 3.75)
    spokes = any(
        abs(across * math.sin(a) - (y - 3.75) * math.cos(a)) < 0.035
        for a in (0, math.pi / 3, 2 * math.pi / 3)
    )
    wheel = abs(hub - 0.875) < 0.045 or abs(hub - 0.5) < 0.04 or (spokes and hub < 0.875)
    return SILVER if rim > 1.17 or wheel else GLASS


def post(bottom: int, top: int) -> Shape:
    """A square pilaster with a plinth and a stepped capital."""
    def shape(x, y, z):
        out = max(abs(x % 1 - 0.5), abs(z % 1 - 0.5))
        if y < bottom + 0.375 or y >= top + 0.75:
            reach = 0.5
        elif y < bottom + 0.5 or y >= top + 0.5:
            reach = 0.44
        else:
            reach = 0.375
        return MAHOGANY if out < reach else None
    return shape


def cornice(*faces) -> Shape:
    """A moulding that steps out toward the room on each open face."""
    def shape(x, y, z):
        u, v, part = x % 1, z % 1, y % 1
        setback = 0.25 if part < 0.375 else 0.125 if part < 0.75 else 0.0
        for dx, dz in faces:
            gap = (1 - u if dx > 0 else u) if dx else (1 - v if dz > 0 else v)
            if gap < setback:
                return None
        return REDWOOD if 0.375 <= part < 0.5 else MAHOGANY
    return shape


# --- Assembly --------------------------------------------------------------------------------

def inside(x: int, z: int) -> bool:
    """Whether any part of this column of cells lies within the room."""
    return any(not is_wall(x + i / 8 + 0.0625, z + j / 8 + 0.0625)
               for i in range(8) for j in range(8))


def side_flags(grid: dict, n: int) -> dict:
    """The three per-side bitmasks BlockEntityMicroBlock.RebuildCuboidList would compute."""
    scale = 16 // n
    missing, centre = [0] * 6, [0] * 6
    for a in range(16):
        for b in range(16):
            i, j, last = a // scale, b // scale, n - 1
            faces = ((i, j, 0), (last, j, i), (i, j, last), (0, j, i), (i, last, j), (i, 0, j))
            for side, voxel in enumerate(faces):
                if voxel not in grid:
                    missing[side] += 1
                    centre[side] += abs(a - 8) < 5 and abs(b - 8) < 5
    almost = sum(1 << side for side in range(6) if missing[side] <= 32)
    solid = sum(1 << side for side in range(6) if centre[side] < 5)
    ambient = almost if any(count < 64 for count in missing) else 0
    return {"emitSideAo": bytes([ambient]), "sideSolid": bytes([solid]),
            "sideAlmostSolid": bytes([almost])}


def cuboids(grid: dict, n: int, materials: list[str]) -> list[int]:
    """Greedily merge equal voxels into boxes and pack them as BlockEntityMicroBlock.ToUint."""
    scale, taken, boxes = 16 // n, set(), []
    for start in sorted(grid):
        if start in taken:
            continue
        kind, low, high = grid[start], list(start), [c + 1 for c in start]
        for axis in (0, 2, 1):
            while high[axis] < n:
                spans = [range(low[a], high[a]) if a != axis else (high[a],) for a in range(3)]
                layer = [(i, j, k) for i in spans[0] for j in spans[1] for k in spans[2]]
                if any(grid.get(v) != kind or v in taken for v in layer):
                    break
                high[axis] += 1
        taken.update((i, j, k) for i in range(low[0], high[0])
                     for j in range(low[1], high[1]) for k in range(low[2], high[2]))
        x0, y0, z0 = (c * scale for c in low)
        x1, y1, z1 = (c * scale - 1 for c in high)
        boxes.append(x0 | y0 << 4 | z0 << 8 | x1 << 12 | y1 << 16 | z1 << 20
                     | materials.index(kind) << 24)
    return boxes


class Hall:
    def __init__(self) -> None:
        self.cells: dict[tuple[int, int, int], str] = {}
        self.entities: dict[tuple[int, int, int], dict] = {}
        self.voxels: dict[tuple[int, int, int], tuple[int, dict]] = {}
        self.rng = random.Random("arcane library")

    # Low-level writes

    def put(self, x: int, y: int, z: int, code: str, **entity) -> None:
        assert 0 <= x < SIZE[0] and 0 <= y < SIZE[1] and 0 <= z < SIZE[2], (x, y, z)
        self.cells[x, y, z] = code
        self.entities.pop((x, y, z), None)
        self.voxels.pop((x, y, z), None)
        if entity:
            self.entities[x, y, z] = {
                "posx": x, "posy": y, "posz": z, "blockCode": code.split(":")[1], **entity
            }

    def sculpt(self, x: int, y: int, z: int, shape: Shape, n: int = 8) -> None:
        """Cut one cell out of a shape: air, a plain block, or a chiselled one."""
        step, grid = 1 / n, {}
        for i in range(n):
            for j in range(n):
                for k in range(n):
                    kind = shape(x + (i + 0.5) * step, y + (j + 0.5) * step, z + (k + 0.5) * step)
                    if kind:
                        grid[i, j, k] = kind
        kinds = sorted(set(grid.values()))
        if not grid:
            self.put(x, y, z, AIR)
        elif len(grid) == n ** 3 and len(kinds) == 1:
            self.put(x, y, z, kinds[0])
        else:
            self.put(x, y, z, "game:chiseledblock", materials=kinds, decorRot=0,
                     rotation=360 << 10, cuboids=cuboids(grid, n, kinds), **side_flags(grid, n))
            self.voxels[x, y, z] = (n, grid)

    def clutter(self, x, y, z, kind, facing=SOUTH, angle=None, block="clutter", **extra) -> None:
        self.put(
            x, y, z, f"game:{block}", type=kind, rotateX=0.0,
            meshAngle=ANGLE[facing] if angle is None else angle, rotateZ=0.0, collected=False,
            repairState=0.0, offsetX=0.0, offsetY=0.0, offsetZ=0.0, **extra,
        )

    def sign(self, x, y, z, wall, text) -> None:
        self.put(
            x, y, z, f"game:sign-wall-{SIDE[wall]}", color=-15132650, text=text,
            meshAngle=0.0, fontSize=16.0, translateable=False,
        )

    def shelves(self, x, z, bottom, height, facing) -> None:
        for y in range(bottom, bottom + height):
            self.clutter(
                x, y, z, EMPTY_SHELF, facing,
                block="clutteredbookshelf", variant="half", type2="",
            )

    def column(self, x, z, bottom, top, code) -> None:
        for y in range(bottom, top + 1):
            self.put(x, y, z, code)

    def post(self, x, z, bottom, top) -> None:
        shape = post(bottom, top)
        for y in range(bottom, top + 1):
            self.sculpt(x, y, z, shape)

    # Shell

    def shell(self) -> None:
        for x in range(5, LAST_X + 1):
            for z in range(1, 18):
                if not inside(x, z):
                    continue
                points = [(x + i / 8 + 0.0625, z + j / 8 + 0.0625)
                          for i in range(8) for j in range(8)]
                curved = any(is_wall(*p) for p in points)
                heights = [vault_height(*p) for p in points]
                low, high = math.floor(min(heights) - 0.5), math.floor(max(heights))
                self.put(x, 0, z, COBBLE)
                self.put(x, FLOOR, z, OAK)
                self.column(x, z, FLOOR + 1, low - 1, AIR)
                if curved or x < APSE_X and radius(x + 0.5, z + 0.5) > APSE_R - 1.2:
                    for y in range(LANDING + 1, low):
                        self.sculpt(x, y, z, apse_wall)
                for y in range(low, high + 1):
                    self.sculpt(x, y, z, vault)
                self.put(x, high + 1, z, COBBLE)
        self.walls()

    def walls(self) -> None:
        for x in range(4, LAST_X + 2):
            for z in range(0, 19):
                if inside(x, z):
                    continue
                touching = [
                    (x + dx, z + dz) for dx in (-1, 0, 1) for dz in (-1, 0, 1)
                    if inside(x + dx, z + dz)
                ]
                if touching:
                    top = max(y for cx, y, cz in self.cells if (cx, cz) in touching)
                    self.put(x, 0, z, COBBLE)
                    self.column(x, z, 1, top, WALL)

    # Entrance end

    def apse(self) -> None:
        for x in range(5, STAIR_X):
            for z in range(1, 18):
                if inside(x, z):
                    self.column(x, z, 2, LANDING - 1, COBBLE)
                    self.put(x, LANDING, z, OAK)
        for x in range(STAIR_X, NAVE_X):
            for z in range(5, 14):
                for y in range(2, LANDING + 1):
                    self.sculpt(x, y, z, broad_stair)
        # Two flights climb either side of the landing to the gallery.
        for x in (10, 11, 12):
            for z in (1, 2, 3, 4, 14, 15, 16, 17):
                if inside(x, z):
                    for y in range(LANDING + 1, GALLERY + 1):
                        self.sculpt(x, y, z, side_flight)
        for z in (5, 13):
            self.post(9, z, 5, 6)
            self.clutter(9, 7, z, "candlestubs-bunch1")

        # Green walls flank the stair, each with a framed plan facing the nave.
        for x in range(STAIR_X, NAVE_X):
            for z in (1, 2, 3, 4, 14, 15, 16, 17):
                self.column(x, z, 2, GALLERY - 2, WALL)
                faces = [SOUTH if z == 4 else NORTH] if z in (4, 14) else []
                faces += [EAST] if x == NAVE_X - 1 else []
                self.sculpt(x, GALLERY - 1, z, cornice(*faces))

        # The librarian's desk, banners, and instruments under the half dome.
        for z in (8, 9, 10):
            self.put(11, 5, z, "game:table-aged")
        self.put(10, 5, 9, "game:chair-aged")
        self.clutter(11, 6, 8, "candlestubs-bunch2")
        for z in (7, 11):
            for y, part in ((9, "top"), (8, "segment"), (7, "bottom")):
                self.clutter(5, y, z, f"banner-sunlarge-blue-{part}", EAST)
        self.clutter(8, 5, 6, "armillary-pristine", angle=0.6)
        self.clutter(8, 5, 12, "armillary2", angle=2.2)
        self.put(14, 16, MID, "game:chandelier-candle4")
        self.sign(5, 6, 8, WEST, "Please return books to their proper shelves")

    # Bookcases

    def pier_ground(self, cx, flip, label) -> None:
        z = self.mirror(flip)
        front, back = (NORTH, SOUTH) if flip else (SOUTH, NORTH)
        for dx in (-1, 0, 1):
            for depth in (1, 2, 3, 4):
                self.column(cx + dx, z(depth), 2, 5, MAHOGANY)
                faces = [(dx, 0)] if dx else []
                faces += [front] if depth == 4 else []
                self.sculpt(cx + dx, 6, z(depth), cornice(*faces))
        for depth in (2, 3):
            self.shelves(cx - 1, z(depth), 2, 4, WEST)
            self.shelves(cx + 1, z(depth), 2, 4, EAST)
        for dx in (-1, 1):
            self.post(cx + dx, z(4), 2, 5)
        self.shelves(cx, z(4), 2, 4, front)
        self.sign(cx, 6, z(5), back, label)

    def flat_ground(self, cx, flip, label) -> None:
        z = self.mirror(flip)
        front, back = (NORTH, SOUTH) if flip else (SOUTH, NORTH)
        for dx in (-2, 2):
            self.post(cx + dx, z(1), 2, 6)
        for dx in (-1, 0, 1):
            self.column(cx + dx, z(1), 2, 6, MAHOGANY)
            self.shelves(cx + dx, z(2), 2, 4, front)
            self.sculpt(cx + dx, 6, z(2), cornice(front, *([(dx, 0)] if dx else [])))
        self.sign(cx, 6, z(3), back, label)

    def end_ground(self, flip, label) -> None:
        z = self.mirror(flip)
        front, back = (NORTH, SOUTH) if flip else (SOUTH, NORTH)
        for dx in (-1, 0, 1):
            for depth in (1, 2, 3):
                self.column(END_BAY + dx, z(depth), 2, 5, MAHOGANY)
                faces = [(dx, 0)] if dx else []
                faces += [front] if depth == 3 else []
                self.sculpt(END_BAY + dx, 6, z(depth), cornice(*faces))
        for dx in (-1, 1):
            self.post(END_BAY + dx, z(3), 2, 5)
        for depth in (1, 2):
            self.shelves(END_BAY + 1, z(depth), 2, 4, EAST)
        self.shelves(END_BAY, z(3), 2, 4, front)
        self.sign(END_BAY, 6, z(4), back, label)

    def case_gallery(self, cx, flip, label, pier) -> None:
        z = self.mirror(flip)
        front, back = (NORTH, SOUTH) if flip else (SOUTH, NORTH)
        if pier:
            for dx in (-1, 0, 1):
                self.column(cx + dx, z(1), 8, 10, MAHOGANY)
                side = [(dx, 0)] if dx else []
                self.sculpt(cx + dx, 11, z(1), cornice(*side))
                self.sculpt(cx + dx, 11, z(2), cornice(front, *side))
            self.shelves(cx - 1, z(1), 8, 3, WEST)
            self.shelves(cx + 1, z(1), 8, 3, EAST)
            for dx in (-1, 1):
                self.post(cx + dx, z(2), 8, 10)
            self.put(cx, 8, z(2), MAHOGANY)
            self.shelves(cx, z(2), 8, 3, front)
        else:
            for dx in (-1, 0, 1):
                self.shelves(cx + dx, z(1), 8, 3, front)
                self.sculpt(cx + dx, 11, z(1), cornice(front))
            for dx in (-2, 2):
                self.post(cx + dx, z(1), 8, 11)
        self.sign(cx, 11, z(3 if pier else 2), back, label)

    def far_end(self) -> None:
        """The curved end wall: bowed cases below, five sections above, and the lit door."""
        front_x = {2: 53, 3: 53, 4: 53, 5: 54, 6: 54, 7: 55, 8: 55}
        for offset in range(-8, 9):
            z, d = MID + offset, abs(offset)
            if d < 2:
                self.sculpt(53, 6, z, cornice(WEST))
                for x in (54, 55):
                    self.column(x, z, 2, 6, MAHOGANY)
                for y in range(2, 6):
                    self.sculpt(54, y, z, far_door, 16)
                continue
            x = front_x[d]
            for fill in range(x + 1, LAST_X + 1):
                self.column(fill, z, 2, 6, MAHOGANY)
            if d == 2:
                self.post(x, z, 2, 5)
            else:
                self.shelves(x, z, 2, 4, WEST)
            self.sculpt(x, 6, z, cornice(WEST))
        self.clutter(55, 3, MID, "lightsource/on/lumi-floor1", WEST, block="jonas-lamp",
                     networkCode="")
        self.sign(52, 6, 4, EAST, self.title(1, "M"))
        self.sign(52, 6, 14, EAST, self.title(1, "N"))

        upper_x = {0: 55, 1: 55, 2: 54, 3: 54, 4: 54, 5: 53, 6: 53, 7: 53, 8: 53}
        for offset in range(-8, 9):
            z, d = MID + offset, abs(offset)
            x = upper_x[d]
            for fill in range(x + 1, LAST_X + 1):
                self.column(fill, z, 8, 11, MAHOGANY)
            if d in (2, 5):
                self.post(x, z, 8, 10)
            else:
                self.shelves(x, z, 8, 3, WEST)
            self.sculpt(x, 11, z, cornice(WEST))
        for letter, x, z in (("M", 52, 2), ("N", 53, 5), ("O", 54, 9), ("P", 53, 13), ("Q", 52, 16)):
            self.sign(x, 11, z, EAST, self.title(2, letter))

    @staticmethod
    def mirror(flip):
        return (lambda z: 18 - z) if flip else (lambda z: z)

    @staticmethod
    def title(floor: int, letter: str) -> str:
        names = GROUND_SECTIONS if floor == 1 else GALLERY_SECTIONS
        return f"{floor}{letter}\n{names[letter]}"

    def bookcases(self) -> None:
        bays = ((PIERS[0], "AB", True), (FLATS[0], "CD", False), (PIERS[1], "EF", True),
                (FLATS[1], "GH", False), (PIERS[2], "IJ", True), (END_BAY, "KL", False))
        for cx, letters, pier in bays:
            for flip, letter in enumerate(letters):
                ground = self.title(1, letter)
                if cx == END_BAY:
                    self.end_ground(flip, ground)
                elif pier:
                    self.pier_ground(cx, flip, ground)
                else:
                    self.flat_ground(cx, flip, ground)
                self.case_gallery(cx, flip, self.title(2, letter), pier)
        self.far_end()

    # Gallery

    def gallery(self) -> None:
        # Time has taken a few lengths of railing.
        gone = {(24, 5), (30, 14), (37, 4), (42, 13), (49, 11)}
        for x in range(STAIR_X, LAST_X + 1):
            for z in range(1, 18):
                insets = [gallery_inset(x + i / 8 + 0.0625, z + j / 8 + 0.0625)
                          for i in range(8) for j in range(8)]
                if max(insets) <= 0:
                    continue
                self.sculpt(x, GALLERY, z, gallery_floor)
                if min(insets) < 0.5 and (x, z) not in gone:
                    self.sculpt(x, GALLERY + 1, z, railing)

    def floor_plan(self, side: int, storey: int) -> None:
        """A framed parchment plan, inlaid voxel by voxel from the finished hall."""
        level = 2 if storey == 1 else GALLERY + 1
        middle, width, bottom, height = side + 1.5, 2.75, 3.0, 1.75

        def shape(x, y, z):
            depth, u, v = x - NAVE_X, z - middle + width / 2, y - bottom
            if not (0 <= u < width and 0 <= v < height) or depth >= 0.125:
                return None
            if min(u, v, width - u, height - v) < 0.125:
                return EBONY
            if depth >= 0.0625:
                return None
            if v < 0.4375:  # two lines of illegible caption
                line = int(v * 16) in (3, 5) and 6 < u * 16 < 38 and int(u * 16) % 5
                return EBONY if line else PARCHMENT
            # One voxel covers 1.5 blocks. Seen from the nave, the apse end is on the left.
            px = int((width - u - 0.125) * 16) * 1.5 - 1
            pz = CENTRE + (int((v - 0.5625) * 16) - 6) * 1.5 - 0.75
            under = [(math.floor(px + i), level, math.floor(pz + k)) for i in (0, 1) for k in (0, 1)]
            if v < 0.5625 or pz > SIZE[2]:
                return PARCHMENT
            if any("bookshelf" in self.cells.get(cell, "") for cell in under):
                return REDWOOD
            x, z = math.floor(px + 0.75), math.floor(pz + 0.75)
            if not inside(x, z):
                near = any(inside(x + i, z + k) for i in (-1, 0, 1) for k in (-1, 0, 1))
                return EBONY if near else PARCHMENT
            void = storey == 2 and px > NAVE_X and gallery_inset(px + 0.75, pz + 0.75) < 0
            return PARCHMENT if void else BIRCH

        for z in range(side, side + 3):
            for y in (3, 4):
                self.sculpt(NAVE_X, y, z, shape, 16)

    # Nave furniture and wear

    def furnish(self) -> None:
        self.floor_plan(1, 2)
        self.floor_plan(15, 1)
        for x, globe in ((PIERS[0], "globe1"), (PIERS[1], "globe3")):
            self.post(x, MID, 2, 2)
            self.clutter(x, 3, MID, globe, angle=0.4 * x)
        for cx in FLATS:
            for dx in (-1, 0, 1):
                for z in (8, 9, 10):
                    self.put(cx + dx, 2, z, "game:table-aged")
                for z in (7, 11):
                    self.put(cx + dx, 2, z, "game:chair-aged")
            self.clutter(cx, 3, MID, "candlestubs-bunch3")
        # Each chandelier hangs where a bay's cross ribs meet, from an uncarved boss.
        for x, candles in ((24, 8), (36, 6), (48, 5)):
            self.put(x, 17, MID, MAHOGANY)
            self.put(x, 18, MID, COBBLE)
            self.put(x, 16, MID, f"game:chandelier-candle{candles}")
        self.put(14, 17, MID, MAHOGANY)
        self.put(14, 18, MID, COBBLE)
        self.clutter(30, 2, 10, "chandelier-ruined3", angle=0.5)  # the one that fell
        self.clutter(42, 2, 7, "table-ruined1", angle=1.1)
        for x, z, name, wall in ((15, 1, "castleruin", NORTH), (15, 17, "oldvillage", SOUTH),
                                 (24, 1, "iris", NORTH), (36, 17, "sunkenruin", SOUTH)):
            self.put(x, 9, z, f"game:painting-{name}-{SIDE[wall]}")
        for x, y, z in ((19, 6, 1), (30, 6, 17), (36, 6, 1), (42, 6, 17), (30, 11, 1),
                        (36, 11, 17), (42, 11, 1), (52, 10, 17)):
            self.put(x, y, z, "game:spiderweb")
        for x, y, z in ((25, FLOOR, 6), (31, FLOOR, 13), (37, FLOOR, 5), (43, FLOOR, 12),
                        (48, FLOOR, 9), (20, FLOOR, 12), (7, LANDING, 13)):
            self.put(x, y, z, SUNKEN)
            self.drain(x + 1, y - 1, z)

    def drain(self, x, y, z) -> None:
        """Swap a buried block for a half-height one, so the cells next to it can't hold water."""
        assert (x, y, z) not in self.voxels
        assert self.cells[x, y + 1, z] != AIR, (x, y, z)
        self.put(x, y, z, SUNKEN)

    def stair_drains(self) -> None:
        for z in range(5, 14):
            for x, y in ((STAIR_X - 1, LANDING - 1), (STAIR_X + 1, 2), (STAIR_X + 2, FLOOR)):
                self.drain(x, y, z)
        for z in (2, 16):
            self.drain(11, LANDING, z)

    # Stair tower: the only part that shows above ground

    def tower(self) -> None:
        ring = ((3, 9), (3, 10), (2, 10), (1, 10), (1, 9), (1, 8), (2, 8), (3, 8))
        for x in range(0, 5):
            for z in range(7, 12):
                wall = x in (0, 4) or z in (7, 11)
                if not wall:
                    self.column(x, z, 0, LANDING, COBBLE)
                    self.column(x, z, LANDING + 1, SIZE[1] - 1, AIR)
                    continue
                top = 24 + self.rng.randrange(0, 5)
                for y in range(0, top + 1):
                    worn = y > 14 and self.rng.random() < 0.35
                    self.put(x, y, z, self.rng.choice((CRACKED, COBBLE)) if worn else BRICK)
        self.column(2, 9, LANDING + 1, 25, "game:debarkedlog-aged-ud")
        # Eight half steps a turn, so four blocks of rise and always room to stand.
        for step in range(0, 43):
            x, z = ring[step % 8]
            y = LANDING + step // 2
            if step % 2:
                self.put(x, y + 1, z, "game:plankslab-aged-down-free")
            else:
                self.put(x, y, z, AGED)
        for y in (5, 6):
            self.put(4, y, MID, AIR)
        # Ways in at two heights, because the ground beside the tower can sit above SURFACE.
        for y in (22, 23):
            self.put(2, y, 11, AIR)
            self.put(2, y, 12, AIR)
        for y in (24, 25):
            self.put(2, y, 7, AIR)

    def build(self) -> "Hall":
        self.shell()
        self.apse()
        self.gallery()
        self.bookcases()
        self.furnish()
        self.stair_drains()
        self.tower()
        return self


def schematic(hall: Hall) -> dict:
    codes = set(hall.cells.values())
    codes.update(kind for entity in hall.entities.values() for kind in entity.get("materials", ()))
    ids = {code: number for number, code in enumerate(sorted(codes), 1)}

    def index(cell):
        x, y, z = cell
        return y << 20 | z << 10 | x

    def encode(entity: dict) -> str:
        # Materials are numbered by the schematic's own block table, like the cells.
        if "materials" in entity:
            entity = {**entity, "materials": [ids[kind] for kind in entity["materials"]]}
        return encode_tree(entity)

    cells = sorted(hall.cells, key=index)
    return {
        "GameVersion": "1.22.0",
        "SizeX": SIZE[0], "SizeY": SIZE[1], "SizeZ": SIZE[2],
        "BlockCodes": {str(number): code for code, number in ids.items()},
        "ItemCodes": {},
        "Indices": [index(cell) for cell in cells],
        "BlockIds": [ids[hall.cells[cell]] for cell in cells],
        "DecorIndices": [], "DecorIds": [],
        "BlockEntities": {
            str(index(cell)): encode(hall.entities[cell])
            for cell in cells if cell in hall.entities
        },
        "Entities": [],
        "ReplaceMode": 2,
        "EntranceRotation": -1,
    }


def render() -> bytes:
    document = schematic(Hall().build())
    return (json.dumps(document, separators=(",", ":")) + "\n").encode("utf-8")


def main() -> None:
    data = render()
    SCHEMATIC.parent.mkdir(parents=True, exist_ok=True)
    SCHEMATIC.write_bytes(data)
    print(f"Wrote {SCHEMATIC.relative_to(ROOT)} ({len(data):,} bytes)")


if __name__ == "__main__":
    main()
