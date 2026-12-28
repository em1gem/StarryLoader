#pragma once

#include <string>

/// Starts the .NET runtime and calls the managed entry point. Logs and returns on failure, so the
/// game goes on without mods.
void start_dotnet(const std::string &managed_dir, const std::string &native_dir);
