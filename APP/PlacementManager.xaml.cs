using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace APP
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class PlacementManager : Page
    {
        public PlacementManager()
        {
            InitializeComponent();
            //this.Loaded += placeWindow;
        }

        [LibraryImport("WindowPlacement.dll", SetLastError = true)]
        static private partial byte place_window(IntPtr window);


        private void placeWindow(object sender, RoutedEventArgs e)
        {
            IntPtr HWND = WinRT.Interop.WindowNative.GetWindowHandle(App.renderWindow);
            if (place_window(HWND) == 0)
            {
                System.Diagnostics.Debug.WriteLine("PLACEMENT Failure");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("PLACEMENT Success");
            }
        }
    }
}
