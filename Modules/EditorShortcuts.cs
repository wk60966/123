using System.Windows.Input;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Modules;

internal static class EditorShortcuts
{
    public static bool Run(MainViewModel main, Key key, ModifierKeys modifiers)
    {
        if ((!main.Editor.Shortcuts && key is not (Key.Z or Key.Y)) || modifiers != ModifierKeys.Control || !main.Desktop.CanEdit ||
            !(main.IsCompact || ReferenceEquals(main.CurrentPage, main.Editor))) return false;
        ICommand? action = key switch
        {
            Key.Z when Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase => main.Editor.UndoCommand,
            Key.Y when Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase => main.Editor.RedoCommand,
            Key.D => main.Demo.ToggleCommand,
            Key.L => main.Editor.AddLabelCommand,
            Key.P => main.Desktop.PreviewCommand,
            Key.S => main.Editor.SaveCommand,
            _ => null
        };
        if (action?.CanExecute(null) != true) return false;
        action.Execute(null);
        return true;
    }
}
