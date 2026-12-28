#include "dotnet.h"

#include <dirent.h>
#include <dlfcn.h>
#include <stdlib.h>

#include "log.h"

namespace {

// From coreclrhost.h in dotnet/runtime.
using CoreclrInitialize = int (*)(const char *exe_path, const char *domain_name, int property_count,
                                  const char **property_keys, const char **property_values, void **host,
                                  unsigned int *domain_id);
using CoreclrCreateDelegate = int (*)(void *host, unsigned int domain_id, const char *assembly, const char *type,
                                      const char *method, void **delegate);
using CoreclrSetErrorWriter = int (*)(void (*writer)(const char *message));

using ManagedStart = int (*)();

std::string list_assemblies(const std::string &directory) {
    std::string paths;
    DIR *dir = opendir(directory.c_str());
    if (dir == nullptr) {
        return paths;
    }
    while (const dirent *entry = readdir(dir)) {
        const std::string name = entry->d_name;
        if (name.size() > 4 && name.compare(name.size() - 4, 4, ".dll") == 0) {
            paths += directory + "/" + name + ":";
        }
    }
    closedir(dir);
    return paths;
}

}  // namespace

void start_dotnet(const Directories &directories, const std::string &assembly) {
    // The debugger and profiler channels need a temporary folder that Android apps do not have.
    setenv("DOTNET_EnableDiagnostics", "0", 1);

    void *coreclr = dlopen("libcoreclr.so", RTLD_NOW);
    if (coreclr == nullptr) {
        LOG(ERROR, "[dotnet] could not open libcoreclr.so: %s", dlerror());
        return;
    }
    const auto initialize = reinterpret_cast<CoreclrInitialize>(dlsym(coreclr, "coreclr_initialize"));
    const auto create_delegate = reinterpret_cast<CoreclrCreateDelegate>(dlsym(coreclr, "coreclr_create_delegate"));
    const auto set_error_writer = reinterpret_cast<CoreclrSetErrorWriter>(dlsym(coreclr, "coreclr_set_error_writer"));
    if (initialize == nullptr || create_delegate == nullptr || set_error_writer == nullptr) {
        LOG(ERROR, "[dotnet] libcoreclr.so lacks a hosting function");
        return;
    }
    set_error_writer([](const char *message) { LOG(ERROR, "[dotnet] %s", message); });

    const std::string assemblies = list_assemblies(directories.managed);
    const char *keys[] = {
        "TRUSTED_PLATFORM_ASSEMBLIES",
        "NATIVE_DLL_SEARCH_DIRECTORIES",
        "APP_CONTEXT_BASE_DIRECTORY",
        "RUNTIME_IDENTIFIER",
        // Text formatting then does not depend on the phone's language or its ICU version.
        "System.Globalization.Invariant",
        "StarryLoader.DataDirectory",
    };
    const std::string base_dir = directories.managed + "/";
    const char *values[] = {assemblies.c_str(), directories.native.c_str(), base_dir.c_str(), "android-arm64", "true",
                            directories.data.c_str()};
    static_assert(sizeof(keys) == sizeof(values));

    LOG(INFO, "[dotnet] starting");
    void *host = nullptr;
    unsigned int domain_id = 0;
    int result = initialize((base_dir + assembly + ".dll").c_str(), "StarryLoader",
                            sizeof(keys) / sizeof(keys[0]), keys, values, &host, &domain_id);
    if (result < 0) {
        LOG(ERROR, "[dotnet] runtime did not start, error 0x%08x", result);
        return;
    }
    LOG(INFO, "[dotnet] runtime started");

    ManagedStart start = nullptr;
    result = create_delegate(host, domain_id, assembly.c_str(), (assembly + ".EntryPoint").c_str(), "Start",
                             reinterpret_cast<void **>(&start));
    if (result < 0) {
        LOG(ERROR, "[dotnet] managed entry point not found, error 0x%08x", result);
        return;
    }
    LOG(INFO, "[dotnet] managed start returned %d", start());
}
