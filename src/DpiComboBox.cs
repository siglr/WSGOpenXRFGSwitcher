using System.Runtime.InteropServices;

namespace Wsg.Switcher;

internal static class DpiSizing
{
    internal static int Pixels(int value, int dpi) => (int)Math.Ceiling(value * Math.Max(96, dpi) / 96.0);
    internal static Size Measure(Control control, string text) {
        const TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        if (!control.IsHandleCreated) return TextRenderer.MeasureText(text, control.Font, Size.Empty, flags);
        using var graphics = control.CreateGraphics();
        return TextRenderer.MeasureText(graphics, text, control.Font, Size.Empty, flags);
    }
}

// Owner-drawn combo boxes need both the dropdown row and the native selected
// item height updated. WinForms does not reliably rescale the latter on high DPI.
internal sealed class DpiComboBox : ComboBox
{
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); FitFont(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); FitFont(); }
    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); FitFont(); }

    void FitFont() {
        if (DrawMode != DrawMode.OwnerDrawFixed) return;
        var row = Math.Max(DpiSizing.Pixels(23, DeviceDpi), DpiSizing.Measure(this, "Ag").Height + DpiSizing.Pixels(6, DeviceDpi));
        if (ItemHeight != row) ItemHeight = row;
        if (!IsHandleCreated) return;
        DropDownHeight = DpiSizing.Pixels(220, DeviceDpi);
        SendMessage(Handle, 0x0153, new IntPtr(-1), new IntPtr(row)); // CB_SETITEMHEIGHT, selection field
        Height = PreferredHeight;
        Parent?.PerformLayout();
        Invalidate();
    }

    internal int SelectionHeight => IsHandleCreated ? SendMessage(Handle, 0x0154, new IntPtr(-1), IntPtr.Zero).ToInt32() : ItemHeight;

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
