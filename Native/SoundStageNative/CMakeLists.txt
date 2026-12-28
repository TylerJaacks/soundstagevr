# Builds the SoundStage native DSP library for non-Windows targets (Android arm64 for Steam Frame).
cmake_minimum_required(VERSION 3.18)
project(SoundStageNative CXX)
add_library(SoundStageNative SHARED main.cpp Filter.cpp)
target_compile_options(SoundStageNative PRIVATE -O2 -fvisibility=hidden)
target_link_options(SoundStageNative PRIVATE -Wl,-z,max-page-size=16384)
