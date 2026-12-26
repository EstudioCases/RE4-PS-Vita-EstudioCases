"""Compila las dos extensiones propias de ARM y verifica que coincidan con el instalador."""
import hashlib
import os
from pathlib import Path
import re
import struct
import subprocess
import tempfile

SRC = Path(__file__).resolve().parent
SDK = Path(os.environ["VITASDK"]) / "bin"
ENV = dict(os.environ, PATH=str(SDK) + os.pathsep + os.environ.get("PATH", ""))


def branch(src, dst):
    """Codifica un salto incondicional Thumb-2 B.W."""
    n = dst - src - 4
    if not -0x1000000 <= n < 0x1000000 or n & 1:
        raise ValueError("Dirección de salto Thumb incorrecta")
    sign = (n >> 24) & 1
    j1 = 1 ^ ((n >> 23) & 1) ^ sign
    j2 = 1 ^ ((n >> 22) & 1) ^ sign
    return struct.pack("<HH", 0xf000 | sign << 10 | ((n >> 12) & 1023),
                       0x9000 | j1 << 13 | j2 << 11 | ((n >> 1) & 2047))


def build(work):
    def tool(name, *args):
        program = str(SDK / ("arm-vita-eabi-" + name))
        return subprocess.check_output([program, *args], cwd=work, env=ENV, text=True)

    common = ["-ffreestanding", "-fno-builtin", "-fno-stack-protector", "-fno-unwind-tables",
              "-fno-asynchronous-unwind-tables", "-Os", "-Wall", "-Werror", "-mcpu=cortex-a9", "-mthumb"]

    tool("as", "-mcpu=cortex-a9", SRC / "glue.s", "-o", "glue.o")
    tool("gcc", *common, "-finput-charset=UTF-8", "-fexec-charset=UTF-8", "-fpie",
         "-fno-optimize-sibling-calls", "-mfpu=neon", "-mfloat-abi=softfp",
         "-c", SRC / "ec.c", "-o", "ec.o")
    tool("ld", "-T", SRC / "layout.ld", "glue.o", "ec.o", "-o", "menu.elf")
    tool("objcopy", "-O", "binary", "menu.elf", "menu.bin")
    tool("as", "-mcpu=cortex-a9", "-mthumb", SRC / "label.s", "-o", "label.o")
    tool("objcopy", "-O", "binary", "label.o", "label.bin")
    nm = tool("nm", "-n", "menu.elf")
    syms = {m[2]: int(m[1], 16) for m in re.finditer(r"^(\w{8}) [TtAa] (\w+)$", nm, re.M)}
    base = syms["ec_state"]
    data = bytearray((work / "menu.bin").read_bytes())
    for name in ("original_boot", "original_options", "original_scan",
                 "message_event", "message_room", "message_area"):
        start = syms[name]
        data[start-base:start-base+4] = branch(start, syms["raw_" + name])
    for name, ret in (("profile_cfg", 0x337990), ("profile_early", 0x338252),
                      ("native_select", 0x802c2), ("native_scroll", 0x80634)):
        start = syms[name + "_end"]
        data[start-base:start-base+4] = branch(start, ret)

    # Se omiten por completo los huecos reservados a las métricas y los píxeles.
    face, slots, texels = (syms[s] - base for s in ("face", "alternate", "texels"))
    label = (work / "label.bin").read_bytes()
    menu = data[:face] + data[slots:texels] + label[:46]

    tool("gcc", *common, "-fPIC", "-nostdlib", "-Wextra", "-c", SRC / "icons.c", "-o", "icons.o")
    tool("as", "-mcpu=cortex-a9", "-mthumb", SRC / "wrap.s", "-o", "wrap.o")
    tool("ld", "-T", SRC / "icons.ld", "wrap.o", "icons.o", "-o", "icons.elf")
    tool("objcopy", "-O", "binary", "icons.elf", "icons.bin")
    buttons = (work / "icons.bin").read_bytes()
    return {"menu.ec": menu, "botones.ec": buttons}


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as work:
        resources = build(Path(work))
    for name, data in resources.items():
        print(name, len(data), hashlib.sha256(data).hexdigest())
        if data != (SRC.parent / "vpk" / name).read_bytes():
            raise SystemExit("El código no coincide con la edición validada: " + name)
