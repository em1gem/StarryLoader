#include <jni.h>

#include <atomic>

#include "log.h"

// Carries text between the mod menu's Android views and the managed code. Both sides use UTF-16.

namespace {

using Receive = void (*)(const jchar *message, int length);

JavaVM *vm;
jclass menu_class;
jmethodID show_method;
std::atomic<Receive> receive;

}  // namespace

extern "C" JNIEXPORT void JNICALL Java_starry_bootstrap_ModMenu_connect(JNIEnv *env, jclass type) {
    env->GetJavaVM(&vm);
    menu_class = static_cast<jclass>(env->NewGlobalRef(type));
    show_method = env->GetStaticMethodID(type, "show", "(Ljava/lang/String;)V");
}

extern "C" JNIEXPORT jboolean JNICALL Java_starry_bootstrap_ModMenu_send(JNIEnv *env, jclass, jstring message) {
    const Receive target = receive;
    if (target == nullptr) {
        return JNI_FALSE;
    }
    const jchar *text = env->GetStringChars(message, nullptr);
    target(text, env->GetStringLength(message));
    env->ReleaseStringChars(message, text);
    return JNI_TRUE;
}

extern "C" JNIEXPORT void starry_menu_connect(Receive target) {
    receive = target;
}

extern "C" JNIEXPORT void starry_menu_show(const jchar *content, int length) {
    JNIEnv *env;
    // Unity's main thread and Android's own thread, the only callers, both belong to Java already.
    if (vm == nullptr || vm->GetEnv(reinterpret_cast<void **>(&env), JNI_VERSION_1_6) != JNI_OK) {
        LOG(ERROR, "[menu] called from a thread that Java doesn't know");
        return;
    }
    jstring text = env->NewString(content, length);
    env->CallStaticVoidMethod(menu_class, show_method, text);
    env->DeleteLocalRef(text);
}
