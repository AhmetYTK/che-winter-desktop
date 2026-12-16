"""Restore icon offsets dropped by the Go internal linker for COFF resources."""

import struct
from pathlib import Path


def resource_section(data):
    pe = struct.unpack_from("<I", data, 0x3C)[0]
    count = struct.unpack_from("<H", data, pe + 6)[0]
    optional_size = struct.unpack_from("<H", data, pe + 20)[0]
    for index in range(count):
        offset = pe + 24 + optional_size + 40 * index
        if data[offset : offset + 8].rstrip(b"\0") == b".rsrc":
            return struct.unpack_from("<III", data, offset + 12)
    raise ValueError("Resource section missing")


def patch_icon(executable: Path):
    data = bytearray(executable.read_bytes())
    rva, size, start = resource_section(data)
    root = Path(__file__).resolve().parents[1] / "app"
    count = struct.unpack_from("<H", (root / "Winter.ico").read_bytes(), 4)[0]
    # resource.s lays out the data entries immediately before the aligned images.
    entries = start + 0x140
    images = entries + 16 * (count + 1)
    names = [f"icon{i + 1}.bin" for i in range(count)] + ["group.bin"]
    for index, name in enumerate(names):
        payload = (root / "resources" / name).read_bytes()
        entry = entries + 16 * index
        expected = struct.unpack_from("<I", data, entry + 4)[0]
        position = data.find(payload, images, start + size)
        if expected != len(payload) or position < 0:
            raise ValueError(f"Resource mismatch in {executable}: {name}")
        struct.pack_into("<I", data, entry, rva + position - start)
    executable.write_bytes(data)
