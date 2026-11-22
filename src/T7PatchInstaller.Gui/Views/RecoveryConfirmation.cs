using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace T7PatchInstaller.Gui.Views;

internal static class RecoveryConfirmation
{
    public static async Task<bool> ShowAsync(
        Window owner, string title, string gamePath,
        string explanation, string actionLabel)
    {
        var approved = false;
        var cancel = new Button
        {
            Content = "Cancel",
            MinWidth = 112,
        };

        var proceed = new Button
        {
            Content = actionLabel,
            MinWidth = 144,
            FontWeight = FontWeight.SemiBold,
        };

        var buttons = new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right
        };
        cancel.Margin = new Thickness(4);
        proceed.Margin = new Thickness(4);
        buttons.Children.Add(cancel);
        buttons.Children.Add(proceed);

        var content = new StackPanel
        {
            Spacing = 12,
            Margin = new Thickness(20)
        };
        content.Children.Add(new TextBlock
        {
            Text = explanation,
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new TextBlock
        {
            Text = "Selected game folder:",
            FontWeight = FontWeight.SemiBold
        });
        content.Children.Add(new TextBox
        {
            Text = gamePath,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            Padding = new Thickness(10),
        });
        content.Children.Add(buttons);

        var dialog = new Window
        {
            Title = title,
            FontSize = 14,
            Width = 540,
            SizeToContent = SizeToContent.Height,
            MinWidth = 360,
            MinHeight = 240,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new ScrollViewer { Content = content }
        };
        cancel.Click += (_, _) => dialog.Close(false);
        proceed.Click += (_, _) =>
        {
            approved = true;
            dialog.Close(true);
        };
        dialog.Opened += (_, _) => cancel.Focus();
        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                dialog.Close(false);
            }
        };

        await dialog.ShowDialog<bool>(owner);
        return approved;
    }
}
