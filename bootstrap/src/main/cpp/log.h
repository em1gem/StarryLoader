#pragma once

#include <android/log.h>

#define LOG(priority, ...) __android_log_print(ANDROID_LOG_##priority, "StarryLoader", __VA_ARGS__)
