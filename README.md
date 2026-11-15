# TEST BRANCH
This is a testing branch of Screenshader meant specifically for feature development using agentic coding tools. If features from the testing branch make their way to main, the README will be updated to specify as such.

# Screenshader
Screenshader is a desktop HLSL shader renderer built with WinUI3, WinAPI, and Direct3D11. It supports live editing of code through a WinUI RichEditBox, as well as hot-reloading of shaders in the active Direct3D11 content window. 

For more information on how screenshader places an animated content window behind the desktop icons, please take a look at the [short writeup](https://eliaswren.com/Screenshader-Writeup/) I did on the topic!

# Repository 
## APP
This folder contains the majority of the project, including everything made with WinUI and Direct3D11. The main UI and logic of the frontend are found in [MainWindow.xaml](APP/MainWindow.xaml) and [MainWindow.xaml.cs](APP/MainWindow.xaml.cs) respectively. 
The Direct3D11 SwapChain setup for the content window is found in [ContentWindow.xaml](APP/ContentWindow.xaml) and [ContentWindow.xaml.cs](APP/ContentWindow.xaml.cs). 

## DLL/Windowplacement
This folder contains the C++ WinAPI code necessary for placing the WinUI content window behind the desktop icons. 
Specifically, the place_window function in [WindowPlacement.cpp](DLL/WindowPlacement/WindowPlacement.cpp) is responsible for correctly setting the content window as a descendent of Progman in order to display it under the desktop icons. 

## Writeup
This folder contains the files for the previously mentioned [writeup](https://eliaswren.com/Screenshader-Writeup/) on placing windows beneath the desktop icons. 
