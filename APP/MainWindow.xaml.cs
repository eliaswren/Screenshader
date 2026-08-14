using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Windows.Storage;

namespace APP
{
    public sealed partial class MainWindow : Window
    {
        private ContentWindow? newWindow = null;
        private StorageFile? shaderFile = null;

        public MainWindow()
        {
            InitializeComponent();

            this.Closed += Window_Closed;
        }


        [LibraryImport("WindowPlacement.dll", SetLastError = true)]
        static private partial byte reset_window(IntPtr window, IntPtr parent);

        [LibraryImport("WindowPlacement.dll", SetLastError = true)]
        static private partial byte place_window(IntPtr window);

        private void LaunchWindowButton_Click(object sender, RoutedEventArgs e)
        {
            if (newWindow is null)
            {
                newWindow = new ContentWindow();
            }
            else
            {
                newWindow.Close();
                newWindow = new ContentWindow();
            }
            App.renderWindow = newWindow;

            const int minWidth = 1920;
            const int minHeight = 1080;

            if (newWindow.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
                newWindow.AppWindow.Resize(new Windows.Graphics.SizeInt32(minWidth + 16, minHeight + 17));
            }

            IntPtr HWND = WinRT.Interop.WindowNative.GetWindowHandle(App.renderWindow);
            place_window(HWND);
            newWindow.Activate();
        }
 
        private void CloseWindowButton_Click(object sender, RoutedEventArgs e)
        {
            if (newWindow == null) { return; }

            IntPtr HWND = WinRT.Interop.WindowNative.GetWindowHandle(App.renderWindow);
            IntPtr AppHWND = WinRT.Interop.WindowNative.GetWindowHandle(App._window);
            reset_window(HWND, AppHWND);
            newWindow.Close();
            newWindow = null;
            App.renderWindow = null;
            GC.Collect();
        }
        private void Window_Closed(object sender, WindowEventArgs e)
        {
            if (newWindow == null) { return; }

            IntPtr HWND = WinRT.Interop.WindowNative.GetWindowHandle(App.renderWindow);
            IntPtr AppHWND = WinRT.Interop.WindowNative.GetWindowHandle(App._window);
            reset_window(HWND, AppHWND);
            newWindow.Close();
            newWindow = null;
            App.renderWindow = null;
            GC.Collect();
        }

        private async void UpdateShaderButton_Click(object sender, RoutedEventArgs e)
        {
            if (shaderFile is not null)
            {
                Encoding UTF8NoSignature = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
                textEditor.Document.GetText(TextGetOptions.UseCrlf, out string editorOutputString);
                File.WriteAllText(shaderFile.Path, editorOutputString, UTF8NoSignature);
            }
            string pixelShaderFile = Path.Combine(AppContext.BaseDirectory, "PixelShader.hlsl");
            newWindow?.SignalPixelShaderUpdate(shaderFile.Path);
        }

        private async void textEditor_Loaded(object sender, RoutedEventArgs e)
        {
            //TODO: Fix file not found on first launch
            shaderFile = (StorageFile)await StorageFile.GetFileFromPathAsync(Path.Combine(AppContext.BaseDirectory, "PixelShader.hlsl"));
            if (shaderFile is not null)
            {
                textEditor.Document.SetText(Microsoft.UI.Text.TextSetOptions.None, await FileIO.ReadTextAsync(shaderFile));
            }
        }
    }
}
