using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.ViewModels;

/// <summary>One line in the member list: a musician with their instrument and part.</summary>
public sealed record MemberListEntry(string Name, Instrument Instrument, string Part);
