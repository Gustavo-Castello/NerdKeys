//---------------------------------------------------------------------------
// Tibetan - Otani US - Mac
// Gerado por layouts/generate.py (NerdKeys). Não edite à mão.
// Dados: Unicode CLDR 43, keyboards/osx/bo-t-k0-osx.xml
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
    T50 | KBDNUMPAD | KBDSPECIAL, T51 | KBDNUMPAD | KBDSPECIAL, T52 | KBDNUMPAD | KBDSPECIAL, T53 | KBDNUMPAD | KBDSPECIAL, T54, T55, T56, T57,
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
    {'1', 0, {0x0F21, WCH_NONE, WCH_NONE, WCH_NONE, 0x0F2A}},
    {'2', 0, {0x0F22, WCH_NONE, WCH_NONE, WCH_NONE, 0x0F2B}},
    {'3', 0, {0x0F23, 0x0F85, WCH_NONE, WCH_NONE, 0x0F2C}},
    {'4', 0, {0x0F24, WCH_NONE, WCH_NONE, WCH_NONE, 0x0F2D}},
    {'5', 0, {0x0F25, WCH_NONE, WCH_NONE, WCH_NONE, 0x0F2E}},
    {'6', 0, {0x0F26, WCH_NONE, WCH_NONE, WCH_NONE, 0x0F2F}},
    {'7', 0, {0x0F27, 0x0F38, WCH_NONE, WCH_NONE, 0x0F30}},
    {'8', 0, {0x0F28, 0x0F7F, WCH_NONE, 0x0F14, 0x0F31}},
    {'9', 0, {0x0F29, 0x0F34, WCH_NONE, WCH_NONE, 0x0F32}},
    {'0', 0, {0x0F20, WCH_NONE, WCH_NONE, WCH_NONE, 0x0F33}},
    {VK_OEM_MINUS, 0, {0x0F37, 0x0F35, WCH_NONE, 0x0F35, WCH_NONE}},
    {VK_OEM_PLUS, 0, {0x0F04, 0x0F05, WCH_NONE, WCH_NONE, 0x0F08}},
    {'Q', 0, {0x0F68, WCH_NONE, WCH_NONE, 0x0F85, WCH_NONE}},
    {'W', 0, {0x0F5D, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'E', 0, {0x0F7A, WCH_NONE, WCH_NONE, 0x0F7B, WCH_NONE}},
    {'R', 0, {0x0F62, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'T', 0, {WCH_DEAD, 0x0F50, WCH_NONE, 0x0F4A, 0x0F4B}},
    {0xFF, 0, {0x0F4F, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'Y', 0, {0x0F61, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'U', 0, {0x0F74, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'I', 0, {0x0F72, WCH_NONE, WCH_NONE, 0x0F80, WCH_NONE}},
    {'O', 0, {0x0F7C, WCH_NONE, WCH_NONE, 0x0F7D, WCH_NONE}},
    {'P', 0, {WCH_DEAD, 0x0F55, WCH_NONE, WCH_NONE, WCH_NONE}},
    {0xFF, 0, {0x0F54, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {VK_OEM_4, 0, {0x0F3C, WCH_NONE, 0x001B, 0x0F3A, 0x0F3F}},
    {VK_OEM_6, 0, {0x0F3D, WCH_NONE, 0x001D, 0x0F3B, 0x0F3E}},
    {'A', 0, {0x0F60, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'S', 0, {WCH_DEAD, 0x0F64, WCH_NONE, WCH_NONE, 0x0F65}},
    {0xFF, 0, {0x0F66, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'D', 0, {0x0F51, WCH_NONE, WCH_NONE, 0x0F4C, WCH_NONE}},
    {'F', 0, {WCH_DEAD, 0x0F84, WCH_NONE, WCH_NONE, WCH_NONE}},
    {0xFF, 0, {0x0F84, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'G', 0, {0x0F42, 0x0F43, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'H', 0, {0x0F67, WCH_NONE, WCH_NONE, 0x0F7F, WCH_NONE}},
    {'J', 0, {0x0F47, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'K', 0, {WCH_DEAD, 0x0F41, WCH_NONE, WCH_NONE, 0x0F69}},
    {0xFF, 0, {0x0F40, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'L', 0, {0x0F63, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {VK_OEM_1, 0, {WCH_DEAD, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {0xFF, 0, {0x0F84, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {VK_OEM_7, 0, {0x0020, WCH_NONE, WCH_NONE, 0x00A0, WCH_NONE}},
    {VK_OEM_3, 0, {0x0F88, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {VK_OEM_5, 0, {0x0FBE, 0x0F11, 0x001C, 0x0F39, WCH_NONE}},
    {'Z', 0, {WCH_DEAD, 0x0F5E, WCH_NONE, WCH_NONE, WCH_NONE}},
    {0xFF, 0, {0x0F5F, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'X', 0, {0x0F5B, 0x0F5C, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'C', 0, {WCH_DEAD, 0x0F46, WCH_NONE, WCH_NONE, WCH_NONE}},
    {0xFF, 0, {0x0F45, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'V', 0, {WCH_DEAD, 0x0F5A, WCH_NONE, WCH_NONE, WCH_NONE}},
    {0xFF, 0, {0x0F59, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'B', 0, {0x0F56, 0x0F57, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'N', 0, {WCH_DEAD, WCH_NONE, WCH_NONE, 0x0F4E, WCH_NONE}},
    {0xFF, 0, {0x0F53, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {'M', 0, {0x0F58, WCH_NONE, WCH_NONE, 0x0F7E, 0x0F83}},
    {VK_OEM_COMMA, 0, {0x0F44, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {VK_OEM_PERIOD, 0, {0x0F49, WCH_NONE, WCH_NONE, WCH_NONE, WCH_NONE}},
    {VK_OEM_2, 0, {0x0F0D, 0x0F0F, WCH_NONE, WCH_NONE, 0x0F10}},
    { VK_SPACE, 0, { 0x0F0B, 0x0020, ' ', 0x0F0C, 0x00A0 } },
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
    L"\x0F40" L"Tibetan Letter Ka",
    L"\x0F45" L"Tibetan Letter Ca",
    L"\x0F4F" L"Tibetan Letter Ta",
    L"\x0F53" L"Tibetan Letter Na",
    L"\x0F54" L"Tibetan Letter Pa",
    L"\x0F59" L"Tibetan Letter Tsa",
    L"\x0F5F" L"Tibetan Letter Za",
    L"\x0F66" L"Tibetan Letter Sa",
    L"\x0F84" L"Tibetan Mark Halanta",
    NULL
};

static ALLOC_SECTION_LDATA DEADKEY aDeadKey[] = {
    DEADTRANS(0x0F21, 0x0F40, 0x0F40, 0x0000),
    DEADTRANS(0x0F22, 0x0F40, 0x0F40, 0x0000),
    DEADTRANS(0x0F23, 0x0F40, 0x0F40, 0x0000),
    DEADTRANS(0x0F67, 0x0F40, 0x0F41, 0x0000),
    DEADTRANS(0x0F88, 0x0F40, 0x0F40, 0x0000),
    DEADTRANS(0x0F67, 0x0F45, 0x0F46, 0x0000),
    DEADTRANS(0x0F67, 0x0F4F, 0x0F50, 0x0000),
    DEADTRANS(0x0F42, 0x0F53, 0x0F44, 0x0000),
    DEADTRANS(0x0F60, 0x0F53, 0x0F53, 0x0000),
    DEADTRANS(0x0F61, 0x0F53, 0x0F49, 0x0000),
    DEADTRANS(0x0F67, 0x0F54, 0x0F55, 0x0000),
    DEADTRANS(0x0F67, 0x0F59, 0x0F5A, 0x0000),
    DEADTRANS(0x0F60, 0x0F5F, 0x0F5F, 0x0000),
    DEADTRANS(0x0F67, 0x0F5F, 0x0F5E, 0x0000),
    DEADTRANS(0x0F67, 0x0F66, 0x0F64, 0x0000),
    DEADTRANS(0x0F41, 0x0F84, 0x0F91, 0x0000),
    DEADTRANS(0x0F42, 0x0F84, 0x0F92, 0x0000),
    DEADTRANS(0x0F44, 0x0F84, 0x0F94, 0x0000),
    DEADTRANS(0x0F46, 0x0F84, 0x0F96, 0x0000),
    DEADTRANS(0x0F47, 0x0F84, 0x0F97, 0x0000),
    DEADTRANS(0x0F49, 0x0F84, 0x0F99, 0x0000),
    DEADTRANS(0x0F4B, 0x0F84, 0x0F9B, 0x0000),
    DEADTRANS(0x0F4C, 0x0F84, 0x0F9C, 0x0000),
    DEADTRANS(0x0F4E, 0x0F84, 0x0F9E, 0x0000),
    DEADTRANS(0x0F50, 0x0F84, 0x0FA0, 0x0000),
    DEADTRANS(0x0F51, 0x0F84, 0x0FA1, 0x0000),
    DEADTRANS(0x0F55, 0x0F84, 0x0FA5, 0x0000),
    DEADTRANS(0x0F56, 0x0F84, 0x0FA6, 0x0000),
    DEADTRANS(0x0F58, 0x0F84, 0x0FA8, 0x0000),
    DEADTRANS(0x0F5A, 0x0F84, 0x0FAA, 0x0000),
    DEADTRANS(0x0F5B, 0x0F84, 0x0FAB, 0x0000),
    DEADTRANS(0x0F5D, 0x0F84, 0x0FAD, 0x0000),
    DEADTRANS(0x0F5E, 0x0F84, 0x0FAE, 0x0000),
    DEADTRANS(0x0F60, 0x0F84, 0x0F71, 0x0000),
    DEADTRANS(0x0F61, 0x0F84, 0x0FB1, 0x0000),
    DEADTRANS(0x0F62, 0x0F84, 0x0FB2, 0x0000),
    DEADTRANS(0x0F63, 0x0F84, 0x0FB3, 0x0000),
    DEADTRANS(0x0F64, 0x0F84, 0x0FB4, 0x0000),
    DEADTRANS(0x0F65, 0x0F84, 0x0FB5, 0x0000),
    DEADTRANS(0x0F67, 0x0F84, 0x0FB7, 0x0000),
    DEADTRANS(0x0F68, 0x0F84, 0x0FB8, 0x0000),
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
