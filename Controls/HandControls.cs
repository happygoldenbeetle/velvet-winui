using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace Velvet.Controls;

public sealed class HandButton : Button
{
    public HandButton()
    {
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Hand);
    }
}

public sealed class HandGrid : Grid
{
    public HandGrid()
    {
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Hand);
    }
}
