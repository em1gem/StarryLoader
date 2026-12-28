#include <dlfcn.h>
#include <dobby.h>
#include <jni.h>

#include <future>
#include <optional>
#include <string>

#include "dotnet.h"
#include "log.h"

namespace {

using Il2CppInit = int (*)(const char *domain_name);

Il2CppInit original_il2cpp_init;

struct Directories {
    std::string managed;
    std::string native;
};

std::promise<std::optional<Directories>> directories;

int on_il2cpp_init(const char *domain_name) {
    LOG(INFO, "[il2cpp-init] starting, domain \"%s\"", domain_name);
    const int result = original_il2cpp_init(domain_name);
    LOG(INFO, "[il2cpp-init] finished, result %d", result);
    if (const auto dirs = directories.get_future().get()) {
        start_dotnet(dirs->managed, dirs->native);
    }
    return result;
}

void hook_il2cpp_init() {
    // Unity opens this library later and gets the same instance, with the hook already in place.
    void *il2cpp = dlopen("libil2cpp.so", RTLD_NOW);
    if (il2cpp == nullptr) {
        LOG(ERROR, "[hook] could not open libil2cpp.so: %s", dlerror());
        return;
    }
    void *target = dlsym(il2cpp, "il2cpp_init");
    if (target == nullptr) {
        LOG(ERROR, "[hook] il2cpp_init not found: %s", dlerror());
        return;
    }
    const int error = DobbyHook(target, reinterpret_cast<void *>(on_il2cpp_init),
                                reinterpret_cast<void **>(&original_il2cpp_init));
    if (error != 0) {
        LOG(ERROR, "[hook] il2cpp_init could not be hooked, error %d", error);
        return;
    }
    LOG(INFO, "[hook] il2cpp_init hooked");
}

std::string to_string(JNIEnv *env, jstring text) {
    const char *chars = env->GetStringUTFChars(text, nullptr);
    std::string result = chars;
    env->ReleaseStringUTFChars(text, chars);
    return result;
}

}  // namespace

extern "C" JNIEXPORT void JNICALL Java_starry_bootstrap_BootstrapProvider_hookEngine(JNIEnv *, jclass) {
    hook_il2cpp_init();
}

extern "C" JNIEXPORT void JNICALL Java_starry_bootstrap_BootstrapProvider_setDirectories(JNIEnv *env, jclass,
                                                                                          jstring managed,
                                                                                          jstring native) {
    if (managed == nullptr) {
        directories.set_value(std::nullopt);
    } else {
        directories.set_value(Directories{to_string(env, managed), to_string(env, native)});
    }
}
