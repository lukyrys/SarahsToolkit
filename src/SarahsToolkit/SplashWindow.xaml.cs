using System;
using System.Windows;

namespace SarahsToolkit
{
    public partial class SplashWindow : Window
    {
        public event EventHandler AnimationFinished;

        public SplashWindow()
        {
            InitializeComponent();
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
            Top = (SystemParameters.PrimaryScreenHeight - Height) / 2;
        }

        private void DrawInStoryboard_Completed(object sender, EventArgs e)
        {
            AnimationFinished?.Invoke(this, EventArgs.Empty);
        }
    }
}
