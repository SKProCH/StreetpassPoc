using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Streetpass.App;

public sealed partial class MainView : UserControl
{
    private MainViewModel? attached;

    public MainView()
    {
        AvaloniaXamlLoader.Load(this);
        var prefixInput = this.FindControl<TextBox>("DeviceIdPrefixInput");
        prefixInput?.AddHandler(TextInputEvent, DeviceIdPrefixInput_TextInput, RoutingStrategies.Tunnel);
        prefixInput?.AddHandler(TextBox.PastingFromClipboardEvent, DeviceIdPrefixInput_Pasting,
            RoutingStrategies.Tunnel);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        attached = (MainViewModel?)DataContext;
        attached?.Attach();
    }

    private static void DeviceIdPrefixInput_TextInput(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text))
            return;

        var filtered = DeviceIdCodec.FilterPrefix(e.Text);
        if (filtered.Length == 0)
            e.Handled = true;
        else
            e.Text = filtered;
    }

    private static void DeviceIdPrefixInput_Pasting(object? sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox)
            return;

        e.Handled = true;
        _ = PasteFilteredAsync(textBox);
    }

    private static async Task PasteFilteredAsync(TextBox textBox)
    {
        var clipboard = TopLevel.GetTopLevel(textBox)?.Clipboard;
        if (clipboard is null)
            return;

        var filtered = DeviceIdCodec.FilterPrefix(await clipboard.TryGetTextAsync());
        if (filtered.Length > 0)
            textBox.SelectedText = filtered;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        attached?.Detach();
        attached = null;
        base.OnDetachedFromVisualTree(e);
    }
}