#include <jni.h>

#include <string>

#include "dotnet.h"

static std::string to_string(JNIEnv *env, jstring text) {
    const char *chars = env->GetStringUTFChars(text, nullptr);
    std::string result = chars;
    env->ReleaseStringUTFChars(text, chars);
    return result;
}

extern "C" JNIEXPORT void JNICALL Java_starry_installer_GeneratorService_generate(JNIEnv *env, jobject, jstring managed,
                                                                                  jstring native, jstring data) {
    start_dotnet({to_string(env, managed), to_string(env, native), to_string(env, data)}, "StarryLoader.Generator");
}
