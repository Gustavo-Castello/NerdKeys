//---------------------------------------------------------------------------
// Greek - Mac
// Gerado por layouts/generate.py (NerdKeys). Não edite à mão.
// Dados: Unicode CLDR 43, keyboards/osx/el-t-k0-osx.xml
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
    T00, T01, '1', '2', '3', '4', '5', '6',
    '7', '8', '9', '0', VK_OEM_MINUS, VK_OEM_PLUS, T0E, T0F,
    'Q', 'W', 'E', 'R', 'T', 'Y', 'U', 'I',
    'O', 'P', VK_OEM_4, VK_OEM_6, T1C, T1D, 'A', 'S',
    'D', 'F', 'G', 'H', 'J', 'K', 'L', VK_OEM_1,
    VK_OEM_7, VK_OEM_3, T2A, VK_OEM_5, 'Z', 'X', 'C', 'V',
    'B', 'N', 'M', VK_OEM_COMMA, VK_OEM_PERIOD, VK_OEM_2, T36 | KBDEXT, T37 | KBDMULTIVK,
    T38, T39, T3A, T3B, T3C, T3D, T3E, T3F,
    T40, T41, T42, T43, T44, T45 | KBDEXT | KBDMULTIVK, T46 | KBDMULTIVK, T47 | KBDNUMPAD | KBDSPECIAL,
    T48 | KBDNUMPAD | KBDSPECIAL, T49 | KBDNUMPAD | KBDSPECIAL, T4A, T4B | KBDNUMPAD | KBDSPECIAL, T4C | KBDNUMPAD | KBDSPECIAL, T4D | KBDNUMPAD | KBDSPECIAL, T4E, T4F | KBDNUMPAD | KBDSPECIAL,
    T50 | KBDNUMPAD | KBDSPECIAL, T51 | KBDNUMPAD | KBDSPECIAL, T52 | KBDNUMPAD | KBDSPECIAL, T53 | KBDNUMPAD | KBDSPECIAL, T54, T55, VK_OEM_102, T57,
    T58, T59, T5A, T5B, T5C, T5D, T5E, T5F,
    T60, T61, T62, T63, T64, T65, T66, T67,
    T68, T69, T6A, T6B, T6C, T6D, T6E, T6F,
    T70, T71, T72, T73, T74, T75, T76, T77,
    T78, T79, T7A, T7B, T7C, T7D, T7E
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
    {'1', 0, {0x0031, 0x0021, WCH_NONE, 0x00B9, 0x03AD}},
    {'2', 0, {0x0032, 0x0040, WCH_NONE, 0x00B2, 0x03AF}},
    {'3', 0, {0x0033, 0x0023, WCH_NONE, 0x00B3, 0x03AE}},
    {'4', 0, {0x0034, 0x0024, WCH_NONE, 0x00A3, 0x03CC}},
    {'5', 0, {0x0035, 0x0025, WCH_NONE, 0x00A7, 0x038F}},
    {'6', 0, {0x0036, 0x005E, WCH_NONE, 0x00B6, 0x005E}},
    {'7', 0, {0x0037, 0x0026, WCH_NONE, 0x00B0, WCH_NONE}},
    {'8', 0, {0x0038, 0x002A, WCH_NONE, 0x2022, 0x03A1}},
    {'9', 0, {0x0039, 0x0028, WCH_NONE, 0x201C, 0x039A}},
    {'0', 0, {0x0030, 0x0029, WCH_NONE, 0x00B0, 0x03CD}},
    {VK_OEM_MINUS, 0, {0x002D, 0x005F, WCH_NONE, 0x00B1, 0x005F}},
    {VK_OEM_PLUS, 0, {0x003D, 0x002B, WCH_NONE, 0x00BD, 0x002B}},
    {'Q', 0, {0x003B, 0x003A, WCH_NONE, 0x00B7, 0x2015}},
    {'W', 0, {0x03C2, WCH_DEAD, WCH_NONE, 0x2015, 0x0392}},
    {0xFF, 0, {WCH_NONE, 0x0385, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'E', CAPLOK, {0x03B5, 0x0395, WCH_NONE, 0x20AC, 0x0388}},
    {'R', CAPLOK, {0x03C1, 0x03A1, WCH_NONE, 0x00AE, 0x0394}},
    {'T', CAPLOK, {0x03C4, 0x03A4, WCH_NONE, 0x2122, WCH_NONE}},
    {'Y', CAPLOK, {0x03C5, 0x03A5, WCH_NONE, 0x00A5, WCH_NONE}},
    {'U', CAPLOK, {0x03B8, 0x0398, WCH_NONE, 0x00AD, 0x039E}},
    {'I', CAPLOK, {0x03B9, 0x0399, WCH_NONE, 0x2020, 0x039D}},
    {'O', CAPLOK, {0x03BF, 0x039F, WCH_NONE, 0x0153, 0x03A4}},
    {'P', CAPLOK, {0x03C0, 0x03A0, WCH_NONE, 0x2248, WCH_NONE}},
    {VK_OEM_4, 0, {0x005B, 0x007B, 0x001B, 0x00AB, 0x007B}},
    {VK_OEM_6, 0, {0x005D, 0x007D, 0x001D, 0x00BB, 0x007D}},
    {'A', CAPLOK, {0x03B1, 0x0391, WCH_NONE, 0x2026, 0x03AC}},
    {'S', CAPLOK, {0x03C3, 0x03A3, WCH_NONE, 0x00DF, 0x03C1}},
    {'D', CAPLOK, {0x03B4, 0x0394, WCH_NONE, 0x00F7, WCH_NONE}},
    {'F', CAPLOK, {0x03C6, 0x03A6, WCH_NONE, 0x2260, 0x03A0}},
    {'G', CAPLOK, {0x03B3, 0x0393, WCH_NONE, 0x00A9, 0x03AA}},
    {'H', CAPLOK, {0x03B7, 0x0397, WCH_NONE, 0x00BD, 0x2260}},
    {'J', CAPLOK, {0x03BE, 0x039E, WCH_NONE, 0x2264, 0x00A7}},
    {'K', CAPLOK, {0x03BA, 0x039A, WCH_NONE, 0x2265, 0x00B0}},
    {'L', CAPLOK, {0x03BB, 0x039B, WCH_NONE, 0x00AC, 0x00B7}},
    {VK_OEM_1, 0, {WCH_DEAD, WCH_DEAD, WCH_NONE, WCH_DEAD, 0x003A}},
    {0xFF, 0, {0x0384, 0x00A8, WCH_NONE, 0x0385, WCH_NONE}},
    {VK_OEM_7, 0, {0x0027, 0x0022, WCH_NONE, 0x0027, 0x0022}},
    {VK_OEM_3, 0, {0x0060, 0x007E, WCH_NONE, 0x0060, 0x039C}},
    {VK_OEM_5, 0, {0x005C, 0x007C, 0x001C, 0x00A6, 0x0396}},
    {'Z', CAPLOK, {0x03B6, 0x0396, WCH_NONE, 0x00A7, WCH_NONE}},
    {'X', CAPLOK, {0x03C7, 0x03A7, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'C', CAPLOK, {0x03C8, 0x03A8, WCH_NONE, 0x00E7, 0x03A7}},
    {'V', CAPLOK, {0x03C9, 0x03A9, WCH_NONE, 0x00B1, 0x0386}},
    {'B', CAPLOK, {0x03B2, 0x0392, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'N', CAPLOK, {0x03BD, 0x039D, WCH_NONE, 0x2018, 0x038C}},
    {'M', CAPLOK, {0x03BC, 0x039C, WCH_NONE, 0x2019, 0x038E}},
    {VK_OEM_COMMA, 0, {0x002C, 0x003C, WCH_NONE, 0x00AB, WCH_NONE}},
    {VK_OEM_PERIOD, 0, {0x002E, 0x003E, WCH_NONE, 0x00BB, 0x03CE}},
    {VK_OEM_2, 0, {0x002F, 0x003F, WCH_NONE, 0x002F, 0x003F}},
    {VK_OEM_102, 0, {0x00A7, 0x00B1, 0x001C, WCH_NONE, WCH_NONE}},
    { VK_SPACE, 0, { 0x0020, 0x0020, ' ', 0x00A0, 0x00A0 } },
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
    L"\x00A8" L"Diaeresis",
    L"\x0384" L"Greek Tonos",
    L"\x0385" L"Greek Dialytika Tonos",
    NULL
};

static ALLOC_SECTION_LDATA DEADKEY aDeadKey[] = {
    DEADTRANS(0x0020, 0x00A8, 0x00A8, 0x0000),
    DEADTRANS(0x00A0, 0x00A8, 0x00A8, 0x0000),
    DEADTRANS(0x0399, 0x00A8, 0x03AA, 0x0000),
    DEADTRANS(0x03A5, 0x00A8, 0x03AB, 0x0000),
    DEADTRANS(0x03B9, 0x00A8, 0x03CA, 0x0000),
    DEADTRANS(0x03C5, 0x00A8, 0x03CB, 0x0000),
    DEADTRANS(0x0020, 0x0384, 0x0384, 0x0000),
    DEADTRANS(0x00A0, 0x0384, 0x0384, 0x0000),
    DEADTRANS(0x0391, 0x0384, 0x0386, 0x0000),
    DEADTRANS(0x0395, 0x0384, 0x0388, 0x0000),
    DEADTRANS(0x0397, 0x0384, 0x0389, 0x0000),
    DEADTRANS(0x0399, 0x0384, 0x038A, 0x0000),
    DEADTRANS(0x039F, 0x0384, 0x038C, 0x0000),
    DEADTRANS(0x03A5, 0x0384, 0x038E, 0x0000),
    DEADTRANS(0x03A9, 0x0384, 0x038F, 0x0000),
    DEADTRANS(0x03B1, 0x0384, 0x03AC, 0x0000),
    DEADTRANS(0x03B5, 0x0384, 0x03AD, 0x0000),
    DEADTRANS(0x03B7, 0x0384, 0x03AE, 0x0000),
    DEADTRANS(0x03B9, 0x0384, 0x03AF, 0x0000),
    DEADTRANS(0x03BF, 0x0384, 0x03CC, 0x0000),
    DEADTRANS(0x03C5, 0x0384, 0x03CD, 0x0000),
    DEADTRANS(0x03C9, 0x0384, 0x03CE, 0x0000),
    DEADTRANS(0x0020, 0x0385, 0x0385, 0x0000),
    DEADTRANS(0x00A0, 0x0385, 0x0385, 0x0000),
    DEADTRANS(0x03B9, 0x0385, 0x0390, 0x0000),
    DEADTRANS(0x03C5, 0x0385, 0x03B0, 0x0000),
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
