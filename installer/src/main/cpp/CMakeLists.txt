cmake_minimum_required(VERSION 3.22.1)
project(generator CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

set(BOOTSTRAP ${CMAKE_CURRENT_SOURCE_DIR}/../../../../bootstrap/src/main/cpp)
add_library(generator SHARED generator.cpp ${BOOTSTRAP}/dotnet.cpp)
target_include_directories(generator PRIVATE ${BOOTSTRAP})
target_compile_options(generator PRIVATE -Wall -Wextra -fvisibility=hidden)
target_link_libraries(generator PRIVATE log)
