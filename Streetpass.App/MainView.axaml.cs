using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Streetpass.App;

public sealed partial class MainView : UserControl
{
    private MainViewModel? attached;

    public MainView() => AvaloniaXamlLoader.Load(this);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        attached = (MainViewModel?)DataContext;
        attached?.Attach();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        attached?.Detach();
        attached = null;
        base.OnDetachedFromVisualTree(e);
    }
}
