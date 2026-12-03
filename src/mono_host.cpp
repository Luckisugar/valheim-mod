#include "log.h"

#include <windows.h>

#include <string>
#include <type_traits>

// These have to live at file scope. embedded_mod.cpp defines them in the
// global namespace. Putting the extern inside the anonymous namespace made
// the linker look for valheim::(anonymous)::g_mod_bytes.
extern const unsigned char g_mod_bytes[];
extern const unsigned int g_mod_size;

namespace valheim {
namespace {

using MonoDomain = void;
using MonoAssembly = void;
using MonoImage = void;
using MonoClass = void;
using MonoMethod = void;
using MonoObject = void;

using get_root_domain_fn = MonoDomain* (*)();
using thread_attach_fn = void (*)(MonoDomain*);
using image_open_from_data_fn = MonoImage* (*)(char*, unsigned int, int, int*, int, const char*);
using assembly_load_from_fn = MonoAssembly* (*)(MonoImage*, const char*, int*, int);
using assembly_get_image_fn = MonoImage* (*)(MonoAssembly*);
using class_from_name_fn = MonoClass* (*)(MonoImage*, const char*, const char*);
using method_from_name_fn = MonoMethod* (*)(MonoClass*, const char*, int);
using runtime_invoke_fn = MonoObject* (*)(MonoMethod*, void*, void**, MonoObject**);
using object_unbox_fn = void* (*)(MonoObject*);
using object_get_class_fn = MonoClass* (*)(MonoObject*);
using class_get_name_fn = const char* (*)(MonoClass*);

HMODULE g_self = nullptr;
HWND g_window = nullptr;
UINT_PTR g_timer = 0;
get_root_domain_fn mono_get_root_domain = nullptr;
thread_attach_fn mono_thread_attach = nullptr;
image_open_from_data_fn mono_image_open_from_data_with_name = nullptr;
assembly_load_from_fn mono_assembly_load_from_full = nullptr;
assembly_get_image_fn mono_assembly_get_image = nullptr;
class_from_name_fn mono_class_from_name = nullptr;
method_from_name_fn mono_class_get_method_from_name = nullptr;
runtime_invoke_fn mono_runtime_invoke = nullptr;
object_unbox_fn mono_object_unbox = nullptr;
object_get_class_fn mono_object_get_class = nullptr;
class_get_name_fn mono_class_get_name = nullptr;
MonoMethod* g_tick = nullptr;
bool g_ready = false;
bool g_unloading = false;

std::string WideToUtf8(const std::wstring& text) {
	if (text.empty()) {
		return {};
	}
	int n = WideCharToMultiByte(CP_UTF8, 0, text.c_str(), -1, nullptr, 0, nullptr, nullptr);
	if (n <= 0) {
		return {};
	}
	std::string out(static_cast<size_t>(n), '\0');
	WideCharToMultiByte(CP_UTF8, 0, text.c_str(), -1, out.data(), n, nullptr, nullptr);
	if (!out.empty() && out.back() == '\0') {
		out.pop_back();
	}
	return out;
}

std::wstring ModuleDir() {
	wchar_t path[MAX_PATH] = {};
	DWORD n = GetModuleFileNameW(g_self, path, MAX_PATH);
	if (n == 0 || n >= MAX_PATH) {
		return L"";
	}
	std::wstring full(path, n);
	auto slash = full.find_last_of(L"\\/");
	if (slash == std::wstring::npos) {
		return L"";
	}
	return full.substr(0, slash);
}

bool ResolveMono(HMODULE mono) {
	auto load = [&](auto& fn, const char* name) {
		fn = reinterpret_cast<std::decay_t<decltype(fn)>>(GetProcAddress(mono, name));
		return fn != nullptr;
	};
	return load(mono_get_root_domain, "mono_get_root_domain")
		&& load(mono_thread_attach, "mono_thread_attach")
		&& load(mono_image_open_from_data_with_name, "mono_image_open_from_data_with_name")
		&& load(mono_assembly_load_from_full, "mono_assembly_load_from_full")
		&& load(mono_assembly_get_image, "mono_assembly_get_image")
		&& load(mono_class_from_name, "mono_class_from_name")
		&& load(mono_class_get_method_from_name, "mono_class_get_method_from_name")
		&& load(mono_runtime_invoke, "mono_runtime_invoke")
		&& load(mono_object_unbox, "mono_object_unbox")
		&& load(mono_object_get_class, "mono_object_get_class")
		&& load(mono_class_get_name, "mono_class_get_name");
}

void LogException(MonoObject* exc) {
	if (!exc || !mono_object_get_class || !mono_class_get_name) {
		log_line("managed call failed");
		return;
	}
	const char* name = mono_class_get_name(mono_object_get_class(exc));
	log_line(name ? name : "managed exception");
}

bool Invoke(MonoMethod* method) {
	MonoObject* exc = nullptr;
	mono_runtime_invoke(method, nullptr, nullptr, &exc);
	if (exc) {
		LogException(exc);
		return false;
	}
	return true;
}

// Tick returns 1 after features are off and Harmony is unpatched.
// The box is a 4-byte int. Do not free the DLL on anything else.
int InvokeCode(MonoMethod* method) {
	MonoObject* exc = nullptr;
	MonoObject* result = mono_runtime_invoke(method, nullptr, nullptr, &exc);
	if (exc) {
		LogException(exc);
		return 0;
	}
	if (!result || !mono_object_unbox) {
		return 0;
	}
	return *reinterpret_cast<int*>(mono_object_unbox(result));
}

DWORD WINAPI UnloadThread(LPVOID) {
	Sleep(200);
	log_line("freeing valheim_mod");
	FreeLibraryAndExitThread(g_self, 0);
	return 0;
}

void ArmUnload() {
	if (g_unloading) {
		return;
	}
	g_unloading = true;
	g_tick = nullptr;
	if (g_timer && g_window) {
		KillTimer(g_window, g_timer);
		g_timer = 0;
	}
	HANDLE thread = CreateThread(nullptr, 0, UnloadThread, nullptr, 0, nullptr);
	if (thread) {
		CloseHandle(thread);
		log_line("unload armed");
		return;
	}
	log_line("unload thread failed");
}

// The menu assembly is stored as g_mod_bytes. HarmonyX stays the copy
// BepInEx already loaded. need_copy is 0. status has to come back 0 or
// the image is garbage and Tick must not run.
bool BootManaged() {
	HMODULE mono = GetModuleHandleA("mono-2.0-bdwgc.dll");
	if (!mono) {
		mono = GetModuleHandleA("mono-2.0-sgen.dll");
	}
	if (!mono || !ResolveMono(mono)) {
		log_line("mono exports missing");
		return false;
	}
	auto domain = mono_get_root_domain();
	mono_thread_attach(domain);
	int status = 0;
	auto image = mono_image_open_from_data_with_name(
		reinterpret_cast<char*>(const_cast<unsigned char*>(g_mod_bytes)),
		g_mod_size,
		0,
		&status,
		0,
		"valheim_mod_managed.dll");
	if (!image || status != 0) {
		log_line("embedded mod image failed");
		return false;
	}
	status = 0;
	auto assembly = mono_assembly_load_from_full(image, "valheim_mod_managed.dll", &status, 0);
	if (!assembly || status != 0) {
		log_line("embedded mod assembly failed");
		return false;
	}
	image = mono_assembly_get_image(assembly);
	auto klass = mono_class_from_name(image, "", "ValheimMod");
	if (!klass) {
		log_line("ValheimMod class missing");
		return false;
	}
	auto init = mono_class_get_method_from_name(klass, "Init", 0);
	g_tick = mono_class_get_method_from_name(klass, "Tick", 0);
	if (!init || !g_tick) {
		log_line("Init or Tick missing");
		return false;
	}
	if (!Invoke(init)) {
		return false;
	}
	log_line("managed mod initialized");
	return true;
}

// A WH_CALLWNDPROC hook never fired. Valheim pumps with PeekMessage and
// DispatchMessage, so the hook sat there and the log stopped at
// "waiting on the game thread". SetTimer on UnityWndClass runs on that
// same thread, which is what mono_runtime_invoke wants. 50ms is enough
// for the cheats and does not need an Update MonoBehaviour.
void CALLBACK TimerProc(HWND, UINT, UINT_PTR, DWORD) {
	if (!g_ready) {
		g_ready = BootManaged();
		if (!g_ready) {
			g_ready = true;
			g_tick = nullptr;
			log_line("managed boot failed");
		}
	}
	if (g_tick) {
		if (InvokeCode(g_tick) != 0) {
			ArmUnload();
		}
	}
}

DWORD WINAPI BootThread(LPVOID) {
	for (int i = 0; i < 120; ++i) {
		HWND window = FindWindowA("UnityWndClass", nullptr);
		if (window && GetModuleHandleA("mono-2.0-bdwgc.dll")) {
			g_window = window;
			// Timer id 1 is ours. mono_host_stop kills it. Don't boot on this
			// thread. The window thread is the one that owns the timer.
			g_timer = SetTimer(window, 1, 50, TimerProc);
			if (g_timer) {
				log_line("game timer armed");
				return 0;
			}
			log_line("game timer failed");
			return 1;
		}
		Sleep(500);
	}
	log_line("game window or mono was not ready");
	return 1;
}

}

void mono_host_start(HMODULE self) {
	g_self = self;
	HANDLE thread = CreateThread(nullptr, 0, BootThread, nullptr, 0, nullptr);
	if (thread) {
		CloseHandle(thread);
	}
}

void mono_host_stop() {
	if (g_timer && g_window) {
		KillTimer(g_window, g_timer);
		g_timer = 0;
	}
}

}
