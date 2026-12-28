cmake_minimum_required(VERSION 3.22.1)
project(starry CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# Dobby asks for CMake policies that CMake 4 no longer accepts.
set(CMAKE_POLICY_VERSION_MINIMUM 3.5)
set(Plugin.SymbolResolver OFF CACHE BOOL "" FORCE)
add_subdirectory(${CMAKE_CURRENT_SOURCE_DIR}/../../../../third_party/dobby dobby EXCLUDE_FROM_ALL)
# Two Dobby headers include each other and only compile on Android when this one comes first.
target_compile_options(dobby_static PRIVATE
        "$<$<COMPILE_LANGUAGE:CXX>:SHELL:-include dobby/common.h>")

add_library(starry SHARED bootstrap.cpp dotnet.cpp hooks.cpp menu.cpp)
target_compile_options(starry PRIVATE -Wall -Wextra -fvisibility=hidden)
target_link_libraries(starry PRIVATE dobby_static log)
target_link_options(starry PRIVATE -Wl,--exclude-libs,ALL)
