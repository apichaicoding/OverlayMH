
#pragma once

#ifdef JOANHUNTER_NATIVE_EXPORTS
#define JOANHUNTER_API __declspec(dllexport)
#else
#define JOANHUNTER_API __declspec(dllimport)
#endif

#ifdef __cplusplus
extern "C" {
#endif

// Starts the JoanHunter Native runtime.
// Returns 1 on success, 0 on failure.
JOANHUNTER_API int __cdecl JoanHunter_Start();

// Stops the JoanHunter Native runtime.
JOANHUNTER_API void __cdecl JoanHunter_Stop();

// Returns the current runtime status.
// 0 = Stopped
// 1 = Running
JOANHUNTER_API int __cdecl JoanHunter_GetStatus();

// Returns the Native API version.
JOANHUNTER_API unsigned int __cdecl JoanHunter_GetVersion();

#ifdef __cplusplus
}
#endif
