#include "pch.h"
#include "WindowPlacement.h"

static BOOL CALLBACK workerW_EnumWindowsProc(HWND hwnd, LPARAM lParam)  {
	if (!FindWindowEx(hwnd, NULL, L"SHELLDLL_DefView", NULL)) {
		return TRUE;
	}
	// If code executes beyond this point, the given HWND will be program manager
	HWND* input = (HWND*)lParam;
	*input = FindWindowEx(hwnd, NULL, L"WorkerW", NULL);
	// At this point, if *input != NULL workerW has been found
	return FALSE;
}

static void pushStyleChanges(HWND hwnd) {
	SetWindowPos(hwnd, NULL, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_FRAMECHANGED);
}

BYTE place_window(int *win) {
	HWND window = (HWND)win;
#pragma region workerW initialization
	// Find program manager
	HWND progman = FindWindowA("Progman", NULL);
	if (!progman) { return (BYTE)false; }

	// Create workerW window
	HWND workerW = NULL;
	if (!EnumWindows(workerW_EnumWindowsProc, (LPARAM)&workerW) || !workerW) {
		// workerW not found. Attempting to initialize workerW
		SendMessage(progman, 0x052C, (WPARAM)0xD, (LPARAM)0);
		SendMessage(progman, 0x052C, (WPARAM)0xD, (LPARAM)1);
		EnumWindows(workerW_EnumWindowsProc, (LPARAM)&workerW);
	}
	if (!workerW) { return (BYTE)false; }
#pragma endregion

	LONG_PTR ex_style = GetWindowLongPtr(window, GWL_EXSTYLE);
	// if window does not have WS_EX_NOREDIRECTIONBITMAP applied, apply the style
	// TEST: not sure if this is necessary since WinUI uses composition
	if (ex_style != (ex_style | WS_EX_NOREDIRECTIONBITMAP)) {
		SetWindowLongPtr(window, GWL_EXSTYLE, ex_style | WS_EX_NOREDIRECTIONBITMAP);
		pushStyleChanges(window);
	}

	// If window has the layered attribute, change the default opacity to 100%
	// TEST: I low key have no clue if this is necessary. It might actually be a hindrance if anyone wants to make see through stuff?
	if (ex_style != (ex_style | WS_EX_LAYERED)) {
		SetLayeredWindowAttributes(window, 0, 255, LWA_ALPHA);
	}

	// Place the window under workerW 
	SetParent(window, workerW);
	// TEST: there may need to be a repositioning call here with SetWindowPos(...)
	SetWindowPos(window, NULL, -8, -9, 1920, 1080, SWP_NOZORDER | SWP_NOSIZE);
	ShowWindow(window, SW_SHOW);
	return (BYTE)true;
}

BYTE reset_window(int* win, int* parent) {
	HWND window = (HWND)win;
	if (SetParent(window, (HWND)parent) == NULL) {
		return (BYTE)false;
	}
	ShowWindow(window, SW_HIDE);
	return (BYTE)true;
}