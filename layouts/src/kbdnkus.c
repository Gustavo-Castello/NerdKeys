//---------------------------------------------------------------------------
// ABC - Mac
// Gerado por layouts/generate.py (NerdKeys). Não edite à mão.
// Tabela própria do NerdKeys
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
    {'1', 0, {0x0031, 0x0021, WCH_NONE, 0x00A1, 0x2044}},
    {'2', 0, {0x0032, 0x0040, WCH_NONE, 0x2122, 0x20AC}},
    {'3', 0, {0x0033, 0x0023, WCH_NONE, 0x00A3, 0x2039}},
    {'4', 0, {0x0034, 0x0024, WCH_NONE, 0x00A2, 0x203A}},
    {'5', 0, {0x0035, 0x0025, WCH_NONE, 0x221E, 0xFB01}},
    {'6', 0, {0x0036, 0x005E, WCH_NONE, 0x00A7, 0xFB02}},
    {'7', 0, {0x0037, 0x0026, WCH_NONE, 0x00B6, 0x2021}},
    {'8', 0, {0x0038, 0x002A, WCH_NONE, 0x2022, 0x00B0}},
    {'9', 0, {0x0039, 0x0028, WCH_NONE, 0x00AA, 0x00B7}},
    {'0', 0, {0x0030, 0x0029, WCH_NONE, 0x00BA, 0x201A}},
    {VK_OEM_MINUS, 0, {0x002D, 0x005F, WCH_NONE, 0x2013, 0x2014}},
    {VK_OEM_PLUS, 0, {0x003D, 0x002B, WCH_NONE, 0x2260, 0x00B1}},
    {'Q', CAPLOK, {0x0071, 0x0051, WCH_NONE, 0x0153, 0x0152}},
    {'W', CAPLOK, {0x0077, 0x0057, WCH_NONE, 0x2211, 0x201E}},
    {'E', CAPLOK, {0x0065, 0x0045, WCH_NONE, WCH_DEAD, 0x00B4}},
    {0xFF, 0, {WCH_NONE, WCH_NONE, WCH_NONE, 0x00B4, WCH_NONE}},
    {'R', CAPLOK, {0x0072, 0x0052, WCH_NONE, 0x00AE, 0x2030}},
    {'T', CAPLOK, {0x0074, 0x0054, WCH_NONE, 0x2020, 0x02C7}},
    {'Y', CAPLOK, {0x0079, 0x0059, WCH_NONE, 0x00A5, 0x00C1}},
    {'U', CAPLOK, {0x0075, 0x0055, WCH_NONE, WCH_DEAD, 0x00A8}},
    {0xFF, 0, {WCH_NONE, WCH_NONE, WCH_NONE, 0x00A8, WCH_NONE}},
    {'I', CAPLOK, {0x0069, 0x0049, WCH_NONE, WCH_DEAD, 0x02C6}},
    {0xFF, 0, {WCH_NONE, WCH_NONE, WCH_NONE, 0x02C6, WCH_NONE}},
    {'O', CAPLOK, {0x006F, 0x004F, WCH_NONE, 0x00F8, 0x00D8}},
    {'P', CAPLOK, {0x0070, 0x0050, WCH_NONE, 0x03C0, 0x220F}},
    {VK_OEM_4, 0, {0x005B, 0x007B, 0x001B, 0x201C, 0x201D}},
    {VK_OEM_6, 0, {0x005D, 0x007D, 0x001D, 0x2018, 0x2019}},
    {'A', CAPLOK, {0x0061, 0x0041, WCH_NONE, 0x00E5, 0x00C5}},
    {'S', CAPLOK, {0x0073, 0x0053, WCH_NONE, 0x00DF, 0x00CD}},
    {'D', CAPLOK, {0x0064, 0x0044, WCH_NONE, 0x2202, 0x00CE}},
    {'F', CAPLOK, {0x0066, 0x0046, WCH_NONE, 0x0192, 0x00CF}},
    {'G', CAPLOK, {0x0067, 0x0047, WCH_NONE, 0x00A9, 0x02DD}},
    {'H', CAPLOK, {0x0068, 0x0048, WCH_NONE, 0x02D9, 0x00D3}},
    {'J', CAPLOK, {0x006A, 0x004A, WCH_NONE, 0x2206, 0x00D4}},
    {'K', CAPLOK, {0x006B, 0x004B, WCH_NONE, 0x02DA, 0xF8FF}},
    {'L', CAPLOK, {0x006C, 0x004C, WCH_NONE, 0x00AC, 0x00D2}},
    {VK_OEM_1, 0, {0x003B, 0x003A, WCH_NONE, 0x2026, 0x00DA}},
    {VK_OEM_7, 0, {0x0027, 0x0022, WCH_NONE, 0x00E6, 0x00C6}},
    {VK_OEM_3, 0, {0x0060, 0x007E, WCH_NONE, WCH_DEAD, 0x0060}},
    {0xFF, 0, {WCH_NONE, WCH_NONE, WCH_NONE, 0x0060, WCH_NONE}},
    {VK_OEM_5, 0, {0x005C, 0x007C, 0x001C, 0x00AB, 0x00BB}},
    {'Z', CAPLOK, {0x007A, 0x005A, WCH_NONE, 0x03A9, 0x00B8}},
    {'X', CAPLOK, {0x0078, 0x0058, WCH_NONE, 0x2248, 0x02DB}},
    {'C', CAPLOK, {0x0063, 0x0043, WCH_NONE, 0x00E7, 0x00C7}},
    {'V', CAPLOK, {0x0076, 0x0056, WCH_NONE, 0x221A, 0x25CA}},
    {'B', CAPLOK, {0x0062, 0x0042, WCH_NONE, 0x222B, 0x0131}},
    {'N', CAPLOK, {0x006E, 0x004E, WCH_NONE, WCH_DEAD, 0x02DC}},
    {0xFF, 0, {WCH_NONE, WCH_NONE, WCH_NONE, 0x02DC, WCH_NONE}},
    {'M', CAPLOK, {0x006D, 0x004D, WCH_NONE, 0x00B5, 0x00C2}},
    {VK_OEM_COMMA, 0, {0x002C, 0x003C, WCH_NONE, 0x2264, 0x00AF}},
    {VK_OEM_PERIOD, 0, {0x002E, 0x003E, WCH_NONE, 0x2265, 0x02D8}},
    {VK_OEM_2, 0, {0x002F, 0x003F, WCH_NONE, 0x00F7, 0x00BF}},
    {VK_OEM_102, 0, {0x005C, 0x007C, 0x001C, 0x00AB, 0x00BB}},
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
    L"\x0060" L"Grave Accent",
    L"\x00A8" L"Diaeresis",
    L"\x00B4" L"Acute Accent",
    L"\x02C6" L"Modifier Letter Circumflex Accent",
    L"\x02DC" L"Small Tilde",
    NULL
};

static ALLOC_SECTION_LDATA DEADKEY aDeadKey[] = {
    DEADTRANS(0x0020, 0x0060, 0x0060, 0x0000),
    DEADTRANS(0x0041, 0x0060, 0x00C0, 0x0000),
    DEADTRANS(0x0045, 0x0060, 0x00C8, 0x0000),
    DEADTRANS(0x0049, 0x0060, 0x00CC, 0x0000),
    DEADTRANS(0x004E, 0x0060, 0x01F8, 0x0000),
    DEADTRANS(0x004F, 0x0060, 0x00D2, 0x0000),
    DEADTRANS(0x0055, 0x0060, 0x00D9, 0x0000),
    DEADTRANS(0x0057, 0x0060, 0x1E80, 0x0000),
    DEADTRANS(0x0059, 0x0060, 0x1EF2, 0x0000),
    DEADTRANS(0x0061, 0x0060, 0x00E0, 0x0000),
    DEADTRANS(0x0065, 0x0060, 0x00E8, 0x0000),
    DEADTRANS(0x0069, 0x0060, 0x00EC, 0x0000),
    DEADTRANS(0x006E, 0x0060, 0x01F9, 0x0000),
    DEADTRANS(0x006F, 0x0060, 0x00F2, 0x0000),
    DEADTRANS(0x0075, 0x0060, 0x00F9, 0x0000),
    DEADTRANS(0x0077, 0x0060, 0x1E81, 0x0000),
    DEADTRANS(0x0079, 0x0060, 0x1EF3, 0x0000),
    DEADTRANS(0x0020, 0x00A8, 0x00A8, 0x0000),
    DEADTRANS(0x0041, 0x00A8, 0x00C4, 0x0000),
    DEADTRANS(0x0045, 0x00A8, 0x00CB, 0x0000),
    DEADTRANS(0x0048, 0x00A8, 0x1E26, 0x0000),
    DEADTRANS(0x0049, 0x00A8, 0x00CF, 0x0000),
    DEADTRANS(0x004F, 0x00A8, 0x00D6, 0x0000),
    DEADTRANS(0x0055, 0x00A8, 0x00DC, 0x0000),
    DEADTRANS(0x0057, 0x00A8, 0x1E84, 0x0000),
    DEADTRANS(0x0059, 0x00A8, 0x0178, 0x0000),
    DEADTRANS(0x0061, 0x00A8, 0x00E4, 0x0000),
    DEADTRANS(0x0065, 0x00A8, 0x00EB, 0x0000),
    DEADTRANS(0x0068, 0x00A8, 0x1E27, 0x0000),
    DEADTRANS(0x0069, 0x00A8, 0x00EF, 0x0000),
    DEADTRANS(0x006F, 0x00A8, 0x00F6, 0x0000),
    DEADTRANS(0x0075, 0x00A8, 0x00FC, 0x0000),
    DEADTRANS(0x0077, 0x00A8, 0x1E85, 0x0000),
    DEADTRANS(0x0079, 0x00A8, 0x00FF, 0x0000),
    DEADTRANS(0x0020, 0x00B4, 0x00B4, 0x0000),
    DEADTRANS(0x0041, 0x00B4, 0x00C1, 0x0000),
    DEADTRANS(0x0043, 0x00B4, 0x0106, 0x0000),
    DEADTRANS(0x0045, 0x00B4, 0x00C9, 0x0000),
    DEADTRANS(0x0047, 0x00B4, 0x01F4, 0x0000),
    DEADTRANS(0x0049, 0x00B4, 0x00CD, 0x0000),
    DEADTRANS(0x004C, 0x00B4, 0x0139, 0x0000),
    DEADTRANS(0x004E, 0x00B4, 0x0143, 0x0000),
    DEADTRANS(0x004F, 0x00B4, 0x00D3, 0x0000),
    DEADTRANS(0x0052, 0x00B4, 0x0154, 0x0000),
    DEADTRANS(0x0053, 0x00B4, 0x015A, 0x0000),
    DEADTRANS(0x0055, 0x00B4, 0x00DA, 0x0000),
    DEADTRANS(0x0057, 0x00B4, 0x1E82, 0x0000),
    DEADTRANS(0x0059, 0x00B4, 0x00DD, 0x0000),
    DEADTRANS(0x005A, 0x00B4, 0x0179, 0x0000),
    DEADTRANS(0x0061, 0x00B4, 0x00E1, 0x0000),
    DEADTRANS(0x0063, 0x00B4, 0x0107, 0x0000),
    DEADTRANS(0x0065, 0x00B4, 0x00E9, 0x0000),
    DEADTRANS(0x0067, 0x00B4, 0x01F5, 0x0000),
    DEADTRANS(0x0069, 0x00B4, 0x00ED, 0x0000),
    DEADTRANS(0x006C, 0x00B4, 0x013A, 0x0000),
    DEADTRANS(0x006E, 0x00B4, 0x0144, 0x0000),
    DEADTRANS(0x006F, 0x00B4, 0x00F3, 0x0000),
    DEADTRANS(0x0072, 0x00B4, 0x0155, 0x0000),
    DEADTRANS(0x0073, 0x00B4, 0x015B, 0x0000),
    DEADTRANS(0x0075, 0x00B4, 0x00FA, 0x0000),
    DEADTRANS(0x0077, 0x00B4, 0x1E83, 0x0000),
    DEADTRANS(0x0079, 0x00B4, 0x00FD, 0x0000),
    DEADTRANS(0x007A, 0x00B4, 0x017A, 0x0000),
    DEADTRANS(0x0020, 0x02C6, 0x02C6, 0x0000),
    DEADTRANS(0x0041, 0x02C6, 0x00C2, 0x0000),
    DEADTRANS(0x0043, 0x02C6, 0x0108, 0x0000),
    DEADTRANS(0x0045, 0x02C6, 0x00CA, 0x0000),
    DEADTRANS(0x0047, 0x02C6, 0x011C, 0x0000),
    DEADTRANS(0x0048, 0x02C6, 0x0124, 0x0000),
    DEADTRANS(0x0049, 0x02C6, 0x00CE, 0x0000),
    DEADTRANS(0x004A, 0x02C6, 0x0134, 0x0000),
    DEADTRANS(0x004F, 0x02C6, 0x00D4, 0x0000),
    DEADTRANS(0x0053, 0x02C6, 0x015C, 0x0000),
    DEADTRANS(0x0055, 0x02C6, 0x00DB, 0x0000),
    DEADTRANS(0x0057, 0x02C6, 0x0174, 0x0000),
    DEADTRANS(0x0059, 0x02C6, 0x0176, 0x0000),
    DEADTRANS(0x005A, 0x02C6, 0x1E90, 0x0000),
    DEADTRANS(0x0061, 0x02C6, 0x00E2, 0x0000),
    DEADTRANS(0x0063, 0x02C6, 0x0109, 0x0000),
    DEADTRANS(0x0065, 0x02C6, 0x00EA, 0x0000),
    DEADTRANS(0x0067, 0x02C6, 0x011D, 0x0000),
    DEADTRANS(0x0068, 0x02C6, 0x0125, 0x0000),
    DEADTRANS(0x0069, 0x02C6, 0x00EE, 0x0000),
    DEADTRANS(0x006A, 0x02C6, 0x0135, 0x0000),
    DEADTRANS(0x006F, 0x02C6, 0x00F4, 0x0000),
    DEADTRANS(0x0073, 0x02C6, 0x015D, 0x0000),
    DEADTRANS(0x0075, 0x02C6, 0x00FB, 0x0000),
    DEADTRANS(0x0077, 0x02C6, 0x0175, 0x0000),
    DEADTRANS(0x0079, 0x02C6, 0x0177, 0x0000),
    DEADTRANS(0x007A, 0x02C6, 0x1E91, 0x0000),
    DEADTRANS(0x0020, 0x02DC, 0x02DC, 0x0000),
    DEADTRANS(0x0041, 0x02DC, 0x00C3, 0x0000),
    DEADTRANS(0x0045, 0x02DC, 0x1EBC, 0x0000),
    DEADTRANS(0x0049, 0x02DC, 0x0128, 0x0000),
    DEADTRANS(0x004E, 0x02DC, 0x00D1, 0x0000),
    DEADTRANS(0x004F, 0x02DC, 0x00D5, 0x0000),
    DEADTRANS(0x0055, 0x02DC, 0x0168, 0x0000),
    DEADTRANS(0x0059, 0x02DC, 0x1EF8, 0x0000),
    DEADTRANS(0x0061, 0x02DC, 0x00E3, 0x0000),
    DEADTRANS(0x0065, 0x02DC, 0x1EBD, 0x0000),
    DEADTRANS(0x0069, 0x02DC, 0x0129, 0x0000),
    DEADTRANS(0x006E, 0x02DC, 0x00F1, 0x0000),
    DEADTRANS(0x006F, 0x02DC, 0x00F5, 0x0000),
    DEADTRANS(0x0075, 0x02DC, 0x0169, 0x0000),
    DEADTRANS(0x0079, 0x02DC, 0x1EF9, 0x0000),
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
