#include <android/log.h>
#include <dlfcn.h>
#include <dobby.h>
#include <jni.h>

#define LOG(priority, ...) __android_log_print(ANDROID_LOG_##priority, "StarryLoader", __VA_ARGS__)

namespace {

using Il2CppInit = int (*)(const char *domain_name);

Il2CppInit original_il2cpp_init;

int on_il2cpp_init(const char *domain_name) {
    LOG(INFO, "[il2cpp-init] starting, domain \"%s\"", domain_name);
    const int result = original_il2cpp_init(domain_name);
    LOG(INFO, "[il2cpp-init] finished, result %d", result);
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

}  // namespace

extern "C" JNIEXPORT jint JNI_OnLoad(JavaVM *, void *) {
    LOG(INFO, "[bootstrap] native library loaded");
    hook_il2cpp_init();
    return JNI_VERSION_1_6;
}
