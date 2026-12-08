#!/usr/bin/env python3
"""
Gera o código C dos layouts de teclado "estilo Mac" do NerdKeys.

Cada layout é descrito aqui mesmo (tabelas próprias do NerdKeys, montadas a partir de
como os layouts do macOS se comportam): o que cada tecla digita normal, com Shift,
com Option (⌥ = AltGr no Windows) e com Shift+Option, e quais são teclas de acento
(teclas mortas). As composições de acento + letra saem da normalização Unicode.

Uso: python3 layouts/generate.py   (grava layouts/src/<dll>.c; o CI compila com o MSVC)
"""
import os
import unicodedata

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "src")

# Acentos: caractere que identifica o acento -> (acento combinante, texto com espaço).
# O mesmo acento pode ter "ids" diferentes (' do EUA-Internacional e ´ do ⌥E) para que
# espaço depois dele dê o caractere que a pessoa espera.
ACCENTS = {
    "´": ("́", "´"),  # ´ agudo (⌥E)
    "'":      ("́", "'"),       # ' agudo (tecla ' no internacional)
    "¨": ("̈", "¨"),  # ¨ trema (⌥U)
    '"':      ("̈", '"'),       # " trema (Shift+' no internacional)
    "ˆ": ("̂", "ˆ"),  # ˆ circunflexo (⌥I)
    "^":      ("̂", "^"),       # ^ circunflexo (Shift+6 no internacional)
    "`":      ("̀", "`"),       # ` grave
    "˜": ("̃", "˜"),  # ˜ til (⌥N)
    "~":      ("̃", "~"),       # ~ til (Shift+` no internacional)
}

# Fileiras do Magic Keyboard (padrão americano): VK do Windows, normal, Shift.
BASE_US = [
    ("VK_OEM_3", "`", "~"), ("'1'", "1", "!"), ("'2'", "2", "@"), ("'3'", "3", "#"), ("'4'", "4", "$"),
    ("'5'", "5", "%"), ("'6'", "6", "^"), ("'7'", "7", "&"), ("'8'", "8", "*"), ("'9'", "9", "("),
    ("'0'", "0", ")"), ("VK_OEM_MINUS", "-", "_"), ("VK_OEM_PLUS", "=", "+"),
    ("'Q'", "q", "Q"), ("'W'", "w", "W"), ("'E'", "e", "E"), ("'R'", "r", "R"), ("'T'", "t", "T"),
    ("'Y'", "y", "Y"), ("'U'", "u", "U"), ("'I'", "i", "I"), ("'O'", "o", "O"), ("'P'", "p", "P"),
    ("VK_OEM_4", "[", "{"), ("VK_OEM_6", "]", "}"), ("VK_OEM_5", "\\", "|"),
    ("'A'", "a", "A"), ("'S'", "s", "S"), ("'D'", "d", "D"), ("'F'", "f", "F"), ("'G'", "g", "G"),
    ("'H'", "h", "H"), ("'J'", "j", "J"), ("'K'", "k", "K"), ("'L'", "l", "L"), ("VK_OEM_1", ";", ":"),
    ("VK_OEM_7", "'", '"'),
    ("'Z'", "z", "Z"), ("'X'", "x", "X"), ("'C'", "c", "C"), ("'V'", "v", "V"), ("'B'", "b", "B"),
    ("'N'", "n", "N"), ("'M'", "m", "M"), ("VK_OEM_COMMA", ",", "<"), ("VK_OEM_PERIOD", ".", ">"),
    ("VK_OEM_2", "/", "?"),
    ("VK_OEM_102", "\\", "|"),   # tecla extra dos teclados ISO
]

# Option (⌥) e Shift+Option do layout U.S./ABC do Mac. "dead:X" = tecla de acento X.
OPTION_US = {
    "VK_OEM_3": ("dead:`", "`"),
    "'1'": ("¡", "⁄"), "'2'": ("™", "€"), "'3'": ("£", "‹"), "'4'": ("¢", "›"), "'5'": ("∞", "ﬁ"),
    "'6'": ("§", "ﬂ"), "'7'": ("¶", "‡"), "'8'": ("•", "°"), "'9'": ("ª", "·"), "'0'": ("º", "‚"),
    "VK_OEM_MINUS": ("–", "—"), "VK_OEM_PLUS": ("≠", "±"),
    "'Q'": ("œ", "Œ"), "'W'": ("∑", "„"), "'E'": ("dead:´", "´"), "'R'": ("®", "‰"),
    "'T'": ("†", "ˇ"), "'Y'": ("¥", "Á"), "'U'": ("dead:¨", "¨"), "'I'": ("dead:ˆ", "ˆ"),
    "'O'": ("ø", "Ø"), "'P'": ("π", "∏"), "VK_OEM_4": ("“", "”"), "VK_OEM_6": ("‘", "’"),
    "VK_OEM_5": ("«", "»"),
    "'A'": ("å", "Å"), "'S'": ("ß", "Í"), "'D'": ("∂", "Î"), "'F'": ("ƒ", "Ï"), "'G'": ("©", "˝"),
    "'H'": ("˙", "Ó"), "'J'": ("∆", "Ô"), "'K'": ("˚", ""), "'L'": ("¬", "Ò"), "VK_OEM_1": ("…", "Ú"),
    "VK_OEM_7": ("æ", "Æ"),
    "'Z'": ("Ω", "¸"), "'X'": ("≈", "˛"), "'C'": ("ç", "Ç"), "'V'": ("√", "◊"), "'B'": ("∫", "ı"),
    "'N'": ("dead:˜", "˜"), "'M'": ("µ", "Â"), "VK_OEM_COMMA": ("≤", "¯"),
    "VK_OEM_PERIOD": ("≥", "˘"), "VK_OEM_2": ("÷", "¿"),
    "VK_OEM_102": ("«", "»"),
}

def us_abc():
    return {vk: [n, s] + list(OPTION_US.get(vk, ("", ""))) for vk, n, s in BASE_US}

def us_international():
    """Teclas de acento do EUA-Internacional (' " ` ~ ^) + Option do Mac."""
    keys = us_abc()
    keys["VK_OEM_7"][0:2] = ["dead:'", 'dead:"']
    keys["VK_OEM_3"][0:2] = ["dead:`", "dead:~"]
    keys["'6'"][1] = "dead:^"
    return keys

# Layouts feitos à mão (KLID fixo: o app e o "Automático" dependem deles).
LAYOUTS = [
    dict(dll="kbdnkus", klid="a0000409", text="ABC - Mac", keys=us_abc, cedilla=False),
    dict(dll="kbdnkin", klid="a0000416", text="Português (Brasil) - Mac", keys=us_international, cedilla=True,
         extra_klids=[("a0010409", "US International - Mac")]),
]

# Scan code de cada tecla do padrão americano (para os layouts feitos à mão).
US_SCAN = {
    "VK_OEM_3": 0x29, "'1'": 0x02, "'2'": 0x03, "'3'": 0x04, "'4'": 0x05, "'5'": 0x06, "'6'": 0x07, "'7'": 0x08,
    "'8'": 0x09, "'9'": 0x0A, "'0'": 0x0B, "VK_OEM_MINUS": 0x0C, "VK_OEM_PLUS": 0x0D,
    "'Q'": 0x10, "'W'": 0x11, "'E'": 0x12, "'R'": 0x13, "'T'": 0x14, "'Y'": 0x15, "'U'": 0x16, "'I'": 0x17,
    "'O'": 0x18, "'P'": 0x19, "VK_OEM_4": 0x1A, "VK_OEM_6": 0x1B, "VK_OEM_5": 0x2B,
    "'A'": 0x1E, "'S'": 0x1F, "'D'": 0x20, "'F'": 0x21, "'G'": 0x22, "'H'": 0x23, "'J'": 0x24, "'K'": 0x25,
    "'L'": 0x26, "VK_OEM_1": 0x27, "VK_OEM_7": 0x28,
    "'Z'": 0x2C, "'X'": 0x2D, "'C'": 0x2E, "'V'": 0x2F, "'B'": 0x30, "'N'": 0x31, "'M'": 0x32,
    "VK_OEM_COMMA": 0x33, "VK_OEM_PERIOD": 0x34, "VK_OEM_2": 0x35, "VK_OEM_102": 0x56,
}
SCAN_US_VK = {v: k for k, v in US_SCAN.items()}

# Ctrl + [ ] \ dão os caracteres de controle de sempre (Ctrl+[ = Esc nos terminais).
CTRL = {"VK_OEM_4": "0x001B", "VK_OEM_6": "0x001D", "VK_OEM_5": "0x001C", "VK_OEM_102": "0x001C"}

LETTERS = "aeiouyAEIOUYnNcCsSzZgGhHjJwWlLrR"


def compose(accent, base, cedilla):
    comb, _ = ACCENTS[accent]
    if cedilla and comb == "\u0301" and base in "cC":
        return "ç" if base == "c" else "Ç"
    out = unicodedata.normalize("NFC", base + comb)
    return out if len(out) == 1 else None


def hand_spec(layout):
    """Converte um layout feito à mão no formato comum (scan -> colunas)."""
    keys = layout["keys"]()
    spec = {"keys": {}, "caps": set(), "trans": {}}
    for vk, cols in keys.items():
        sc = US_SCAN[vk]
        out = []
        for c in cols:
            out.append(("dead", c[5:]) if c.startswith("dead:") else ("text", c))
        spec["keys"][sc] = out
        if len(vk) == 3 and vk[1].isalpha():
            spec["caps"].add(sc)
    for vk, cols in keys.items():
        for c in cols:
            if c.startswith("dead:"):
                a = c[5:]
                t = spec["trans"].setdefault(a, {})
                for b in LETTERS:
                    r = compose(a, b, layout["cedilla"])
                    if r:
                        t[b] = r
                t[" "] = ACCENTS[a][1]
    spec["space"] = [" ", " ", "\u00a0", "\u00a0"]
    return spec


# ---------------------------------------------------------------- CLDR (layouts do macOS)
# Dados: Unicode CLDR release-43, keyboards/osx (licença Unicode, ver layouts/CLDR-LICENSE.txt).

ISO_SCAN = {"E00": 0x29, "B00": 0x56, "D13": 0x2B, "C12": 0x2B, "A03": 0x39}
for i in range(1, 13):
    ISO_SCAN["E%02d" % i] = 0x01 + i
for i in range(1, 13):
    ISO_SCAN["D%02d" % i] = 0x0F + i
for i in range(1, 12):
    ISO_SCAN["C%02d" % i] = 0x1D + i
for i in range(1, 11):
    ISO_SCAN["B%02d" % i] = 0x2B + i

# Idioma (LANGID) de cada locale do CLDR, para o KLID.
LANGID = {
    "ar": 0x0401, "az": 0x042C, "be": 0x0423, "bg": 0x0402, "bn": 0x0445, "bo": 0x0451, "chr": 0x045C,
    "ckb": 0x0492, "cs": 0x0405, "cy": 0x0452, "da": 0x0406, "de-AT": 0x0C07, "de-BE": 0x0407,
    "de-CH": 0x0807, "de": 0x0407, "el": 0x0408, "el-POLYTON": 0x0408, "en-AU": 0x0C09, "en-CA": 0x1009,
    "en-GB": 0x0809, "en": 0x0409, "es": 0x0C0A, "et": 0x0425, "fa-AF": 0x048C, "fa": 0x0429,
    "fi": 0x040B, "fo": 0x0438, "fr-BE": 0x080C, "fr-CA": 0x0C0C, "fr-CH": 0x100C, "fr": 0x040C,
    "ga": 0x083C, "gu": 0x0447, "haw": 0x0475, "he": 0x040D, "hi": 0x0439, "hr": 0x041A, "hu": 0x040E,
    "hy": 0x042B, "hy-AREVMDA": 0x042B, "is": 0x040F, "it": 0x0410, "iu": 0x045D, "ka": 0x0437,
    "kk": 0x043F, "km": 0x0453, "kn": 0x044B, "lt": 0x0427, "lv": 0x0426, "mi": 0x0481, "mk": 0x042F,
    "ml": 0x044C, "ms": 0x043E, "mt": 0x043A, "my": 0x0455, "nb": 0x0414, "ne": 0x0461, "nl-BE": 0x0813,
    "nl": 0x0413, "or": 0x0448, "pa": 0x0446, "pl": 0x0415, "ps": 0x0463, "pt-PT": 0x0816, "pt": 0x0416,
    "ro": 0x0418, "ru": 0x0419, "se": 0x043B, "si": 0x045B, "sk": 0x041B, "sl": 0x0424, "sr-Latn": 0x081A,
    "sr": 0x0C1A, "sv": 0x041D, "te": 0x044A, "th": 0x041E, "tr": 0x041F, "ug": 0x0480, "uk": 0x0422,
    "ur": 0x0420, "uz-Arab": 0x0443, "vi": 0x042A,
}

import re
import xml.etree.ElementTree as ET


def unescape(text):
    return re.sub(r"\\u\{([0-9A-Fa-f]+)\}", lambda m: chr(int(m.group(1), 16)), text)


def state_of(modifiers):
    """Estado (shift, opt) de um keyMap, ou None se exige cmd/ctrl/caps."""
    if modifiers is None or modifiers == "":
        return (False, False)
    for alt in modifiers.split():
        req = set()
        for tok in alt.split("+"):
            if tok.endswith("?"):
                continue
            tok = tok.rstrip("LR") if tok not in ("ctrl", "cmd") else tok
            if tok in ("shiftL", "shiftR"):
                tok = "shift"
            if tok in ("optL", "optR"):
                tok = "opt"
            req.add(tok.replace("L", "").replace("R", "") if tok.startswith(("ctrl", "cmd")) else tok)
        if req <= {"shift", "opt"}:
            return ("shift" in req, "opt" in req)
    return None


def caps_only(modifiers):
    if not modifiers:
        return False
    for alt in modifiers.split():
        req = {t for t in alt.split("+") if not t.endswith("?")}
        if req == {"caps"}:
            return True
    return False


def cldr_spec(path):
    root = ET.parse(path).getroot()
    name = root.find("names/name").get("value")
    trans = {}
    tr = root.find("transforms")
    if tr is not None:
        for t in tr.findall("transform"):
            f, to = unescape(t.get("from")), unescape(t.get("to"))
            if len(f) == 2:
                trans.setdefault(f[0], {})[f[1]] = to
    states = {}
    capsmap = {}
    for km in root.findall("keyMap"):
        mods = km.get("modifiers")
        entries = {}
        for m in km.findall("map"):
            entries[m.get("iso")] = (unescape(m.get("to")), m.get("transform") != "no")
        if caps_only(mods):
            capsmap = entries
            continue
        st = state_of(mods)
        if st is not None and st not in states:
            states[st] = entries
    order = [(False, False), (True, False), (False, True), (True, True)]
    spec = {"name": name, "keys": {}, "caps": set(), "trans": {}, "space": [" ", " ", "\u00a0", "\u00a0"]}
    used_dead = set()
    for iso, sc in ISO_SCAN.items():
        cols = []
        for st in order:
            text, can_dead = states.get(st, {}).get(iso, ("", True))
            if len(text) == 1 and can_dead and text in trans:
                cols.append(("dead", text))
                used_dead.add(text)
            else:
                cols.append(("text", text if all(ord(c) >= 0x20 for c in text) else ""))
        if iso == "A03":
            spec["space"] = [c[1] if c[0] == "text" and c[1] else d for c, d in zip(cols, [" ", " ", "\u00a0", "\u00a0"])]
            continue
        if sc in spec["keys"] and iso == "C12":
            continue
        if all(c == ("text", "") for c in cols):
            continue
        spec["keys"][sc] = cols
        n, sh = cols[0], cols[1]
        cp = capsmap.get(iso)
        if cp and n[0] == "text" and sh[0] == "text" and cp[0] == sh[1] and n[1] != sh[1]:
            spec["caps"].add(sc)
    spec["trans"] = {d: trans[d] for d in used_dead}
    return spec


# ---------------------------------------------------------------- VKs

US_VK_BY_SCAN = {sc: vk for vk, sc in US_SCAN.items()}
OEM_POOL = ["VK_OEM_1", "VK_OEM_2", "VK_OEM_3", "VK_OEM_4", "VK_OEM_5", "VK_OEM_6", "VK_OEM_7", "VK_OEM_8",
            "VK_OEM_102", "VK_OEM_PLUS", "VK_OEM_MINUS", "VK_OEM_COMMA", "VK_OEM_PERIOD"]


def assign_vks(spec):
    """VK por tecla: letras seguem a letra que a tecla digita (atalhos como no Mac)."""
    vk = {}
    for sc in spec["keys"]:
        vk[sc] = US_VK_BY_SCAN.get(sc, "VK_OEM_8")
    for sc, cols in spec["keys"].items():
        kind, text = cols[0]
        if kind == "text" and len(text) == 1 and "a" <= text <= "z" and sc not in range(0x02, 0x0C):
            vk[sc] = "'%s'" % text.upper()
    # resolve repetidos: quem ficou com uma letra que outra tecla "tomou" recebe um OEM livre
    seen = {}
    for sc in sorted(spec["keys"]):
        seen.setdefault(vk[sc], []).append(sc)
    used = set(vk.values())
    free = [o for o in OEM_POOL if o not in used]
    for v, scs in seen.items():
        if len(scs) > 1:
            keep = [s for s in scs if spec["keys"][s][0][1].upper() == v.strip("'")] or scs[:1]
            for s in scs:
                if s not in keep[:1]:
                    vk[s] = free.pop(0) if free else "VK_OEM_8"
    return vk


# ---------------------------------------------------------------- emissor

def wch(c):
    return "0x%04X" % ord(c)


def emit(spec, title):
    vks = assign_vks(spec)
    rows, ligs = [], []
    for sc in sorted(spec["keys"]):
        cols = spec["keys"][sc]
        vk = vks[sc]
        out, dead = [], []
        for i, (kind, text) in enumerate(cols):
            if kind == "dead":
                out.append("WCH_DEAD"); dead.append(wch(text))
            elif text == "":
                out.append("WCH_NONE"); dead.append("WCH_NONE")
            else:
                units = text.encode("utf-16-le")
                n = len(units) // 2
                if n == 1:
                    out.append(wch(text))
                elif n <= 4:
                    out.append("WCH_LGTR")
                    codes = [int.from_bytes(units[j:j + 2], "little") for j in range(0, len(units), 2)]
                    col = [0, 1, 3, 4][i]
                    ligs.append("    {%s, %d, {%s}}," % (vk, col, ", ".join("0x%04X" % c for c in codes + [0xF002] * (4 - n))))
                else:
                    out.append("WCH_NONE")
                dead.append("WCH_NONE")
        caplok = "CAPLOK" if sc in spec["caps"] else "0"
        cols5 = [out[0], out[1], CTRL.get(vk, "WCH_NONE"), out[2], out[3]]
        dead5 = [dead[0], dead[1], "WCH_NONE", dead[2], dead[3]]
        rows.append("    {%s, %s, {%s}}," % (vk, caplok, ", ".join(cols5)))
        if any(d != "WCH_NONE" for d in dead5):
            rows.append("    {0xFF, 0, {%s}}," % ", ".join(dead5))
    sp = spec["space"]
    space = "    { VK_SPACE, 0, { %s, %s, ' ', %s, %s } }," % tuple(wch(c[:1] or " ") for c in sp)
    trans = []
    for a in sorted(spec["trans"]):
        for b, r in sorted(spec["trans"][a].items()):
            if len(r) == 1 and len(b) == 1 and ord(b) < 0x10000 and ord(r) < 0x10000:
                trans.append("    DEADTRANS(0x%04X, 0x%04X, 0x%04X, 0x0000)," % (ord(b), ord(a), ord(r)))
    dead_names = "\n".join('    L"\\x%04X" L"%s",' % (ord(a), unicodedata.name(a, "DEAD KEY").title().replace('"', ""))
                           for a in sorted(spec["trans"]))
    # ausVK: T-macros do teclado americano, trocando as teclas de digitar
    tvals = []
    for sc in range(0x7F):
        if sc in vks:
            tvals.append(vks[sc])
        else:
            tvals.append(T_DEFAULT.get(sc, "T%02X" % sc))
    ausvk = ",\n".join("    " + ", ".join(tvals[i:i + 8]) for i in range(0, len(tvals), 8))
    lig_table = ""
    lig_ref = "0, 0, NULL"
    if ligs:
        lig_table = "static ALLOC_SECTION_LDATA LIGATURE4 aLigature[] = {\n%s\n    { 0, 0, 0, 0, 0, 0 }\n};\n" % "\n".join(ligs)
        lig_ref = "4, sizeof(aLigature[0]), (PLIGATURE1)aLigature"
    return TEMPLATE % dict(text=title, ausvk=ausvk, wchars5="\n".join(rows), space=space,
                           deadtrans="\n".join(trans), deadnames=dead_names, ligatures=lig_table, ligref=lig_ref, source="%(source)s")


T_DEFAULT = {
    0x36: "T36 | KBDEXT", 0x37: "T37 | KBDMULTIVK", 0x45: "T45 | KBDEXT | KBDMULTIVK", 0x46: "T46 | KBDMULTIVK",
    **{sc: "T%02X | KBDNUMPAD | KBDSPECIAL" % sc for sc in (0x47, 0x48, 0x49, 0x4B, 0x4C, 0x4D, 0x4F, 0x50, 0x51, 0x52, 0x53)},
}

TEMPLATE = r'''//---------------------------------------------------------------------------
// %(text)s
// Gerado por layouts/generate.py (NerdKeys). Não edite à mão.
// %(source)s
//---------------------------------------------------------------------------

#define KBD_TYPE 4

#include <windows.h>
#include <kbd.h>

#if defined(_M_IA64) || defined(_M_AMD64) || defined(_M_ARM64)
#pragma section(".data")
#define ALLOC_SECTION_LDATA __declspec(allocate(".data"))
#else
#pragma data_seg(".data")
#define ALLOC_SECTION_LDATA
#endif

static ALLOC_SECTION_LDATA USHORT ausVK[] = {
%(ausvk)s
};

static ALLOC_SECTION_LDATA VSC_VK aE0VscToVk[] = {
    { 0x10, X10 | KBDEXT }, { 0x19, X19 | KBDEXT }, { 0x1D, X1D | KBDEXT }, { 0x20, X20 | KBDEXT },
    { 0x21, X21 | KBDEXT }, { 0x22, X22 | KBDEXT }, { 0x24, X24 | KBDEXT }, { 0x2E, X2E | KBDEXT },
    { 0x30, X30 | KBDEXT }, { 0x32, X32 | KBDEXT }, { 0x35, X35 | KBDEXT }, { 0x37, X37 | KBDEXT },
    { 0x38, X38 | KBDEXT }, { 0x47, X47 | KBDEXT }, { 0x48, X48 | KBDEXT }, { 0x49, X49 | KBDEXT },
    { 0x4B, X4B | KBDEXT }, { 0x4D, X4D | KBDEXT }, { 0x4F, X4F | KBDEXT }, { 0x50, X50 | KBDEXT },
    { 0x51, X51 | KBDEXT }, { 0x52, X52 | KBDEXT }, { 0x53, X53 | KBDEXT }, { 0x5B, X5B | KBDEXT },
    { 0x5C, X5C | KBDEXT }, { 0x5D, X5D | KBDEXT }, { 0x5F, X5F | KBDEXT }, { 0x65, X65 | KBDEXT },
    { 0x66, X66 | KBDEXT }, { 0x67, X67 | KBDEXT }, { 0x68, X68 | KBDEXT }, { 0x69, X69 | KBDEXT },
    { 0x6A, X6A | KBDEXT }, { 0x6B, X6B | KBDEXT }, { 0x6C, X6C | KBDEXT }, { 0x6D, X6D | KBDEXT },
    { 0x1C, X1C | KBDEXT }, { 0x46, X46 | KBDEXT },
    { 0, 0 }
};

static ALLOC_SECTION_LDATA VSC_VK aE1VscToVk[] = {
    { 0x1D, Y1D },
    { 0, 0 }
};

static ALLOC_SECTION_LDATA VK_TO_BIT aVkToBits[] = {
    { VK_SHIFT, KBDSHIFT },
    { VK_CONTROL, KBDCTRL },
    { VK_MENU, KBDALT },
    { 0, 0 }
};

// Option (⌥) = AltGr (Ctrl+Alt). Alt sozinho não digita (o NerdKeys transforma o ⌥
// esquerdo em AltGr enquanto um layout Mac está em uso).
static ALLOC_SECTION_LDATA MODIFIERS CharModifiers = {
    &aVkToBits[0],
    7,
    {
        0,            // nada
        1,            // Shift
        2,            // Ctrl
        SHFT_INVALID, // Shift + Ctrl
        SHFT_INVALID, // Alt
        SHFT_INVALID, // Shift + Alt
        3,            // Ctrl + Alt (AltGr = Option)
        4             // Shift + Ctrl + Alt (Shift + Option)
    }
};

static ALLOC_SECTION_LDATA VK_TO_WCHARS2 aVkToWch2[] = {
    { VK_TAB, 0, { '\t', '\t' } },
    { VK_ADD, 0, { '+', '+' } },
    { VK_DIVIDE, 0, { '/', '/' } },
    { VK_MULTIPLY, 0, { '*', '*' } },
    { VK_SUBTRACT, 0, { '-', '-' } },
    { 0, 0, 0, 0 }
};

static ALLOC_SECTION_LDATA VK_TO_WCHARS3 aVkToWch3[] = {
    { VK_BACK, 0, { 0x0008, 0x0008, 0x007F } },
    { VK_ESCAPE, 0, { 0x001B, 0x001B, 0x001B } },
    { VK_RETURN, 0, { '\r', '\r', '\n' } },
    { VK_CANCEL, 0, { 0x0003, 0x0003, 0x0003 } },
    { 0, 0, 0, 0, 0 }
};

// normal, Shift, Ctrl, Option (AltGr), Shift+Option. Linhas 0xFF: acento da tecla de cima.
static ALLOC_SECTION_LDATA VK_TO_WCHARS5 aVkToWch5[] = {
%(wchars5)s
%(space)s
    { 0, 0, 0, 0, 0, 0, 0 }
};

static ALLOC_SECTION_LDATA VK_TO_WCHARS1 aVkToWch1[] = {
    { VK_NUMPAD0, 0, '0' }, { VK_NUMPAD1, 0, '1' }, { VK_NUMPAD2, 0, '2' }, { VK_NUMPAD3, 0, '3' },
    { VK_NUMPAD4, 0, '4' }, { VK_NUMPAD5, 0, '5' }, { VK_NUMPAD6, 0, '6' }, { VK_NUMPAD7, 0, '7' },
    { VK_NUMPAD8, 0, '8' }, { VK_NUMPAD9, 0, '9' }, { VK_DECIMAL, 0, '.' },
    { 0, 0, '\0' }
};

static ALLOC_SECTION_LDATA VK_TO_WCHAR_TABLE aVkToWcharTable[] = {
    { (PVK_TO_WCHARS1)aVkToWch5, 5, sizeof(aVkToWch5[0]) },
    { (PVK_TO_WCHARS1)aVkToWch3, 3, sizeof(aVkToWch3[0]) },
    { (PVK_TO_WCHARS1)aVkToWch2, 2, sizeof(aVkToWch2[0]) },
    { (PVK_TO_WCHARS1)aVkToWch1, 1, sizeof(aVkToWch1[0]) },
    { NULL, 0, 0 }
};

static ALLOC_SECTION_LDATA VSC_LPWSTR aKeyNames[] = {
    { 0x01, L"Esc" }, { 0x0E, L"Backspace" }, { 0x0F, L"Tab" }, { 0x1C, L"Enter" },
    { 0x1D, L"Ctrl" }, { 0x2A, L"Shift" }, { 0x36, L"Right Shift" }, { 0x37, L"Num *" },
    { 0x38, L"Alt" }, { 0x39, L"Space" }, { 0x3A, L"Caps Lock" },
    { 0x3B, L"F1" }, { 0x3C, L"F2" }, { 0x3D, L"F3" }, { 0x3E, L"F4" }, { 0x3F, L"F5" }, { 0x40, L"F6" },
    { 0x41, L"F7" }, { 0x42, L"F8" }, { 0x43, L"F9" }, { 0x44, L"F10" }, { 0x45, L"Pause" },
    { 0x46, L"Scroll Lock" }, { 0x47, L"Num 7" }, { 0x48, L"Num 8" }, { 0x49, L"Num 9" },
    { 0x4A, L"Num -" }, { 0x4B, L"Num 4" }, { 0x4C, L"Num 5" }, { 0x4D, L"Num 6" }, { 0x4E, L"Num +" },
    { 0x4F, L"Num 1" }, { 0x50, L"Num 2" }, { 0x51, L"Num 3" }, { 0x52, L"Num 0" }, { 0x53, L"Num Del" },
    { 0x54, L"Sys Req" }, { 0x57, L"F11" }, { 0x58, L"F12" }, { 0x7C, L"F13" }, { 0x7D, L"F14" },
    { 0x7E, L"F15" }, { 0x7F, L"F16" }, { 0x80, L"F17" }, { 0x81, L"F18" }, { 0x82, L"F19" },
    { 0x83, L"F20" }, { 0x84, L"F21" }, { 0x85, L"F22" }, { 0x86, L"F23" }, { 0x87, L"F24" },
    { 0, NULL }
};

static ALLOC_SECTION_LDATA VSC_LPWSTR aKeyNamesExt[] = {
    { 0x1C, L"Num Enter" }, { 0x1D, L"Right Ctrl" }, { 0x35, L"Num /" }, { 0x37, L"Prnt Scrn" },
    { 0x38, L"Right Alt" }, { 0x45, L"Num Lock" }, { 0x46, L"Break" }, { 0x47, L"Home" },
    { 0x48, L"Up" }, { 0x49, L"Page Up" }, { 0x4B, L"Left" }, { 0x4D, L"Right" }, { 0x4F, L"End" },
    { 0x50, L"Down" }, { 0x51, L"Page Down" }, { 0x52, L"Insert" }, { 0x53, L"Delete" },
    { 0x54, L"<00>" }, { 0x56, L"Help" }, { 0x5B, L"Left Windows" }, { 0x5C, L"Right Windows" },
    { 0x5D, L"Application" },
    { 0, NULL }
};

static ALLOC_SECTION_LDATA DEADKEY_LPWSTR aKeyNamesDead[] = {
%(deadnames)s
    NULL
};

static ALLOC_SECTION_LDATA DEADKEY aDeadKey[] = {
%(deadtrans)s
    { 0, 0, 0 }
};

%(ligatures)s
static ALLOC_SECTION_LDATA KBDTABLES KbdTables = {
    &CharModifiers,
    aVkToWcharTable,
    aDeadKey,
    aKeyNames,
    aKeyNamesExt,
    aKeyNamesDead,
    ausVK,
    sizeof(ausVK) / sizeof(ausVK[0]),
    aE0VscToVk,
    aE1VscToVk,
    MAKELONG(KLLF_ALTGR, KBD_VERSION),
    %(ligref)s,
    4, 0
};

__declspec(dllexport) PKBDTABLES KbdLayerDescriptor(void)
{
    return &KbdTables;
}
'''

RC = r'''#include <windows.h>

VS_VERSION_INFO VERSIONINFO
 FILEVERSION 1,0,0,0
 PRODUCTVERSION 1,0,0,0
 FILEOS VOS_NT_WINDOWS32
 FILETYPE VFT_DLL
 FILESUBTYPE VFT2_DRV_KEYBOARD
BEGIN
    BLOCK "StringFileInfo"
    BEGIN
        BLOCK "040904B0"
        BEGIN
            VALUE "CompanyName", "NerdWork\0"
            VALUE "FileDescription", "%(text)s\0"
            VALUE "FileVersion", "1.0.0.0\0"
            VALUE "InternalName", "%(dll)s\0"
            VALUE "LegalCopyright", "Copyright (c) 2026 NerdWork\0"
            VALUE "OriginalFilename", "%(dll)s.dll\0"
            VALUE "ProductName", "NerdKeys\0"
            VALUE "ProductVersion", "1.0.0.0\0"
        END
    END
    BLOCK "VarFileInfo"
    BEGIN
        VALUE "Translation", 0x0409, 0x04B0
    END
END
'''

CLDR_URL = "https://codeload.github.com/unicode-org/cldr/tar.gz/refs/tags/release-43"


def cldr_dir():
    """Pasta com keyboards/osx do CLDR 43 (baixa uma vez para layouts/.cldr)."""
    d = os.path.join(HERE, ".cldr")
    osx = os.path.join(d, "keyboards", "osx")
    if os.path.isdir(osx):
        return osx
    import io, tarfile, urllib.request
    os.makedirs(d, exist_ok=True)
    data = urllib.request.urlopen(CLDR_URL).read()
    with tarfile.open(fileobj=io.BytesIO(data), mode="r:gz") as tar:
        for m in tar.getmembers():
            parts = m.name.split("/", 1)
            if len(parts) == 2 and (parts[1].startswith("keyboards/osx/") or parts[1] == "unicode-license.txt"):
                m.name = parts[1]
                tar.extract(m, d)
    return osx


NAME_FIX = {
    "USInternational-PC": "U.S. International - PC", "FinnishSami-PC": "Finnish Sami - PC",
    "NorwegianSami-PC": "Norwegian Sami - PC", "SwedishSami-PC": "Swedish Sami - PC",
    "DVORAK - QWERTY CMD": "Dvorak - QWERTY Command", "Arabic-North_Africa": "Arabic - North Africa",
    "Brazilian-ABNT2": "Brazilian - ABNT2", "TibetanOtaniUS": "Tibetan - Otani US",
}


def nice_name(name):
    """Deixa o nome parecido com o do macOS ("Turkish-QWERTY-PC" -> "Turkish - QWERTY - PC")."""
    name = NAME_FIX.get(name, name).replace("_", " ")
    name = re.sub(r"(?<=\w)-(?=\w)", " - ", name)
    return re.sub(r"\s+", " ", name).strip()


def write(dll, code, title):
    with open(os.path.join(OUT, dll + ".c"), "w", encoding="utf-8", newline="\n") as f:
        f.write(code)
    with open(os.path.join(OUT, dll + ".rc"), "w", encoding="utf-8", newline="\n") as f:
        f.write(RC % dict(text=title.encode("ascii", "replace").decode(), dll=dll))


if __name__ == "__main__":
    import json, sys
    os.makedirs(OUT, exist_ok=True)
    manifest = []
    for lay in LAYOUTS:
        spec = hand_spec(lay)
        write(lay["dll"], emit(spec, lay["text"]).replace("%(source)s", "Tabela própria do NerdKeys"), lay["text"])
        manifest.append(dict(dll=lay["dll"] + ".dll", klid=lay["klid"], text=lay["text"], group="nerdkeys"))
        for klid, text in lay.get("extra_klids", []):
            manifest.append(dict(dll=lay["dll"] + ".dll", klid=klid, text=text, group="nerdkeys"))

    osx = sys.argv[1] if len(sys.argv) > 1 else cldr_dir()
    counters = {}
    seen = set()
    files = sorted(f for f in os.listdir(osx) if f.endswith(".xml") and not f.startswith("_"))
    for idx, f in enumerate(files):
        locale = f.split("-t-k0-")[0]
        lang = LANGID.get(locale) or LANGID.get(locale.split("-")[0]) or 0x0409
        n = counters.get(lang, 0)
        counters[lang] = n + 1
        klid = "a1%02x%04x" % (n, lang)
        dll = "kbdnk%03x" % idx
        spec = cldr_spec(os.path.join(osx, f))
        title = nice_name(spec["name"]) + " - Mac"
        if title in seen:  # o mesmo layout aparece em mais de um idioma (ex.: Belgian)
            continue
        seen.add(title)
        write(dll, emit(spec, title).replace("%(source)s", "Dados: Unicode CLDR 43, keyboards/osx/" + f), title)
        manifest.append(dict(dll=dll + ".dll", klid=klid, text=title, group="mac", locale=locale))
    with open(os.path.join(HERE, "layouts.json"), "w", encoding="utf-8", newline="\n") as fh:
        json.dump(manifest, fh, ensure_ascii=False, indent=1)
    print(len(manifest), "layouts")
