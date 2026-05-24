using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Velvet.Controls;

public sealed partial class SkeletonBlock : UserControl
{
    public SkeletonBlock()
    {
        InitializeComponent();
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        ShimmerStoryboard.Begin();
    }
}
