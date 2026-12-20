#!/usr/bin/env python3
"""Generates the placeholder piece illustrations (game/art/pieces/*.svg).

Run from the repository root: python3 tools/generate_pieces.py
"""
import pathlib

OUT = pathlib.Path(__file__).resolve().parent.parent / "game" / "art" / "pieces"

BASE = '<rect x="20" y="80" width="60" height="11" rx="5.5"/>'

# Each shape: (svg shapes drawn with the piece colours, y of the face centre, face x offset)
SHAPES = {
    "p": (
        '<circle cx="50" cy="26" r="14"/>'
        '<rect x="35" y="39" width="30" height="8" rx="4"/>'
        '<path d="M38 80 C40 66 44 56 42 47 L58 47 C56 56 60 66 62 80 Z"/>',
        62, 0,
    ),
    "r": (
        '<path d="M30 18 H39 V26 H45 V18 H55 V26 H61 V18 H70 V38 H30 Z"/>'
        '<path d="M35 38 H65 L69 80 H31 Z"/>',
        58, 0,
    ),
    "b": (
        '<circle cx="50" cy="12" r="5"/>'
        '<ellipse cx="50" cy="36" rx="15" ry="20"/>'
        '<rect x="34" y="54" width="32" height="8" rx="4"/>'
        '<path d="M39 80 C41 70 44 64 42 60 L58 60 C56 64 59 70 61 80 Z"/>',
        36, 0,
    ),
    "q": (
        '<circle cx="22" cy="30" r="4.5"/><circle cx="41" cy="21" r="4.5"/>'
        '<circle cx="59" cy="21" r="4.5"/><circle cx="78" cy="30" r="4.5"/>'
        '<path d="M28 78 L22 34 L36 54 L41 25 L50 52 L59 25 L64 54 L78 34 L72 78 Z"/>',
        60, 0,
    ),
    "k": (
        '<rect x="46" y="6" width="8" height="26" rx="2"/>'
        '<rect x="37" y="14" width="26" height="8" rx="2"/>'
        '<rect x="34" y="34" width="32" height="9" rx="4.5"/>'
        '<path d="M36 80 C36 66 38 54 40 43 H60 C62 54 64 66 64 80 Z"/>',
        62, 0,
    ),
    "n": (
        '<path d="M30 80 C30 62 33 48 44 38 L40 24 L50 29 C64 24 76 34 74 48 '
        'L63 49 C58 54 62 66 66 80 Z"/>',
        0, 0,
    ),
}

COLORS = {
    "w": {"fill": "#fffdf5", "stroke": "#4a3f78", "eye": "#2a2450"},
    "b": {"fill": "#4b4478", "stroke": "#1b1735", "eye": "#ffffff"},
}


def face(kind: str, y: int, c: dict) -> str:
    if kind == "n":
        return (
            f'<circle cx="55" cy="40" r="3" fill="{c["eye"]}" stroke="none"/>'
            f'<path d="M54 46 Q59 50 64 45" fill="none" stroke="{c["eye"]}" '
            'stroke-width="2.4" stroke-linecap="round"/>'
        )
    return (
        f'<circle cx="43.5" cy="{y}" r="3" fill="{c["eye"]}" stroke="none"/>'
        f'<circle cx="56.5" cy="{y}" r="3" fill="{c["eye"]}" stroke="none"/>'
        f'<path d="M43 {y + 8} Q50 {y + 14} 57 {y + 8}" fill="none" stroke="{c["eye"]}" '
        'stroke-width="2.4" stroke-linecap="round"/>'
    )


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    for color, c in COLORS.items():
        for kind, (shapes, face_y, _) in SHAPES.items():
            svg = (
                '<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 100 100">'
                f'<g fill="{c["fill"]}" stroke="{c["stroke"]}" stroke-width="3" stroke-linejoin="round">'
                f"{shapes}{BASE}</g>"
                f"{face(kind, face_y, c)}"
                "</svg>\n"
            )
            (OUT / f"{color}{kind}.svg").write_text(svg, encoding="utf-8")
    print(f"Wrote {len(COLORS) * len(SHAPES)} files to {OUT}")


if __name__ == "__main__":
    main()
