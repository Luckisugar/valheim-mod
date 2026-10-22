# valheim-mod

[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows-0078D6.svg)]()

Client-side Valheim menu. The friend who hosts can stay on the stock game. This project only loads on the joining client.

Insert opens the menu. The pages are You, Move, Craft, Items, World, and Gear. F6 toggles the mod, F7 toggles fly, and F8 spawns the item typed in the menu. Every other hotkey starts unset.

## Build

You need Windows 10 1809 or newer, CMake, Ninja, g++, and the .NET Framework C# compiler (`csc.exe`). The MinGW copy under `Downloads\pienz-build\mingw64` is picked up automatically when it is there.

Two files stay on your machine and are not in this repo, because binaries are gitignored:

- `managed\0Harmony.dll` (Lib.Harmony)
- `managed\ILRepack.exe`

```powershell
powershell -File .\build.ps1
powershell -File .\build.ps1 -PreflightOnly
```

Preflight writes `valheim-mod.log` in this folder. A failed run also writes `last-error.txt`. A warning does not stop the build. A failure does.

The output you load is `build\valheim_mod.dll`. That is the only file. Do not also load Harmony or the managed assembly beside it.

## Português

Menu do lado do cliente. Quem hospeda pode continuar no jogo original. Este projeto carrega só em quem entra.

Insert abre o menu. As páginas são You, Move, Craft, Items, World e Gear. F6 liga o mod, F7 liga o voo, F8 cria o item digitado. O resto das teclas começa sem atalho.

A compilação precisa de CMake, Ninja, g++ e do `csc.exe` do .NET Framework. `managed\0Harmony.dll` e `managed\ILRepack.exe` ficam na sua pasta e não vêm no repositório. O resultado é `build\valheim_mod.dll`. Carregue só esse arquivo.

## License

MIT. See [LICENSE](LICENSE).

[![Star History Chart](https://api.star-history.com/svg?repos=Luckisugar/valheim-mod&type=Date)](https://www.star-history.com/#Luckisugar/valheim-mod&Date)
