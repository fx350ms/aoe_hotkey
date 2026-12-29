"""
Script hỗ trợ dịch ngược (Reverse Engineering) cho empires.exe / EMPIRESX.EXE
Yêu cầu: pip install -r requirements.txt (pefile + capstone)
"""
import os
import re
import struct
import sys
import pefile
from capstone import Cs, CS_ARCH_X86, CS_MODE_32

DEFAULT_EXE = os.environ.get("AOE_EXE", r"D:\repos\AOE\game_files\empires.exe")

def load_exe(path=DEFAULT_EXE):
    data = open(path, "rb").read()
    pe = pefile.PE(data=data)
    md = Cs(CS_ARCH_X86, CS_MODE_32)

    def off2va(o):
        for s in pe.sections:
            if s.PointerToRawData <= o < s.PointerToRawData + s.SizeOfRawData:
                return 0x400000 + s.VirtualAddress + o - s.PointerToRawData
        return None

    def va2off(v):
        for s in pe.sections:
            a = 0x400000 + s.VirtualAddress
            if a <= v < a + s.SizeOfRawData:
                return s.PointerToRawData + v - a
        return None

    text = pe.sections[0]
    tb = 0x401000
    td = data[text.PointerToRawData:text.PointerToRawData + text.SizeOfRawData]

    def xrefs(va):
        return [tb + m.start() for m in re.finditer(re.escape(struct.pack("<I", va)), td)]

    def dis(start, end):
        o = va2off(start)
        for ins in md.disasm(data[o:o + (end - start)], start):
            print(f"{ins.address:08x}: {ins.mnemonic:8s} {ins.op_str}")

    return data, pe, md, off2va, va2off, xrefs, dis

if __name__ == "__main__":
    exe = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_EXE
    data, pe, md, off2va, va2off, xrefs, dis = load_exe(exe)
    print(f"Loaded {exe}: {len(data)} bytes, {len(pe.sections)} sections")
