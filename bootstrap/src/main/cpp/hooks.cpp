// Called from C#, so mods hook the game through the same library as the bootstrap.
#include <dobby.h>

#define EXPORT extern "C" __attribute__((visibility("default")))

EXPORT int starry_hook(void *target, void *replacement, void **original) {
    return DobbyHook(target, replacement, original);
}

EXPORT int starry_unhook(void *target) {
    return DobbyDestroy(target);
}
