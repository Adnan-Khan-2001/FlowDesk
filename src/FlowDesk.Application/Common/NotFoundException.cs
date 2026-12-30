namespace FlowDesk.Application.Common;

/// <summary>The item does not exist, or the user may not know that it does.</summary>
public sealed class NotFoundException() : Exception("The item was not found.");
