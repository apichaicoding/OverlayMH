
#include "NativeApi.h"

#include <atomic>

namespace
{
    std::atomic<int> g_runtimeStatus{ 0 };

    constexpr unsigned int NATIVE_API_VERSION = 0x00010000;
}

int __cdecl JoanHunter_Start()
{
    // Idempotent start: starting an already-running runtime is safe.
    g_runtimeStatus.store(1, std::memory_order_release);

    return 1;
}

void __cdecl JoanHunter_Stop()
{
    g_runtimeStatus.store(0, std::memory_order_release);
}

int __cdecl JoanHunter_GetStatus()
{
    return g_runtimeStatus.load(std::memory_order_acquire);
}

unsigned int __cdecl JoanHunter_GetVersion()
{
    return NATIVE_API_VERSION;
}
