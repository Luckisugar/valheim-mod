#include "log.h"

#include <windows.h>

#include <cstdio>
#include <share.h>

namespace valheim {
namespace {

FILE* g_file = nullptr;

}

// Log sits next to valheim.exe, not next to the dll. GetModuleFileName(null)
// is the process. The managed assembly is loaded from memory, so it has no
// Location of its own and writes through the same path.
void log_open() {
	if (g_file) {
		return;
	}
	wchar_t path[MAX_PATH] = {};
	DWORD n = GetModuleFileNameW(nullptr, path, MAX_PATH);
	if (n == 0 || n >= MAX_PATH) {
		return;
	}
	wchar_t* slash = path + n;
	while (slash > path && *slash != L'\\' && *slash != L'/') {
		--slash;
	}
	if (slash > path) {
		*slash = 0;
	}
	wchar_t file[MAX_PATH] = {};
	_snwprintf(file, MAX_PATH, L"%s\\valheim-mod.log", path);
	// Share the file so the managed logger can append while this handle stays open.
	g_file = _wfsopen(file, L"a", _SH_DENYNO);
}

void log_line(const char* text) {
	if (!g_file || !text) {
		return;
	}
	SYSTEMTIME time = {};
	GetLocalTime(&time);
	std::fprintf(g_file, "[%02u:%02u:%02u] %s\n", time.wHour, time.wMinute, time.wSecond, text);
	std::fflush(g_file);
}

void log_close() {
	if (!g_file) {
		return;
	}
	std::fclose(g_file);
	g_file = nullptr;
}

}
