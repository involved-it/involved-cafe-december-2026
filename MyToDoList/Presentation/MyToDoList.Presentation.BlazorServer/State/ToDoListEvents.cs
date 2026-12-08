namespace MyToDoList.Presentation.BlazorServer.State;

/// <summary>
/// Tells the pages of a circuit (browser tab) that the to-do list may have changed somewhere else on the screen,
/// e.g. after the chatbot used its tools, so they can reload it.
/// </summary>
public sealed class ToDoListEvents
{
    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}
