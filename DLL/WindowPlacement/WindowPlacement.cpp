#include "pch.h"
#include "WindowPlacement.h"

static BOOL CALLBACK workerW_EnumWindowsProc(HWND hwnd, LPARAM lParam)  {
	if (!FindWindowEx(hwnd, NULL, L"SHELLDLL_DefView", NULL)) {
		return TRUE;
	}
	// Search top-level siblings after the window hosting the desktop icons.
	HWND* input = (HWND*)lParam;
	HWND workerW = FindWindowEx(NULL, hwnd, L"WorkerW", NULL);
	// Some Explorer layouts place WorkerW inside the icon host (Progman).
	if (!workerW) {
		workerW = FindWindowEx(hwnd, NULL, L"WorkerW", NULL);
	}
	if (!workerW) {
		return TRUE;
	}
	*input = workerW;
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
	// The callback deliberately stops enumeration when it captures WorkerW.
	EnumWindows(workerW_EnumWindowsProc, (LPARAM)&workerW);
	if (!workerW) {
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

	// Configure a borderless child before reparenting. Preserve other styles,
	// including the clipping flags used by the window's rendering hierarchy.
	LONG_PTR style = GetWindowLongPtr(window, GWL_STYLE);
	style = (style | WS_CHILD) & ~(static_cast<LONG_PTR>(WS_POPUP) |
		WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
	SetWindowLongPtr(window, GWL_STYLE, style);

	// Place the window under workerW and recalculate its nonclient area.
	SetParent(window, workerW);
	// Use the render size without the caller's former nonclient-frame padding.
	SetWindowPos(window, NULL, 0, 0, 1920, 1080, SWP_NOZORDER | SWP_FRAMECHANGED);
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
