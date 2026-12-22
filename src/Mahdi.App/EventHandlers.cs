using Microsoft.AspNetCore.Components;

namespace Mahdi.App;

/// <summary>
/// Browser events that Blazor does not know by itself. Without this, <c>@onanimationend</c> is rendered as a plain
/// HTML attribute and its handler never runs. Razor finds the class by its name, "EventHandlers".
/// </summary>
[EventHandler("onanimationend", typeof(EventArgs), enableStopPropagation: true, enablePreventDefault: false)]
public static class EventHandlers;
