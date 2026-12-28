#pragma once

#include <string>

struct Directories {
    std::string managed;
    std::string native;
    /// Where the player's files go. Reachable from a PC.
    std::string data;
};

/// Starts the .NET runtime and calls the static method Start of <assembly>.EntryPoint. Logs and returns on
/// failure. A process can do this once.
void start_dotnet(const Directories &directories, const std::string &assembly);
