using FSNotes.Core.Common.Errors;

namespace FSNotes.UI.Common;

/// <summary>
/// Turns service exceptions into messages for toasts.
/// </summary>
public static class UiErrors
{
    public static string Message(Exception ex) => ex switch
    {
        DomainException or NameConflictException => ex.Message,
        ConcurrencyException => "This was changed somewhere else in the meantime.",
        NotFoundException => "This item does not exist anymore.",
        _ => "Something went wrong: " + ex.Message,
    };
}
