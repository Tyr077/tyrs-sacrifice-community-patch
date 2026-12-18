/* dinput.dll for Sacrifice - part of Tyr's Sacrifice Community Patch (MIT licence).

   Sacrifice uses DirectInput 7. On some PCs the game crashes a few seconds after
   starting, while DirectInput 7 lists the input devices (seen with a SteelSeries
   Apex 5 keyboard attached). This DLL sits in the game folder and passes every
   call on to Windows' own dinput.dll, except the device list: that comes from
   DirectInput 8 instead, limited to mice, keyboards and game controllers.

   It also lets the game's options list widescreen resolutions (patchOptionsModes) and shows the
   menus at the game's resolution (patchMenuMode). Each part can be switched off by the patcher. */
#define DIRECTINPUT_VERSION 0x0800
#define CINTERFACE
#include <windows.h>
#include <dinput.h>

typedef HRESULT (WINAPI *PFN_Create)(HINSTANCE, DWORD, LPVOID*, LPUNKNOWN);
typedef HRESULT (WINAPI *PFN_CreateEx)(HINSTANCE, DWORD, REFIID, LPVOID*, LPUNKNOWN);
typedef HRESULT (WINAPI *PFN_DI8Create)(HINSTANCE, DWORD, REFIID, LPVOID*, LPUNKNOWN);
typedef HRESULT (WINAPI *PFN_Enum)(void*, DWORD, void*, LPVOID, DWORD);

static HMODULE g_real, g_di8;
static PFN_Create g_createA, g_createW;
static PFN_CreateEx g_createEx;
static PFN_DI8Create g_di8create;
static FARPROC g_canUnload, g_getClassObject, g_register, g_unregister;
static PFN_Enum g_origEnumA, g_origEnumW;
static LONG g_patched;
static HINSTANCE g_self;

/* DI7 interface ids (not declared when DIRECTINPUT_VERSION is 0x0800) */
static const GUID IID_DI_A  = {0x89521360,0xAA8A,0x11CF,{0xBF,0xC7,0x44,0x45,0x53,0x54,0x00,0x00}};
static const GUID IID_DI_W  = {0x89521361,0xAA8A,0x11CF,{0xBF,0xC7,0x44,0x45,0x53,0x54,0x00,0x00}};
static const GUID IID_DI2_A = {0x5944E662,0xAA8A,0x11CF,{0xBF,0xC7,0x44,0x45,0x53,0x54,0x00,0x00}};
static const GUID IID_DI2_W = {0x5944E663,0xAA8A,0x11CF,{0xBF,0xC7,0x44,0x45,0x53,0x54,0x00,0x00}};
static const GUID IID_DI7_A = {0x9A4CB684,0x236D,0x11D3,{0x8E,0x9D,0x00,0xC0,0x4F,0x68,0x44,0xAE}};
static const GUID IID_DI7_W = {0x9A4CB685,0x236D,0x11D3,{0x8E,0x9D,0x00,0xC0,0x4F,0x68,0x44,0xAE}};

static void load(void) {
    char path[MAX_PATH];
    if (g_real) return;
    GetSystemDirectoryA(path, MAX_PATH); lstrcatA(path, "\\dinput.dll");
    g_real = LoadLibraryA(path);
    if (!g_real) return;
    g_createA = (PFN_Create)GetProcAddress(g_real, "DirectInputCreateA");
    g_createW = (PFN_Create)GetProcAddress(g_real, "DirectInputCreateW");
    g_createEx = (PFN_CreateEx)GetProcAddress(g_real, "DirectInputCreateEx");
    g_canUnload = GetProcAddress(g_real, "DllCanUnloadNow");
    g_getClassObject = GetProcAddress(g_real, "DllGetClassObject");
    g_register = GetProcAddress(g_real, "DllRegisterServer");
    g_unregister = GetProcAddress(g_real, "DllUnregisterServer");
    GetSystemDirectoryA(path, MAX_PATH); lstrcatA(path, "\\dinput8.dll");
    g_di8 = LoadLibraryA(path);
    if (g_di8) g_di8create = (PFN_DI8Create)GetProcAddress(g_di8, "DirectInput8Create");
}

/* Map a DI8 device type to the DI7 encoding; 0 = don't report it. */
static DWORD mapType(DWORD t8) {
    DWORD hid = t8 & DIDEVTYPE_HID, sub = GET_DIDEVICE_SUBTYPE(t8), main;
    switch (GET_DIDEVICE_TYPE(t8)) {
    case DI8DEVTYPE_MOUSE:    main = 2; break;               /* DIDEVTYPE_MOUSE */
    case DI8DEVTYPE_KEYBOARD: main = 3; break;               /* DIDEVTYPE_KEYBOARD */
    case DI8DEVTYPE_JOYSTICK: case DI8DEVTYPE_1STPERSON: main = 4; sub = 2; break; /* traditional */
    case DI8DEVTYPE_GAMEPAD:  main = 4; sub = 4; break;
    case DI8DEVTYPE_FLIGHT:   main = 4; sub = 3; break;
    case DI8DEVTYPE_DRIVING:  main = 4; sub = 6; break;      /* wheel */
    default: return 0;
    }
    return hid | (sub << 8) | main;
}

typedef struct { void *cb; LPVOID ref; DWORD want; BOOL wide; } Ctx;

static BOOL CALLBACK relayA(LPCDIDEVICEINSTANCEA d, LPVOID p) {
    Ctx *c = (Ctx*)p; DIDEVICEINSTANCEA x; DWORD t = mapType(d->dwDevType);
    if (!t || (c->want && (t & 0xFF) != (c->want & 0xFF))) return DIENUM_CONTINUE;
    x = *d; x.dwSize = sizeof x; x.dwDevType = t;
    return ((LPDIENUMDEVICESCALLBACKA)c->cb)(&x, c->ref);
}
static BOOL CALLBACK relayW(LPCDIDEVICEINSTANCEW d, LPVOID p) {
    Ctx *c = (Ctx*)p; DIDEVICEINSTANCEW x; DWORD t = mapType(d->dwDevType);
    if (!t || (c->want && (t & 0xFF) != (c->want & 0xFF))) return DIENUM_CONTINUE;
    x = *d; x.dwSize = sizeof x; x.dwDevType = t;
    return ((LPDIENUMDEVICESCALLBACKW)c->cb)(&x, c->ref);
}

static HRESULT enum8(BOOL wide, DWORD devType, void *cb, LPVOID ref, DWORD flags) {
    void *di8 = NULL; HRESULT hr; Ctx c;
    if (!cb) return DIERR_INVALIDPARAM;
    if (!g_di8create || FAILED(g_di8create(g_self, 0x0800, wide ? &IID_IDirectInput8W : &IID_IDirectInput8A, &di8, NULL)))
        return E_FAIL;
    c.cb = cb; c.ref = ref; c.want = devType; c.wide = wide;
    flags &= (DIEDFL_ATTACHEDONLY | DIEDFL_FORCEFEEDBACK);
    if (wide) hr = IDirectInput8_EnumDevices((LPDIRECTINPUT8W)di8, DI8DEVCLASS_ALL, (LPDIENUMDEVICESCALLBACKW)relayW, &c, flags);
    else      hr = IDirectInput8_EnumDevices((LPDIRECTINPUT8A)di8, DI8DEVCLASS_ALL, (LPDIENUMDEVICESCALLBACKA)relayA, &c, flags);
    ((IUnknown*)di8)->lpVtbl->Release((IUnknown*)di8);
    return hr;
}

static HRESULT WINAPI hookEnumA(void *self, DWORD t, void *cb, LPVOID ref, DWORD f) {
    HRESULT hr = enum8(FALSE, t, cb, ref, f);
    return hr == E_FAIL ? g_origEnumA(self, t, cb, ref, f) : hr;
}
static HRESULT WINAPI hookEnumW(void *self, DWORD t, void *cb, LPVOID ref, DWORD f) {
    HRESULT hr = enum8(TRUE, t, cb, ref, f);
    return hr == E_FAIL ? g_origEnumW(self, t, cb, ref, f) : hr;
}

/* EnumDevices is vtable slot 4 (QueryInterface, AddRef, Release, CreateDevice, EnumDevices)
   in IDirectInput, IDirectInput2 and IDirectInput7. Patch the shared vtables once. */
static void patchSlot(void *obj, BOOL wide) {
    void **vt = *(void***)obj; DWORD old;
    if (vt[4] == (void*)hookEnumA || vt[4] == (void*)hookEnumW) return;
    if (wide) { if (!g_origEnumW) g_origEnumW = (PFN_Enum)vt[4]; }
    else      { if (!g_origEnumA) g_origEnumA = (PFN_Enum)vt[4]; }
    if (VirtualProtect(&vt[4], sizeof(void*), PAGE_EXECUTE_READWRITE, &old)) {
        vt[4] = wide ? (void*)hookEnumW : (void*)hookEnumA;
        VirtualProtect(&vt[4], sizeof(void*), old, &old);
    }
}

/* Switches set by the patcher under HKCU\Software\Tyr\Sacrifice Community Patch; a missing value means on. */
static BOOL setting(const char *name) {
    DWORD v = 1, size = sizeof v;
    if (RegGetValueA(HKEY_CURRENT_USER, "Software\\Tyr\\Sacrifice Community Patch", name, RRF_RT_REG_DWORD, NULL, &v, &size) != ERROR_SUCCESS)
        return TRUE;
    return v != 0;
}

/* True if the main module is Sacrifice.exe at 0x400000 and the bytes at `site` are exactly `expect`. */
static BOOL exeMatches(const BYTE *site, const BYTE *expect, size_t len) {
    MEMORY_BASIC_INFORMATION mbi; char exe[MAX_PATH]; size_t n;
    if ((ULONG_PTR)GetModuleHandleA(NULL) != 0x00400000) return FALSE;
    n = GetModuleFileNameA(NULL, exe, MAX_PATH);
    if (n < 13 || lstrcmpiA(exe + n - 13, "Sacrifice.exe") != 0) return FALSE;
    if (!VirtualQuery(site, &mbi, sizeof mbi) || mbi.State != MEM_COMMIT) return FALSE;
    if ((const BYTE*)mbi.BaseAddress + mbi.RegionSize < site + len) return FALSE;
    return memcmp(site, expect, len) == 0;
}

/* Copy `repl` over `site` if exeMatches. */
static BOOL patchExe(BYTE *site, const BYTE *expect, const BYTE *repl, size_t len) {
    DWORD old;
    if (!exeMatches(site, expect, len)) return FALSE;
    if (!VirtualProtect(site, len, PAGE_EXECUTE_READWRITE, &old)) return FALSE;
    memcpy(site, repl, len);
    VirtualProtect(site, len, old, &old);
    FlushInstructionCache(GetCurrentProcess(), site, len);
    return TRUE;
}

/* Widescreen resolutions in the game's options: the list skips modes wider than 1.4:1. Sacrifice.exe is
   decrypted in memory by the time it calls DirectInputCreate, so the check is removed there, and only if
   every byte around it is exactly as expected. */
static void patchOptionsModes(void) {
    static const BYTE expect[] = { 0xDC,0x15,0xF8,0xF7,0x4B,0x00, 0xDF,0xE0, 0xF6,0xC4,0x01, 0x74,0x5F,
                                   0xDC,0x1D,0xF0,0xF7,0x4B,0x00, 0xDF,0xE0, 0xF6,0xC4,0x41, 0x75,0x54 };
    BYTE repl[sizeof expect];
    memcpy(repl, expect, sizeof expect);
    repl[11] = 0x90; repl[12] = 0x90;   /* drop the upper limit (je skip) */
    patchExe((BYTE*)0x0040D7E3, expect, repl, sizeof expect);
}

/* Menus at the game's resolution. At start the game opens the screen at 640x480, 16 bits, and the front end
   (0x40FD4C) asks for 640x480, 16 bits again, so loading a game switches to the saved resolution. Here the
   front end asks for the saved mode (0x4DC1BC width, 0x4DC1C0 height, 0x4DC1C8 bits) instead, through the
   game's own mode-change function (0x40B1D0), so the switch happens once, before the main menu. With no saved
   mode it asks for 640x480, 16 bits as before. */
__declspec(naked) static void menuModeStub(void) {
    __asm {
        push 0
        push 0xFFFFFFFF
        mov eax, dword ptr ds:[0x4DC1BC]
        test eax, eax
        jz original
        mov eax, dword ptr ds:[0x4DC1C0]
        test eax, eax
        jz original
        push dword ptr ds:[0x4DC1C8]
        push 1
        push dword ptr ds:[0x4DC1C0]
        push dword ptr ds:[0x4DC1BC]
        jmp call_it
    original:
        push 16
        push 1
        push 480
        push 640
    call_it:
        mov eax, 0x0040B1D0
        call eax
        push 0x0040FD63
        ret
    }
}

static void patchMenuMode(void) {
    static const BYTE expect[] = { 0x6A,0x00, 0x6A,0xFF, 0x6A,0x10, 0x6A,0x01, 0x68,0xE0,0x01,0x00,0x00, 0x68,0x80,0x02,0x00,0x00, 0xE8,0x6D,0xB4,0xFF,0xFF };
    BYTE repl[sizeof expect];
    BYTE *site = (BYTE*)0x0040FD4C;
    LONG rel = (LONG)((BYTE*)menuModeStub - (site + 5));
    memset(repl, 0x90, sizeof repl);
    repl[0] = 0xE9; memcpy(repl + 1, &rel, 4);
    patchExe(site, expect, repl, sizeof expect);
}

/* The game opens the screen before it calls DirectInputCreate, so the screen-mode patches must go in
   earlier. When this DLL loads, the game's calls into share.dll's settings readers (SRegRead,
   SRegReadDword) are routed through the wrappers below. The game reads its settings after its code is
   decrypted and before it opens the screen; the first such read applies the patches once, and every
   call is passed on unchanged. */
typedef int (__stdcall *PFN_SRegRead)(const char*, const char*, void*, unsigned long*, unsigned long*);
typedef int (__stdcall *PFN_SRegReadDword)(const char*, const char*, int);
static PFN_SRegRead g_sregRead;
static PFN_SRegReadDword g_sregReadDword;
static LONG g_early;

static void earlyPatches(void) {
    if (InterlockedExchange(&g_early, 1)) return;
    if (setting("OptionsWidescreen")) patchOptionsModes();
    if (setting("MenuResolution")) patchMenuMode();
}
static int __stdcall hookSRegRead(const char *a, const char *b, void *c, unsigned long *d, unsigned long *e) {
    earlyPatches(); return g_sregRead(a, b, c, d, e);
}
static int __stdcall hookSRegReadDword(const char *a, const char *b, int c) {
    earlyPatches(); return g_sregReadDword(a, b, c);
}

/* Point the exe's import entries for share.dll's settings readers at the wrappers. */
static void hookSettingsReads(void) {
    BYTE *base = (BYTE*)GetModuleHandleA(NULL);
    IMAGE_DOS_HEADER *dos = (IMAGE_DOS_HEADER*)base;
    IMAGE_NT_HEADERS32 *nt; IMAGE_IMPORT_DESCRIPTOR *imp; HMODULE share;
    char exe[MAX_PATH]; size_t n;
    if ((ULONG_PTR)base != 0x00400000 || dos->e_magic != IMAGE_DOS_SIGNATURE) return;
    n = GetModuleFileNameA(NULL, exe, MAX_PATH);
    if (n < 13 || lstrcmpiA(exe + n - 13, "Sacrifice.exe") != 0) return;
    nt = (IMAGE_NT_HEADERS32*)(base + dos->e_lfanew);
    if (nt->Signature != IMAGE_NT_SIGNATURE || !nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress) return;
    share = GetModuleHandleA("share.dll");
    if (!share) return;
    g_sregRead = (PFN_SRegRead)GetProcAddress(share, "?SRegRead@@YGHPBD0PAXPAK2@Z");
    g_sregReadDword = (PFN_SRegReadDword)GetProcAddress(share, "?SRegReadDword@@YGHPBD0H@Z");
    if (!g_sregRead || !g_sregReadDword) return;
    for (imp = (IMAGE_IMPORT_DESCRIPTOR*)(base + nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress); imp->Name; imp++) {
        IMAGE_THUNK_DATA32 *iat;
        if (lstrcmpiA((char*)(base + imp->Name), "share.dll") != 0) continue;
        for (iat = (IMAGE_THUNK_DATA32*)(base + imp->FirstThunk); iat->u1.Function; iat++) {
            void *target = NULL; DWORD old;
            if (iat->u1.Function == (DWORD)(ULONG_PTR)g_sregRead) target = (void*)hookSRegRead;
            else if (iat->u1.Function == (DWORD)(ULONG_PTR)g_sregReadDword) target = (void*)hookSRegReadDword;
            if (target && VirtualProtect(&iat->u1.Function, 4, PAGE_READWRITE, &old)) {
                iat->u1.Function = (DWORD)(ULONG_PTR)target;
                VirtualProtect(&iat->u1.Function, 4, old, &old);
            }
        }
    }
}

static void patchAll(HINSTANCE inst) {
    static const GUID *ids[6] = { &IID_DI_A, &IID_DI2_A, &IID_DI7_A, &IID_DI_W, &IID_DI2_W, &IID_DI7_W };
    int i; void *o;
    if (InterlockedExchange(&g_patched, 1)) return;
    earlyPatches();   /* in case the settings wrappers were not installed */
    if (!setting("InputFix")) return;
    for (i = 0; i < 6; i++) {
        o = NULL;
        if (g_createEx && SUCCEEDED(g_createEx(inst, 0x0700, ids[i], &o, NULL)) && o) {
            patchSlot(o, i >= 3);
            ((IUnknown*)o)->lpVtbl->Release((IUnknown*)o);
        }
    }
}

HRESULT WINAPI DirectInputCreateA(HINSTANCE h, DWORD v, LPVOID *out, LPUNKNOWN outer) {
    load(); if (!g_createA) return E_FAIL; patchAll(h); return g_createA(h, v, out, outer);
}
HRESULT WINAPI DirectInputCreateW(HINSTANCE h, DWORD v, LPVOID *out, LPUNKNOWN outer) {
    load(); if (!g_createW) return E_FAIL; patchAll(h); return g_createW(h, v, out, outer);
}
HRESULT WINAPI DirectInputCreateEx(HINSTANCE h, DWORD v, REFIID r, LPVOID *out, LPUNKNOWN outer) {
    load(); if (!g_createEx) return E_FAIL; patchAll(h); return g_createEx(h, v, r, out, outer);
}
HRESULT WINAPI DllCanUnloadNow(void) { return S_FALSE; }
HRESULT WINAPI DllGetClassObject(REFCLSID c, REFIID r, LPVOID *o) {
    load(); return g_getClassObject ? ((HRESULT (WINAPI*)(REFCLSID, REFIID, LPVOID*))g_getClassObject)(c, r, o) : CLASS_E_CLASSNOTAVAILABLE;
}
HRESULT WINAPI DllRegisterServer(void) { load(); return g_register ? ((HRESULT (WINAPI*)(void))g_register)() : E_FAIL; }
HRESULT WINAPI DllUnregisterServer(void) { load(); return g_unregister ? ((HRESULT (WINAPI*)(void))g_unregister)() : E_FAIL; }

BOOL WINAPI DllMain(HINSTANCE h, DWORD reason, LPVOID r) {
    if (reason == DLL_PROCESS_ATTACH) { g_self = h; DisableThreadLibraryCalls(h); hookSettingsReads(); }
    return TRUE;
}
