using System.Globalization;

namespace EcranLCD;

// Mémorise les éditeurs des trois écrans pour afficher, dans chaque liste,
// les écrans sur lesquels un tableau est coché.
internal sealed class ScreenMembership
{
    private LayoutEditor[] _editors = [];

    internal void Register(params LayoutEditor[] editors)
    {
        _editors = editors;
        foreach (LayoutEditor editor in _editors)
            editor.SetMembership(this);
        Refresh();
    }

    internal string GetSuffix(Program.PanelKind kind)
    {
        var screens = _editors
            .Select((editor, index) => (editor, index))
            .Where(item => (item.editor.VisiblePanels & kind) != 0)
            .Select(item => (item.index + 1).ToString(CultureInfo.InvariantCulture))
            .ToArray();
        return screens.Length == 0 ? string.Empty : " (" + string.Join(",", screens) + ")";
    }

    internal void Refresh()
    {
        foreach (LayoutEditor editor in _editors)
            editor.Invalidate();
    }
}
