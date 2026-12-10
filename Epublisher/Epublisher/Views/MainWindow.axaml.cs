using Avalonia.Controls;
using Epublisher.Helpers;

namespace Epublisher.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        AdaptiveLayout.Current.UpdateWidth(e.NewSize.Width);
    }
}