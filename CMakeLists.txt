# One dll. build.ps1 writes embedded_mod.cpp, which is the ILRepack'd
# managed assembly as a byte array. Don't ship 0Harmony.dll beside it.
cmake_minimum_required(VERSION 3.20)
project(valheim_mod LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

add_library(valheim_mod SHARED
	src/dllmain.cpp
	src/log.cpp
	src/mono_host.cpp
	${CMAKE_BINARY_DIR}/embedded_mod.cpp
)

target_include_directories(valheim_mod PRIVATE src)
set_target_properties(valheim_mod PROPERTIES
	PREFIX ""
	OUTPUT_NAME "valheim_mod"
)

if(MINGW)
	target_link_options(valheim_mod PRIVATE -static -static-libgcc -static-libstdc++)
endif()
