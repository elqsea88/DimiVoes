using Microsoft.Maui.Controls;
using System;

namespace DimiVoestalpine
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            //MainPage = new MainPage();
            MainPage = new LoginPage();
        }
    }
}
