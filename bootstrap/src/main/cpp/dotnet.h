#pragma once

#include <string>

struct Directories {
    std::string managed;
    std::string native;
    /// Where the player's files go. Reachable from a PC.
    std::string data;
};

/// Starts the .NET runtime and calls the managed entry point. Logs and returns on failure, so the
/// game goes on without mods.
void start_dotnet(const Directories &directories);
