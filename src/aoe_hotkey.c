// AoE Hotkey Mod — proxy cho dsound.dll (Age of Empires: Rise of Rome HD)
// Nguyên tắc: KHÔNG cheat, KHÔNG ăn gian — chỉ tùy chỉnh phím tắt và cải tiến trải nghiệm (QoL).
// Tính năng:
//   1. Tùy chỉnh toàn bộ phím Xin quân, Xây nhà, Nâng cấp (theo lưới QWERTY / ASDFG) và Profile QWERTY.
//   2. Quy tắc riêng Nhà Phù thủy (Temple): phím Q dành cho Xin Phù thủy (Priest).
//   3. Tìm dân/quân đứng chơi ('.' dân rảnh, 'Shift+.' chọn toàn bộ dân rảnh, ',' quân rảnh).
//   4. Cắm cờ tập kết (Rally Point) kiểu AoE2 cho Nhà chính & Nhà quân, hiện cờ dò đường.
//   5. Sửa lỗi mất click chuột phải khi click nhanh hoặc vừa rê chuột vừa click.
// Cấu hình: <thư mục game>\aoe_hotkey.ini (tự nạp lại sau ~1.5s khi lưu) · Log: aoe_hotkey.log

#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <wchar.h>

/* ====================================================================== */
/*  1. Chuyển tiếp DirectSound (Proxy dsound.dll)                          */
/* ====================================================================== */
static wchar_t g_dllDir[MAX_PATH], g_gameDir[MAX_PATH];
static HMODULE g_real;
void *g_fn[12];
static const char *g_names[12] = {
    "DirectSoundCreate", "DirectSoundEnumerateA", "DirectSoundEnumerateW", "DllCanUnloadNow",
    "DllGetClassObject", "DirectSoundCaptureCreate", "DirectSoundCaptureEnumerateA",
    "DirectSoundCaptureEnumerateW", "GetDeviceID", "DirectSoundFullDuplexCreate",
    "DirectSoundCreate8", "DirectSoundCaptureCreate8"};

void resolve_all(void)
{
    if (!g_real) {
        wchar_t p[MAX_PATH];
        swprintf(p, MAX_PATH, L"%ls\\dsound_o.dll", g_dllDir);
        g_real = LoadLibraryW(p);
        if (!g_real) {
            UINT n = GetSystemDirectoryW(p, MAX_PATH - 16);
            if (n > 0 && n < MAX_PATH - 16) {
                wcscpy(p + n, L"\\dsound.dll");
                g_real = LoadLibraryW(p);
            }
        }
    }
    for (int i = 0; i < 12; i++)
        if (!g_fn[i] && g_real) g_fn[i] = (void *)GetProcAddress(g_real, g_names[i]);
}

#define STUB(name, i)                                                        \
    __attribute__((naked)) void name(void)                                   \
    {                                                                        \
        __asm__ volatile("cmpl $0, %0\n\t"                                   \
                         "jne 1f\n\t"                                        \
                         "pushal\n\t"                                        \
                         "movl %1, %%eax\n\t"                                \
                         "call *%%eax\n\t"                                   \
                         "popal\n"                                           \
                         "1:\n\t"                                            \
                         "jmp *%0\n" ::"m"(g_fn[i]), "i"(resolve_all));      \
    }
STUB(DirectSoundCreate, 0)
STUB(DirectSoundEnumerateA, 1)
STUB(DirectSoundEnumerateW, 2)
STUB(DllCanUnloadNow, 3)
STUB(DllGetClassObject, 4)
STUB(DirectSoundCaptureCreate, 5)
STUB(DirectSoundCaptureEnumerateA, 6)
STUB(DirectSoundCaptureEnumerateW, 7)
STUB(GetDeviceID, 8)
STUB(DirectSoundFullDuplexCreate, 9)
STUB(DirectSoundCreate8, 10)
STUB(DirectSoundCaptureCreate8, 11)

/* ====================================================================== */
/*  2. Log & Tiện ích đọc/vá bộ nhớ an toàn                                */
/* ====================================================================== */
static void logf_(const char *fmt, ...)
{
    wchar_t p[MAX_PATH];
    swprintf(p, MAX_PATH, L"%ls\\aoe_hotkey.log", g_gameDir);
    FILE *f = _wfopen(p, L"a");
    if (!f) return;
    SYSTEMTIME t;
    GetLocalTime(&t);
    fprintf(f, "%02d:%02d:%02d ", t.wHour, t.wMinute, t.wSecond);
    va_list a;
    va_start(a, fmt);
    vfprintf(f, fmt, a);
    va_end(a);
    fputc('\n', f);
    fclose(f);
}

static int rd(uintptr_t addr, void *out, size_t n)
{
    SIZE_T got = 0;
    if (addr < 0x10000) return 0;
    return ReadProcessMemory(GetCurrentProcess(), (void *)addr, out, n, &got) && got == n;
}

static uint32_t rd32(uintptr_t a, int *ok)
{
    uint32_t v = 0;
    if (!rd(a, &v, 4)) *ok = 0;
    return v;
}

static void patch_ptr(void **slot, void *fn)
{
    DWORD old;
    if (VirtualProtect(slot, sizeof(void *), PAGE_EXECUTE_READWRITE, &old)) {
        *slot = fn;
        VirtualProtect(slot, sizeof(void *), old, &old);
    }
}

/* ====================================================================== */
/*  3. Cấu hình động (aoe_hotkey.ini)                                      */
/* ====================================================================== */
#define MAX_OVERRIDES 128

typedef struct { int id; char key; } KeyMap;

static int g_customHotkeys = 1;
static int g_gridMode = 0;          // 1 = Profile QWERTY (gán phím theo vị trí ô trên màn hình)
static int g_upgGridEnabled = 1;    // 1 = Nâng cấp dùng lưới upg_row1 / upg_row2
static int g_idleHotkeys = 1;
static int g_rallyPoints = 1;
static int g_fixRClick = 1;
static int g_flagDurationMs = 2000;

static char g_upgRow1[7] = "QWERTY"; // Hàng 1 (slot 0..5)
static char g_upgRow2[7] = "ASDFGH"; // Hàng 2 (slot 6..11)
static char g_templePriestKey = 'Q'; // Nhà Phù thủy (Temple): Q = Xin Phù thủy

static KeyMap g_unitMap[MAX_OVERRIDES];
static int g_nUnitMap;
static KeyMap g_bldgMap[MAX_OVERRIDES];
static int g_nBldgMap;
static KeyMap g_strMap[MAX_OVERRIDES];
static int g_nStrMap;

static ULONGLONG g_cfgStamp;
static DWORD g_lastCfgCheck;

static char parse_hotkey_char(const char *v, char def)
{
    while (*v == ' ' || *v == '\t') v++;
    char c = v[0];
    if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
    if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) return c;
    return def;
}

static void parse_row_keys(const char *v, char out[7])
{
    while (*v == ' ' || *v == '\t') v++;
    for (int i = 0; i < 6 && v[i]; i++) {
        char c = v[i];
        if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
        if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) out[i] = c;
    }
    out[6] = 0;
}

static void map_set(KeyMap *arr, int *n, int id, char key)
{
    if (!key) return;
    for (int i = 0; i < *n; i++) {
        if (arr[i].id == id) { arr[i].key = key; return; }
    }
    if (*n < MAX_OVERRIDES) {
        arr[*n].id = id;
        arr[*n].key = key;
        (*n)++;
    }
}

static char map_get(const KeyMap *arr, int n, int id)
{
    for (int i = 0; i < n; i++) if (arr[i].id == id) return arr[i].key;
    return 0;
}

static ULONGLONG file_stamp(const wchar_t *name)
{
    wchar_t p[MAX_PATH];
    WIN32_FILE_ATTRIBUTE_DATA a;
    swprintf(p, MAX_PATH, L"%ls\\%ls", g_gameDir, name);
    if (!GetFileAttributesExW(p, GetFileExInfoStandard, &a)) return 0;
    return ((ULONGLONG)a.ftLastWriteTime.dwHighDateTime << 32) | (a.ftLastWriteTime.dwLowDateTime ^ a.nFileSizeLow);
}

static void load_cfg(void)
{
    // Đặt lại giá trị mặc định trước khi đọc
    g_customHotkeys = 1;
    g_gridMode = 0;
    g_upgGridEnabled = 1;
    g_idleHotkeys = 1;
    g_rallyPoints = 1;
    g_fixRClick = 1;
    g_flagDurationMs = 2000;
    strcpy(g_upgRow1, "QWERTY");
    strcpy(g_upgRow2, "ASDFGH");
    g_templePriestKey = 'Q';
    g_nUnitMap = 0;
    g_nBldgMap = 0;
    g_nStrMap = 0;

    wchar_t p[MAX_PATH];
    swprintf(p, MAX_PATH, L"%ls\\aoe_hotkey.ini", g_gameDir);
    FILE *f = _wfopen(p, L"rb");
    if (!f) {
        // Mặc định khi chưa có file .ini: đổi Lạc đà & Quẩy đá sang A
        map_set(g_unitMap, &g_nUnitMap, 338, 'A');
        map_set(g_unitMap, &g_nUnitMap, 347, 'A');
        map_set(g_strMap, &g_nStrMap, 16350, 'A');
        map_set(g_strMap, &g_nStrMap, 16351, 'A');
        return;
    }

    char line[256];
    while (fgets(line, sizeof line, f)) {
        char *s = line;
        if ((unsigned char)s[0] == 0xEF && (unsigned char)s[1] == 0xBB && (unsigned char)s[2] == 0xBF) s += 3;
        char *eq = strchr(s, '=');
        if (!eq || s[0] == ';' || s[0] == '#') continue;
        *eq = 0;
        char *k = s, *v = eq + 1;
        size_t L = strlen(v);
        while (L && (v[L - 1] == '\n' || v[L - 1] == '\r' || v[L - 1] == ' ' || v[L - 1] == '\t')) v[--L] = 0;
        while (*k == ' ' || *k == '\t') k++;
        L = strlen(k);
        while (L && (k[L - 1] == ' ' || k[L - 1] == '\t')) k[--L] = 0;
        int n = atoi(v);

        if (!strcmp(k, "custom_hotkeys")) g_customHotkeys = n != 0;
        else if (!strcmp(k, "grid_mode")) g_gridMode = n != 0;
        else if (!strcmp(k, "upg_grid")) g_upgGridEnabled = n != 0;
        else if (!strcmp(k, "idle_hotkeys")) g_idleHotkeys = n != 0;
        else if (!strcmp(k, "rally_points")) g_rallyPoints = n != 0;
        else if (!strcmp(k, "fix_rclick")) g_fixRClick = n != 0;
        else if (!strcmp(k, "flag_duration_ms")) g_flagDurationMs = n < 250 ? 250 : (n > 10000 ? 10000 : n);
        else if (!strcmp(k, "upg_row1")) parse_row_keys(v, g_upgRow1);
        else if (!strcmp(k, "upg_row2")) parse_row_keys(v, g_upgRow2);
        else if (!strcmp(k, "temple_priest_key")) g_templePriestKey = parse_hotkey_char(v, 0);
        else if (!strcmp(k, "camel_key")) {
            char c = parse_hotkey_char(v, 0);
            if (c) { map_set(g_unitMap, &g_nUnitMap, 338, c); map_set(g_strMap, &g_nStrMap, 16351, c); }
        } else if (!strcmp(k, "slinger_key")) {
            char c = parse_hotkey_char(v, 0);
            if (c) { map_set(g_unitMap, &g_nUnitMap, 347, c); map_set(g_strMap, &g_nStrMap, 16350, c); }
        } else if (!strncmp(k, "unit_", 5)) {
            int id = atoi(k + 5);
            char c = parse_hotkey_char(v, 0);
            if (c) map_set(g_unitMap, &g_nUnitMap, id, c);
        } else if (!strncmp(k, "bldg_", 5)) {
            int id = atoi(k + 5);
            char c = parse_hotkey_char(v, 0);
            if (c) map_set(g_bldgMap, &g_nBldgMap, id, c);
        } else if (!strncmp(k, "str_", 4)) {
            int id = atoi(k + 4);
            char c = parse_hotkey_char(v, 0);
            if (c) map_set(g_strMap, &g_nStrMap, id, c);
        }
    }
    fclose(f);
}

/* ====================================================================== */
/*  4. Địa chỉ & Khai báo hàm nội bộ của AoE HD (empires.exe/EMPIRESX.EXE) */
/* ====================================================================== */
#define ADDR_GAME      0x585e88
#define ADDR_PANEL_SYS 0x588138
#define VT_GAME_SCREEN 0x54b7f0
#define VT_MAIN_VIEW   0x54fd30

#define BTN_ACT_RESEARCH 17 // 0x11
#define BTN_ACT_TRAIN    18 // 0x12
#define BTN_ACT_BUILD    19 // 0x13

typedef int (__attribute__((thiscall)) *GameKeyDown_t)(void *self, int key, int count, int alt, int ctrl, int shift);
typedef long (__attribute__((thiscall)) *GameIdle_t)(void *self);
typedef int (__attribute__((thiscall)) *MainViewRightUp_t)(void *view, int mx, int my, int ctrl, int shift);
typedef void *(__attribute__((thiscall)) *GameGetPlayer_t)(void *game);
typedef int (__attribute__((thiscall)) *GameGetPaused_t)(void *game);
typedef int (__attribute__((thiscall)) *PanelModal_t)(void *panelSys);
typedef void (__attribute__((thiscall)) *PlayerVoid_t)(void *player);
typedef int (__attribute__((thiscall)) *PlayerSelectOne_t)(void *player, void *obj, int playSound);
typedef void (__attribute__((thiscall)) *PlayerSetViewLoc_t)(void *player, float x, float y);
typedef void (__attribute__((thiscall)) *PlayerSetMapLoc_t)(void *player, int x, int y);
typedef void (__attribute__((thiscall)) *ViewRedraw_t)(void *view, int mode);
typedef void (__attribute__((thiscall)) *CmdOrder_t)(void *cmd, void **list, int count, void *target, float wx, float wy);

typedef struct {
    float x, y;
    void *object;
    int16_t scr_x, scr_y;
    int tile;
} RgePickInfo;

typedef uint8_t (__attribute__((thiscall)) *ViewPick_t)(void *view, uint8_t mode, uint8_t selLevel, int x, int y, RgePickInfo *info, void *lastObj, int flag);
typedef void (__attribute__((thiscall)) *ViewFixupPick_t)(void *view, RgePickInfo *info);
typedef void (__attribute__((thiscall)) *ViewAddSelBox_t)(void *view, int32_t objId, int durMs, int a, int b);
typedef void (__attribute__((thiscall)) *ViewAddSprite_t)(void *view, void *shape, int frame, int x, int y, int facet, int level, int fl, int durFl, int durMs);

/* ====================================================================== */
/*  5. Sửa lỗi mất click chuột phải (tùy chọn fix_rclick)                  */
/* ====================================================================== */
typedef struct { uintptr_t addr; int len; const uint8_t *orig, *fix; } BytePatch;
static const uint8_t RC1_ORIG[] = {0x3c, 0x01, 0x74, 0x0f, 0x3c, 0x02, 0x74, 0x0b};
static const uint8_t RC1_FIX[]  = {0xfe, 0xc8, 0x3c, 0x02, 0x76, 0x0d, 0x90, 0x90};
static const uint8_t RC2_ORIG[] = {0x6d, 0x41, 0x45, 0x00};
static const uint8_t RC2_FIX[]  = {0x23, 0x41, 0x45, 0x00};
static const BytePatch RCLICK[] = {
    {0x51cade, sizeof RC1_ORIG, RC1_ORIG, RC1_FIX},
    {0x45427c + 6 * 4, sizeof RC2_ORIG, RC2_ORIG, RC2_FIX},
};

static void apply_rclick_fix(void)
{
    static int applied = -1;
    if (applied == g_fixRClick) return;
    for (size_t i = 0; i < sizeof RCLICK / sizeof RCLICK[0]; i++) {
        const BytePatch *bp = &RCLICK[i];
        uint8_t cur[16];
        if (!rd(bp->addr, cur, bp->len)) continue;
        int isOrig = !memcmp(cur, bp->orig, bp->len), isFix = !memcmp(cur, bp->fix, bp->len);
        if (!isOrig && !isFix) {
            if (applied == -1) logf_("fix_rclick: bo qua %08x (byte khong khop)", (unsigned)bp->addr);
            continue;
        }
        const uint8_t *want = g_fixRClick ? bp->fix : bp->orig;
        if (memcmp(cur, want, bp->len)) {
            DWORD old;
            if (VirtualProtect((void *)bp->addr, bp->len, PAGE_EXECUTE_READWRITE, &old)) {
                if (bp->len == 4) InterlockedExchange((volatile LONG *)bp->addr, *(const LONG *)want);
                else memcpy((void *)bp->addr, want, bp->len);
                VirtualProtect((void *)bp->addr, bp->len, old, &old);
                FlushInstructionCache(GetCurrentProcess(), (void *)bp->addr, bp->len);
            }
        }
        logf_("fix_rclick=%d @%08x", g_fixRClick, (unsigned)bp->addr);
    }
    applied = g_fixRClick;
}

/* ====================================================================== */
/*  6. Hook LoadStringA (cập nhật phím tắt Build/Train + tooltip "(X)")    */
/* ====================================================================== */
typedef int (WINAPI *LoadStringA_t)(HINSTANCE, UINT, LPSTR, int);
static LoadStringA_t o_LoadStringA;

static int WINAPI h_LoadStringA(HINSTANCE hInst, UINT uID, LPSTR lpBuffer, int cchBufferMax)
{
    if (g_customHotkeys && lpBuffer && cchBufferMax > 1) {
        // 1. Trả về trực tiếp ký tự phím tắt nếu có trong bảng str_<id>
        char hk = map_get(g_strMap, g_nStrMap, (int)uID);
        if (hk) {
            lpBuffer[0] = hk;
            lpBuffer[1] = 0;
            return 1;
        }
        // 2. Nếu là chuỗi tooltip "Train ... (X)" / "Build ... (X)" (6000..6999), tự đổi ký tự trong ngoặc
        if (uID >= 6000 && uID < 7000) {
            char tk = map_get(g_strMap, g_nStrMap, (int)uID + 10000);
            if (!tk) tk = map_get(g_strMap, g_nStrMap, (int)uID + 10001);
            if (tk) {
                int len = o_LoadStringA(hInst, uID, lpBuffer, cchBufferMax);
                if (len >= 3 && lpBuffer[len - 1] == ')' && lpBuffer[len - 3] == '(')
                    lpBuffer[len - 2] = tk;
                return len;
            }
        }
    }
    return o_LoadStringA(hInst, uID, lpBuffer, cchBufferMax);
}

static int hook_loadstring_iat(void)
{
    uint8_t *base = (uint8_t *)GetModuleHandleW(NULL);
    IMAGE_NT_HEADERS *nt = (IMAGE_NT_HEADERS *)(base + ((IMAGE_DOS_HEADER *)base)->e_lfanew);
    IMAGE_DATA_DIRECTORY dir = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
    if (!dir.VirtualAddress) return 0;
    for (IMAGE_IMPORT_DESCRIPTOR *d = (IMAGE_IMPORT_DESCRIPTOR *)(base + dir.VirtualAddress); d->Name; d++) {
        if (_stricmp((char *)base + d->Name, "user32.dll")) continue;
        IMAGE_THUNK_DATA *names = (IMAGE_THUNK_DATA *)(base + (d->OriginalFirstThunk ? d->OriginalFirstThunk : d->FirstThunk));
        IMAGE_THUNK_DATA *iat = (IMAGE_THUNK_DATA *)(base + d->FirstThunk);
        for (; names->u1.AddressOfData; names++, iat++) {
            if (IMAGE_SNAP_BY_ORDINAL(names->u1.Ordinal)) continue;
            IMAGE_IMPORT_BY_NAME *ibn = (IMAGE_IMPORT_BY_NAME *)(base + names->u1.AddressOfData);
            if (!strcmp((char *)ibn->Name, "LoadStringA")) {
                o_LoadStringA = (LoadStringA_t)iat->u1.Function;
                patch_ptr((void **)&iat->u1.Function, h_LoadStringA);
                return 1;
            }
        }
    }
    return 0;
}

/* ====================================================================== */
/*  6b. Áp dụng phím tắt lên 12 nút lệnh (Train / Build / Research Grid)   */
/* ====================================================================== */
static char grid_key_for_slot(int slot)
{
    if (slot >= 0 && slot < 6) return g_upgRow1[slot];
    if (slot >= 6 && slot < 12) return g_upgRow2[slot - 6];
    return 0;
}

static void apply_button_hotkeys(void *gameScreen)
{
    if (!g_customHotkeys || !gameScreen) return;

    int ok = 1;
    uint32_t game = rd32(ADDR_GAME, &ok);
    if (!ok || !game) return;
    void *player = ((GameGetPlayer_t)0x41a260)((void *)game);
    if (!player) return;

    // Kiểm tra nhà/đối tượng đang chọn (để nhận diện Nhà Phù thủy - Temple id=104)
    int16_t selMid = -1;
    uint32_t selObj = rd32((uintptr_t)player + 0x134, &ok);
    if (ok && selObj) {
        uint32_t master = rd32(selObj + 8, &ok);
        if (ok && master) rd(master + 0x10, &selMid, 2);
    }

    // Duyệt 12 nút lệnh chính [gameScreen + 0x4c8 + slot*4]
    for (int slot = 0; slot < 12; slot++) {
        uint32_t btn = rd32((uintptr_t)gameScreen + 0x4c8 + slot * 4, &ok);
        if (!ok || !btn) continue;
        int32_t active = 0;
        if (!rd(btn + 0x78, &active, 4) || !active) continue;

        int16_t st = 0;
        int32_t id1 = 0, id2 = 0;
        if (!rd(btn + 0x1f6, &st, 2)) continue;
        if (st < 0 || st > 8) st = 0;
        if (!rd(btn + st * 4 + 0xf4, &id1, 4) || !rd(btn + st * 4 + 0x118, &id2, 4)) continue;

        char want = 0;
        if (id1 == BTN_ACT_TRAIN) {
            // Ưu tiên 1: quy tắc riêng Nhà Phù thủy (Temple) -> Q = Xin Phù thủy (id=125)
            if (selMid == 104 && id2 == 125 && g_templePriestKey) {
                want = g_templePriestKey;
            } else {
                // Ưu tiên 2: phím tùy chỉnh theo unit_<id> (dùng cho cả custom lẫn xử lý xung đột ở QWERTY)
                want = map_get(g_unitMap, g_nUnitMap, id2);
                // Ưu tiên 3: nếu bật chế độ lưới QWERTY -> gán theo vị trí ô trên màn hình
                if (!want && g_gridMode) want = grid_key_for_slot(slot);
            }
        } else if (id1 == BTN_ACT_BUILD) {
            want = map_get(g_bldgMap, g_nBldgMap, id2);
            if (!want && g_gridMode) want = grid_key_for_slot(slot);
        } else if (id1 == BTN_ACT_RESEARCH) {
            if (g_upgGridEnabled || g_gridMode) {
                want = grid_key_for_slot(slot);
                // Nếu đang ở Nhà Phù thủy và ô nâng cấp vô tình trùng phím Xin Phù thủy -> tránh xung đột
                if (selMid == 104 && g_templePriestKey && want == g_templePriestKey) {
                    want = grid_key_for_slot(slot + 1);
                }
            }
        }

        if (want) {
            int32_t curHk = 0;
            if (rd(btn + 0x298, &curHk, 4) && curHk != (int32_t)(unsigned char)want) {
                *(int32_t *)(btn + 0x298) = (int32_t)(unsigned char)want;
            }
        }
    }
}

/* ====================================================================== */
/*  7. Tìm dân / quân đứng chơi ('.', 'Shift + .', ',')                    */
/* ====================================================================== */
static GameKeyDown_t o_GameKeyDown;
static void *g_lastIdleVill;
static void *g_lastIdleMil;

static int is_military_group(int16_t grp)
{
    switch (grp) {
    case 0:  // Archer
    case 6:  // Infantry / Slinger
    case 12: // Cavalry / Chariot / Camel
    case 13: // Siege
    case 17: // Hoplite / Phalanx / Centurion
    case 18: // Priest
    case 22: // War Boat
    case 23: // War Elephant
    case 35: // Hero
        return 1;
    default:
        return 0;
    }
}

static int is_obj_idle(uint32_t obj)
{
    uint8_t state = 0;
    if (!rd(obj + 0x48, &state, 1) || state != 2) return 0;
    int ok = 1;
    uint32_t actions = rd32(obj + 0x184, &ok);
    if (!ok) return 0;
    if (!actions) return 1;
    uint32_t list = rd32(actions + 8, &ok);
    return ok && list == 0;
}

static int collect_idle_units(uint32_t player, int wantMilitary, void **out, int maxOut)
{
    int ok = 1, n = 0;
    uint32_t objs = rd32(player + 0x28, &ok);
    uint32_t node = ok && objs ? rd32(objs + 4, &ok) : 0;
    int guard = 0;
    while (ok && node && n < maxOut && guard++ < 4096) {
        uint32_t obj = rd32(node, &ok);
        uint32_t next = rd32(node + 4, &ok);
        if (ok && obj) {
            uint32_t master = rd32(obj + 8, &ok);
            uint8_t mtype = 0;
            int16_t grp = -1;
            if (ok && master && rd(master + 4, &mtype, 1) && mtype == 70 && rd(master + 0x14, &grp, 2)) {
                int match = wantMilitary ? is_military_group(grp) : (grp == 4);
                if (match && is_obj_idle(obj)) out[n++] = (void *)obj;
            }
        }
        node = next;
    }
    return n;
}

static void center_and_redraw(void *gameScreen, void *player, void *obj)
{
    float wx = 0, wy = 0;
    if (rd((uintptr_t)obj + 0x38, &wx, 4) && rd((uintptr_t)obj + 0x3c, &wy, 4)) {
        ((PlayerSetViewLoc_t)0x45e290)(player, wx, wy);
        ((PlayerSetMapLoc_t)0x45e270)(player, (int)wx, (int)wy);
    }
    int ok = 1;
    uint32_t view = rd32((uintptr_t)gameScreen + 0x4b8, &ok);
    if (ok && view) {
        void **vt = *(void ***)view;
        ((ViewRedraw_t)vt[8])((void *)view, 1);
    }
}

static void select_idle_action(void *gameScreen, int wantMilitary, int selectAll)
{
    int ok = 1;
    uint32_t game = rd32(ADDR_GAME, &ok);
    if (!ok || !game) return;
    if (((GameGetPaused_t)0x41a0b0)((void *)game)) return;
    void *player = ((GameGetPlayer_t)0x41a260)((void *)game);
    if (!player) return;

    void *list[256];
    int n = collect_idle_units((uint32_t)player, wantMilitary, list, 256);
    if (n <= 0) return;

    ((PlayerVoid_t)0x45ec20)(player);
    if (selectAll) {
        int lim = n > 25 ? 25 : n;
        for (int i = 0; i < lim; i++)
            ((PlayerSelectOne_t)0x45eb70)(player, list[i], i == 0 ? 1 : 0);
        center_and_redraw(gameScreen, player, list[0]);
        return;
    }

    void **lastPtr = wantMilitary ? &g_lastIdleMil : &g_lastIdleVill;
    void *curSel = (void *)rd32((uintptr_t)player + 0x134, &ok);
    int idx = -1;
    for (int i = 0; i < n; i++) if (list[i] == curSel) { idx = i; break; }
    if (idx < 0 && *lastPtr) {
        for (int i = 0; i < n; i++) if (list[i] == *lastPtr) { idx = i; break; }
    }
    void *target = list[(idx + 1) % n];
    *lastPtr = target;
    ((PlayerSelectOne_t)0x45eb70)(player, target, 1);
    center_and_redraw(gameScreen, player, target);
}

static int __attribute__((thiscall)) h_GameKeyDown(void *self, int key, int count, int alt, int ctrl, int shift)
{
    if (g_customHotkeys && g_idleHotkeys && !((PanelModal_t)0x407940)((void *)ADDR_PANEL_SYS)) {
        int ok = 1;
        uint32_t chat = rd32((uintptr_t)self + 0x7b4, &ok);
        if (ok && chat == 0) {
            int isShift = shift || (GetKeyState(VK_SHIFT) & 0x8000);
            int isAlt = alt || (GetKeyState(VK_MENU) & 0x8000);
            int isCtrl = ctrl || (GetKeyState(VK_CONTROL) & 0x8000);

            if (key == VK_OEM_PERIOD && !isCtrl && !isAlt) {
                select_idle_action(self, 0, isShift != 0);
                return 1;
            }
            if (key == VK_OEM_COMMA && !isCtrl && !isAlt && !isShift) {
                select_idle_action(self, 1, 0);
                return 1;
            }
        }
    }
    return o_GameKeyDown(self, key, count, alt, ctrl, shift);
}

/* ====================================================================== */
/*  8. Cắm cờ tập kết (Rally Point) kiểu AoE2 cho Nhà chính & Nhà quân     */
/* ====================================================================== */
#define MAX_RALLY 64
#define SEEN_BITS 65536

typedef struct {
    int active;
    int32_t bldg_id;
    int16_t bldg_mid;
    int32_t target_id;
    int target_is_enemy;
    float wx, wy;
} RallyPoint;

static MainViewRightUp_t o_MainViewRightUp;
static GameIdle_t o_GameIdle;
static RallyPoint g_rally[MAX_RALLY];
static uint32_t g_rallyWorld;
static uint32_t g_seenIds[SEEN_BITS / 32];
static DWORD g_lastRallyScan;

static void seen_clear(void) { memset(g_seenIds, 0, sizeof g_seenIds); }
static int seen_has(int32_t id) { return id >= 0 && id < SEEN_BITS && ((g_seenIds[id >> 5] >> (id & 31)) & 1); }
static void seen_add(int32_t id) { if (id >= 0 && id < SEEN_BITS) g_seenIds[id >> 5] |= (1u << (id & 31)); }

static int is_prod_building(int16_t mid)
{
    switch (mid) {
    case 109: case 12: case 87: case 101: case 0: case 49: case 104: case 45: case 84:
        return 1;
    default:
        return 0;
    }
}

static int rally_matches_unit(int16_t bldg_mid, int16_t unit_grp)
{
    if (unit_grp == 4) return bldg_mid == 109;
    if (unit_grp == 2 || unit_grp == 20 || unit_grp == 21 || unit_grp == 22) return bldg_mid == 45;
    if (unit_grp == 19) return bldg_mid == 84;
    return bldg_mid == 12 || bldg_mid == 87 || bldg_mid == 101 || bldg_mid == 0 || bldg_mid == 49 || bldg_mid == 104;
}

static RallyPoint *rally_find_slot(int32_t bldg_id, int create)
{
    int freeIdx = -1;
    for (int i = 0; i < MAX_RALLY; i++) {
        if (g_rally[i].active && g_rally[i].bldg_id == bldg_id) return &g_rally[i];
        if (!g_rally[i].active && freeIdx < 0) freeIdx = i;
    }
    if (!create || freeIdx < 0) return NULL;
    memset(&g_rally[freeIdx], 0, sizeof g_rally[freeIdx]);
    return &g_rally[freeIdx];
}

static void rally_seed_existing(uint32_t player)
{
    seen_clear();
    int ok = 1;
    uint32_t objs = rd32(player + 0x28, &ok);
    uint32_t node = ok && objs ? rd32(objs + 4, &ok) : 0;
    int guard = 0;
    while (ok && node && guard++ < 4096) {
        uint32_t obj = rd32(node, &ok);
        uint32_t next = rd32(node + 4, &ok);
        if (ok && obj) {
            int32_t id = -1;
            if (rd(obj + 4, &id, 4)) seen_add(id);
        }
        node = next;
    }
}

static int find_building_pos(uint32_t player, int32_t bldg_id, float *bx, float *by)
{
    int ok = 1;
    uint32_t objs = rd32(player + 0x28, &ok);
    uint32_t node = ok && objs ? rd32(objs + 4, &ok) : 0;
    int guard = 0;
    while (ok && node && guard++ < 4096) {
        uint32_t obj = rd32(node, &ok);
        uint32_t next = rd32(node + 4, &ok);
        if (ok && obj) {
            int32_t id = -1;
            uint8_t st = 0;
            if (rd(obj + 4, &id, 4) && id == bldg_id && rd(obj + 0x48, &st, 1) && st == 2)
                return rd(obj + 0x38, bx, 4) && rd(obj + 0x3c, by, 4);
        }
        node = next;
    }
    return 0;
}

static void rally_dispatch_unit(uint32_t player, void *unit, const RallyPoint *rp)
{
    int ok = 1;
    uint32_t world = rd32(player + 0x3c, &ok);
    uint32_t cmd = ok && world ? rd32(world + 0x58, &ok) : 0;
    if (!ok || !cmd) return;

    void *list[1] = {unit};
    struct { uint32_t pad; int32_t id; } fakeTarget = {0, rp->target_id};
    int useWork = (rp->bldg_mid == 109 && rp->target_id >= 0) || (rp->bldg_mid != 109 && rp->target_id >= 0 && rp->target_is_enemy);
    if (useWork) ((CmdOrder_t)0x42bab0)((void *)cmd, list, 1, &fakeTarget, rp->wx, rp->wy);
    else ((CmdOrder_t)0x42bcf0)((void *)cmd, list, 1, NULL, rp->wx, rp->wy);

    int32_t uid = -1;
    rd((uintptr_t)unit + 4, &uid, 4);
    logf_("rally: %s unit=%d bldg=%d tgt=%d (%.1f,%.1f)", useWork ? "work" : "move", uid, rp->bldg_id, rp->target_id, rp->wx, rp->wy);
}

static void idle_tick(void *gameScreen)
{
    DWORD now = GetTickCount();
    if (now - g_lastCfgCheck >= 1500u) {
        g_lastCfgCheck = now;
        ULONGLONG st = file_stamp(L"aoe_hotkey.ini");
        if (st && st != g_cfgStamp) {
            g_cfgStamp = st;
            load_cfg();
            apply_rclick_fix();
            logf_("nap lai aoe_hotkey.ini: grid=%d upg=%s/%s priest=%c units=%d bldgs=%d strs=%d",
                  g_gridMode, g_upgRow1, g_upgRow2, g_templePriestKey ? g_templePriestKey : '-',
                  g_nUnitMap, g_nBldgMap, g_nStrMap);
        }
    }

    // Cập nhật phím tắt cho các nút lệnh đang hiển thị trên màn hình
    apply_button_hotkeys(gameScreen);

    if (!g_rallyPoints || now - g_lastRallyScan < 100u) return;
    g_lastRallyScan = now;

    int ok = 1;
    uint32_t game = rd32(ADDR_GAME, &ok);
    uint32_t world = ok && game ? rd32(game + 0x3f4, &ok) : 0;
    if (!ok || !world) { g_rallyWorld = 0; return; }
    if (((GameGetPaused_t)0x41a0b0)((void *)game)) return;
    uint32_t player = (uint32_t)((GameGetPlayer_t)0x41a260)((void *)game);
    if (!player) return;

    if (world != g_rallyWorld) {
        g_rallyWorld = world;
        memset(g_rally, 0, sizeof g_rally);
        rally_seed_existing(player);
        return;
    }

    int anyRally = 0;
    for (int i = 0; i < MAX_RALLY; i++) if (g_rally[i].active) { anyRally = 1; break; }

    uint32_t objs = rd32(player + 0x28, &ok);
    uint32_t node = ok && objs ? rd32(objs + 4, &ok) : 0;
    int guard = 0;
    while (ok && node && guard++ < 4096) {
        uint32_t obj = rd32(node, &ok);
        uint32_t next = rd32(node + 4, &ok);
        if (ok && obj) {
            int32_t id = -1;
            if (rd(obj + 4, &id, 4) && id >= 0 && !seen_has(id)) {
                uint8_t st = 0;
                uint32_t master = rd32(obj + 8, &ok);
                uint8_t mtype = 0;
                int16_t grp = -1;
                if (ok && master && rd(obj + 0x48, &st, 1) && st == 2 && rd(master + 4, &mtype, 1) && mtype == 70 && rd(master + 0x14, &grp, 2)) {
                    seen_add(id);
                    if (anyRally && is_obj_idle(obj)) {
                        float ux = 0, uy = 0;
                        if (rd(obj + 0x38, &ux, 4) && rd(obj + 0x3c, &uy, 4)) {
                            const RallyPoint *best = NULL;
                            float bestD2 = 64.0f;
                            for (int i = 0; i < MAX_RALLY; i++) {
                                if (!g_rally[i].active || !rally_matches_unit(g_rally[i].bldg_mid, grp)) continue;
                                float bx = 0, by = 0;
                                if (!find_building_pos(player, g_rally[i].bldg_id, &bx, &by)) { g_rally[i].active = 0; continue; }
                                float dx = ux - bx, dy = uy - by, d2 = dx * dx + dy * dy;
                                if (d2 < bestD2) { bestD2 = d2; best = &g_rally[i]; }
                            }
                            if (best) rally_dispatch_unit(player, (void *)obj, best);
                        }
                    }
                } else if (st >= 2) {
                    seen_add(id);
                }
            }
        }
        node = next;
    }
}

static long __attribute__((thiscall)) h_GameIdle(void *self)
{
    long r = o_GameIdle(self);
    idle_tick(self);
    return r;
}

static int __attribute__((thiscall)) h_MainViewRightUp(void *view, int mx, int my, int ctrl, int shift)
{
    if (g_rallyPoints) {
        int ok = 1;
        uint32_t game = rd32(ADDR_GAME, &ok);
        uint8_t dragging = 0, btnState = 0;
        int32_t gmode = 0, submode = -1;
        if (ok && game && rd((uintptr_t)view + 0x168, &dragging, 1) && !dragging
            && rd(game + 0x1b0, &gmode, 4) && (gmode == 4 || gmode == 6)
            && rd(game + 0x1b4, &submode, 4) && submode == 0
            && rd((uintptr_t)view + 0xec, &btnState, 1) && (btnState == 1 || btnState == 2 || (g_fixRClick && btnState == 3))
            && !((GameGetPaused_t)0x41a0b0)((void *)game)) {
            uint32_t player = rd32((uintptr_t)view + 0x100, &ok);
            int16_t selCount = 0;
            if (ok && player && rd(player + 0x1a0, &selCount, 2) && selCount > 0) {
                uint32_t bldgs[25];
                int16_t mids[25];
                int nb = 0;
                for (int i = 0; i < 25 && nb < selCount; i++) {
                    uint32_t o = rd32(player + 0x138 + i * 4, &ok);
                    if (!ok || !o) continue;
                    uint32_t owner = rd32(o + 0xc, &ok);
                    uint32_t master = rd32(o + 8, &ok);
                    uint8_t st = 0, mtype = 0;
                    int16_t mid = -1;
                    if (ok && owner == player && master && rd(o + 0x48, &st, 1) && st == 2
                        && rd(master + 4, &mtype, 1) && mtype == 80 && rd(master + 0x10, &mid, 2) && is_prod_building(mid)) {
                        bldgs[nb] = o;
                        mids[nb] = mid;
                        nb++;
                    }
                }
                if (nb > 0) {
                    RgePickInfo pi;
                    memset(&pi, 0, sizeof pi);
                    int32_t tgtId = -1;
                    int tgtEnemy = 0, valid = 0, clearSelf = 0;
                    float wx = 0, wy = 0;

                    uint8_t pk = ((ViewPick_t)0x51d1a0)(view, 0x29, 0, mx, my, &pi, NULL, 1);
                    if (pk == 0x34 && pi.object) {
                        uint32_t to = (uint32_t)pi.object;
                        for (int i = 0; i < nb; i++) if (bldgs[i] == to) clearSelf = 1;
                        if (!clearSelf && rd(to + 4, &tgtId, 4) && rd(to + 0x38, &wx, 4) && rd(to + 0x3c, &wy, 4)) {
                            uint32_t towner = rd32(to + 0xc, &ok);
                            int16_t townerId = 0;
                            if (ok && towner && towner != player && rd(towner + 0x4a, &townerId, 2) && townerId != 0)
                                tgtEnemy = 1;
                            valid = 1;
                        }
                    }
                    if (!valid && !clearSelf) {
                        memset(&pi, 0, sizeof pi);
                        pk = ((ViewPick_t)0x51d1a0)(view, 0x28, 0, mx, my, &pi, NULL, 1);
                        if (pk == 0x33) {
                            ((ViewFixupPick_t)0x51dbf0)(view, &pi);
                            wx = pi.x;
                            wy = pi.y;
                            tgtId = -1;
                            valid = 1;
                        }
                    }

                    if (clearSelf) {
                        for (int i = 0; i < nb; i++) {
                            int32_t bid = -1;
                            if (rd(bldgs[i] + 4, &bid, 4)) {
                                RallyPoint *rp = rally_find_slot(bid, 0);
                                if (rp) rp->active = 0;
                            }
                        }
                        logf_("rally: da xoa diem tap ket");
                        return 1;
                    }
                    if (valid) {
                        for (int i = 0; i < nb; i++) {
                            int32_t bid = -1;
                            if (!rd(bldgs[i] + 4, &bid, 4)) continue;
                            RallyPoint *rp = rally_find_slot(bid, 1);
                            if (rp) {
                                rp->active = 1;
                                rp->bldg_id = bid;
                                rp->bldg_mid = mids[i];
                                rp->target_id = tgtId;
                                rp->target_is_enemy = tgtEnemy;
                                rp->wx = wx;
                                rp->wy = wy;
                            }
                        }
                        if (tgtId >= 0) ((ViewAddSelBox_t)0x512130)(view, tgtId, 1500, 2, 2);
                        uint32_t shapes = rd32(game + 0x5c, &ok);
                        void *flagShape = ok && shapes ? (void *)rd32(shapes + 4, &ok) : NULL;
                        int32_t ox = 0, oy = 0;
                        if (ok && flagShape && rd((uintptr_t)view + 0x130, &ox, 4) && rd((uintptr_t)view + 0x134, &oy, 4))
                            ((ViewAddSprite_t)0x5189c0)(view, flagShape, 0, ox + mx, oy + my, 0, 15, 0, 1, g_flagDurationMs);
                        void **vvt = *(void ***)view;
                        ((ViewRedraw_t)vvt[8])(view, 1);
                        logf_("rally: set %d bldg -> tgt=%d enemy=%d (%.1f,%.1f)", nb, tgtId, tgtEnemy, wx, wy);
                        return 1;
                    }
                }
            }
        }
    }
    return o_MainViewRightUp(view, mx, my, ctrl, shift);
}

/* ====================================================================== */
/*  9. Cài đặt tất cả hook khi DLL được nạp                                */
/* ====================================================================== */
static void install_hooks(void)
{
    void **sKey = (void **)(VT_GAME_SCREEN + 0x58);
    void **sIdle = (void **)(VT_GAME_SCREEN + 0x4c);
    void **sRUp = (void **)(VT_MAIN_VIEW + 0xa4);
    void *cur = NULL;

    if (rd((uintptr_t)sKey, &cur, sizeof cur) && cur == (void *)0x454640) {
        o_GameKeyDown = (GameKeyDown_t)cur;
        patch_ptr(sKey, (void *)h_GameKeyDown);
        logf_("hook VT_GAME_SCREEN[22] handle_key_down OK");
    }
    cur = NULL;
    if (rd((uintptr_t)sIdle, &cur, sizeof cur) && cur == (void *)0x481220) {
        o_GameIdle = (GameIdle_t)cur;
        patch_ptr(sIdle, (void *)h_GameIdle);
        logf_("hook VT_GAME_SCREEN[19] handle_idle OK");
    }
    cur = NULL;
    if (rd((uintptr_t)sRUp, &cur, sizeof cur) && cur == (void *)0x51ca10) {
        o_MainViewRightUp = (MainViewRightUp_t)cur;
        patch_ptr(sRUp, (void *)h_MainViewRightUp);
        logf_("hook VT_MAIN_VIEW[41] mouse_right_up_action OK");
    }
    int lsOk = hook_loadstring_iat();
    logf_("hook LoadStringA IAT: %s", lsOk ? "OK" : "FAIL");
}

BOOL WINAPI DllMain(HINSTANCE h, DWORD reason, LPVOID r)
{
    (void)r;
    if (reason == DLL_PROCESS_ATTACH) {
        DisableThreadLibraryCalls(h);
        GetModuleFileNameW(h, g_dllDir, MAX_PATH);
        wchar_t *s = wcsrchr(g_dllDir, L'\\');
        if (s) *s = 0;
        GetModuleFileNameW(NULL, g_gameDir, MAX_PATH);
        s = wcsrchr(g_gameDir, L'\\');
        if (s) *s = 0;

        load_cfg();
        g_cfgStamp = file_stamp(L"aoe_hotkey.ini");
        apply_rclick_fix();
        install_hooks();
        logf_("AoE Hotkey Mod loaded (custom=%d grid=%d upg=%s/%s priest=%c idle=%d rally=%d)",
              g_customHotkeys, g_gridMode, g_upgRow1, g_upgRow2,
              g_templePriestKey ? g_templePriestKey : '-', g_idleHotkeys, g_rallyPoints);
    }
    return TRUE;
}
