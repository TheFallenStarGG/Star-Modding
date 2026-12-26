cmake_minimum_required(VERSION 3.22.1)
project(starhost C)
add_library(starhost SHARED host.c)

add_library(portaudio SHARED portaudio.c)
target_link_libraries(portaudio aaudio)

include(FetchContent)
FetchContent_Declare(rnnoise
        GIT_REPOSITORY https://android.googlesource.com/platform/external/rnnoise
        GIT_TAG android-13.0.0_r18
        GIT_SHALLOW TRUE)
FetchContent_MakeAvailable(rnnoise)
file(GLOB RNNOISE_SOURCES ${rnnoise_SOURCE_DIR}/src/*.c)
add_library(rnnoise SHARED ${RNNOISE_SOURCES})
target_include_directories(rnnoise PRIVATE ${rnnoise_SOURCE_DIR}/include ${rnnoise_SOURCE_DIR}/src)
target_link_libraries(rnnoise m)
