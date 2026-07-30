#pragma once

#ifdef WINDOWPLACEMENT_EXPORTS
#define WINDOWPLACEMENT_API __declspec(dllexport)
#else
#define WINDOWPLACEMENT_API __declspec(dllimport)
#endif


#ifndef _WINDOWS_
#include <Windows.h>
#endif

extern "C" WINDOWPLACEMENT_API BYTE place_window(int* win);
extern "C" WINDOWPLACEMENT_API BYTE reset_window(int* win, int* parent);
