namespace Silo.Application.Features;

/// <summary>The message passed along workflow edges.</summary>
internal sealed record FlowMessage(string Text, bool Matched = false);
