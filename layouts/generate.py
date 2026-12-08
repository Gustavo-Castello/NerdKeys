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

LAYOUTS = [
    # dll, texto, função das teclas, ç com agudo (português)
    dict(dll="kbdnkus", text="ABC - Mac (NerdKeys)", keys=us_abc, cedilla=False),
    dict(dll="kbdnkin", text="International - Mac (NerdKeys)", keys=us_international, cedilla=True),
]

# Ctrl + [ ] \ dão os caracteres de controle de sempre (Ctrl+[ = Esc nos terminais).
CTRL = {"VK_OEM_4": "0x001B", "VK_OEM_6": "0x001D", "VK_OEM_5": "0x001C", "VK_OEM_102": "0x001C"}

def compose(accent, base, cedilla):
    comb, _ = ACCENTS[accent]
    if cedilla and comb == "́" and base in "cC":
        return "ç" if base == "c" else "Ç"
    out = unicodedata.normalize("NFC", base + comb)
    return out if len(out) == 1 else None

def wch(c):
    if c == "":
        return "WCH_NONE"
    return "0x%04X" % ord(c)

def gen(layout):
    keys = layout["keys"]()
    dead_used = []
    rows = []
    for vk, cols in keys.items():
        caplok = "CAPLOK" if len(vk) == 3 and vk[1].isalpha() else "0"
        # Letras: Shift+Option também segue o Caps Lock como no Mac? Não: só a camada normal.
        out, deads = [], []
        for c in cols:
            if c.startswith("dead:"):
                a = c[5:]
                out.append("WCH_DEAD")
                deads.append(wch(a))
                if a not in dead_used:
                    dead_used.append(a)
            else:
                out.append(wch(c))
                deads.append("WCH_NONE")
        # colunas: normal, shift, ctrl, altgr, shift+altgr
        cols5 = [out[0], out[1], CTRL.get(vk, "WCH_NONE"), out[2], out[3]]
        dead5 = [deads[0], deads[1], "WCH_NONE", deads[2], deads[3]]
        rows.append("    {%s, %s, {%s}}," % (vk, caplok, ", ".join(cols5)))
        if any(d != "WCH_NONE" for d in dead5):
            rows.append("    {0xFF, 0, {%s}}," % ", ".join(dead5))
    # composições
    trans = []
    letters = "aeiouyAEIOUYnNcCsSzZgGhHjJwWlLrR"
    for a in dead_used:
        for b in letters:
            r = compose(a, b, layout["cedilla"])
            if r:
                trans.append("    DEADTRANS(0x%04X, 0x%04X, 0x%04X, 0x0000)," % (ord(b), ord(a), ord(r)))
        trans.append("    DEADTRANS(0x0020, 0x%04X, 0x%04X, 0x0000)," % (ord(a), ord(ACCENTS[a][1])))
    dead_names = "\n".join('    L"\\x%04X" L"%s",' % (ord(a), unicodedata.name(a, "ACCENT").title())
                           for a in dead_used)
    return TEMPLATE % dict(
        text=layout["text"], dll=layout["dll"],
        wchars5="\n".join(rows), deadtrans="\n".join(trans), deadnames=dead_names)

TEMPLATE = r'''//---------------------------------------------------------------------------
// %(text)s
// Gerado por layouts/generate.py (NerdKeys). Não edite à mão.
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
    T00, T01, T02, T03, T04, T05, T06, T07, T08, T09, T0A, T0B, T0C, T0D, T0E, T0F,
    T10, T11, T12, T13, T14, T15, T16, T17, T18, T19, T1A, T1B, T1C, T1D, T1E, T1F,
    T20, T21, T22, T23, T24, T25, T26, T27, T28, T29, T2A, T2B, T2C, T2D, T2E, T2F,
    T30, T31, T32, T33, T34, T35,
    T36 | KBDEXT,
    T37 | KBDMULTIVK,
    T38, T39, T3A, T3B, T3C, T3D, T3E, T3F, T40, T41, T42, T43, T44,
    T45 | KBDEXT | KBDMULTIVK,
    T46 | KBDMULTIVK,
    T47 | KBDNUMPAD | KBDSPECIAL, T48 | KBDNUMPAD | KBDSPECIAL, T49 | KBDNUMPAD | KBDSPECIAL,
    T4A,
    T4B | KBDNUMPAD | KBDSPECIAL, T4C | KBDNUMPAD | KBDSPECIAL, T4D | KBDNUMPAD | KBDSPECIAL,
    T4E,
    T4F | KBDNUMPAD | KBDSPECIAL, T50 | KBDNUMPAD | KBDSPECIAL, T51 | KBDNUMPAD | KBDSPECIAL,
    T52 | KBDNUMPAD | KBDSPECIAL, T53 | KBDNUMPAD | KBDSPECIAL,
    T54, T55, T56, T57, T58, T59, T5A, T5B, T5C, T5D, T5E, T5F,
    T60, T61, T62, T63, T64, T65, T66, T67, T68, T69, T6A, T6B, T6C, T6D, T6E, T6F,
    T70, T71, T72, T73, T74, T75, T76, T77, T78, T79, T7A, T7B, T7C, T7D, T7E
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
    { VK_SPACE, 0, { ' ', ' ', ' ', 0x00A0, 0x00A0 } },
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
    0, 0, NULL,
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

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for lay in LAYOUTS:
        with open(os.path.join(OUT, lay["dll"] + ".c"), "w", encoding="utf-8", newline="\n") as f:
            f.write(gen(lay))
        with open(os.path.join(OUT, lay["dll"] + ".rc"), "w", encoding="ascii", newline="\n") as f:
            f.write(RC % lay)
        print("ok", lay["dll"])
