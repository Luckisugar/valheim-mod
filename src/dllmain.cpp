// Injected into valheim.exe. DllMain only starts a thread. Mono is not
// safe to touch from the loader lock, and the first attempt to call it
// here hung the process.
#include "log.h"

#include <windows.h>

namespace valheim {
void mono_host_start(HMODULE self);
void mono_host_stop();
}

BOOL WINAPI DllMain(HINSTANCE instance, DWORD reason, LPVOID) {
	if (reason == DLL_PROCESS_ATTACH) {
		DisableThreadLibraryCalls(instance);
		valheim::log_open();
		valheim::log_line("valheim_mod loaded.");
		valheim::mono_host_start(instance);
	} else if (reason == DLL_PROCESS_DETACH) {
		valheim::mono_host_stop();
		valheim::log_line("valheim_mod unloaded.");
		valheim::log_close();
	}
	return TRUE;
}
