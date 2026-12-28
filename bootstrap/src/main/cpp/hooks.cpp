// Called from C#, so mods hook the game through the same library as the bootstrap.
#include <dobby.h>
#include <sys/mman.h>

#include <cinttypes>
#include <cstdio>
#include <mutex>
#include <vector>

#include "log.h"

#define EXPORT extern "C" __attribute__((visibility("default")))

namespace {

// A function can be as short as one instruction, so a hook may only replace one. That instruction can
// jump 128 MB at most, which means the code it jumps to needs memory close to the function.
constexpr uintptr_t kJumpRange = 128u << 20;
constexpr size_t kArenaSize = 64u << 10;

struct Arena {
    uintptr_t start;
    size_t used;
};

std::mutex mutex;
std::vector<Arena> arenas;

bool in_range(uintptr_t arena, uintptr_t target) {
    return arena > target ? arena + kArenaSize - target < kJumpRange : target - arena < kJumpRange;
}

/// Reserves the first free gap in the address space that the target can jump to.
bool add_arena(uintptr_t target) {
    FILE *maps = fopen("/proc/self/maps", "re");
    if (maps == nullptr) {
        return false;
    }
    bool added = false;
    uintptr_t previous_end = 0;
    char line[1024];
    while (!added && fgets(line, sizeof line, maps) != nullptr) {
        uintptr_t start, end;
        if (sscanf(line, "%" SCNxPTR "-%" SCNxPTR, &start, &end) != 2) {
            continue;
        }
        // A gap can be far bigger than the jump range, so try both of its ends.
        for (const uintptr_t candidate : {start - kArenaSize, previous_end}) {
            if (previous_end == 0 || start - previous_end < kArenaSize || !in_range(candidate, target)) {
                continue;
            }
            void *memory = mmap(reinterpret_cast<void *>(candidate), kArenaSize, PROT_READ | PROT_EXEC,
                                MAP_PRIVATE | MAP_ANONYMOUS | MAP_FIXED_NOREPLACE, -1, 0);
            if (memory != MAP_FAILED) {
                arenas.push_back({candidate, 0});
                added = true;
                break;
            }
        }
        previous_end = end;
    }
    fclose(maps);
    return added;
}

Arena *arena_near(uintptr_t target, size_t size) {
    for (Arena &arena : arenas) {
        if (arena.used + size <= kArenaSize && in_range(arena.start, target)) {
            return &arena;
        }
    }
    return nullptr;
}

addr_t allocate_near(uint32_t size, addr_t target, size_t) {
    Arena *arena = arena_near(target, size);
    const addr_t result = arena->start + arena->used;
    arena->used += (size + 15) & ~15u;
    return result;
}

}  // namespace

EXPORT int starry_hook(void *target, void *replacement, void **original) {
    constexpr size_t kJumpSize = 16;
    constexpr int kNoMemoryNearby = -100;
    const std::lock_guard lock(mutex);
    dobby_set_options(true, allocate_near);
    // Checked first, because Dobby would otherwise overwrite more than one instruction.
    const auto address = reinterpret_cast<uintptr_t>(target);
    if (arena_near(address, kJumpSize) == nullptr && !add_arena(address)) {
        LOG(ERROR, "[hook] no free memory near %p", target);
        return kNoMemoryNearby;
    }
    return DobbyHook(target, replacement, original);
}

EXPORT int starry_unhook(void *target) {
    const std::lock_guard lock(mutex);
    return DobbyDestroy(target);
}
