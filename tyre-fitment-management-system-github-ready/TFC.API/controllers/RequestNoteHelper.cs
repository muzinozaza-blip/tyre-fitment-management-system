using System.Text.RegularExpressions;

namespace TFC.API.controllers;

/// <summary>Customer requests store the customer in the note as "[CUSTOMER:&lt;id&gt;] message".</summary>
public static class RequestNoteHelper
{
    private static readonly Regex Tag = new(@"^\[CUSTOMER:(\d+)\]\s*", RegexOptions.Compiled);

    public static int? ParseCustomerId(string? note)
    {
        if (note == null) return null;
        var m = Tag.Match(note);
        return m.Success && int.TryParse(m.Groups[1].Value, out var id) ? id : null;
    }

    public static string CleanNote(string? note) => note == null ? "" : Tag.Replace(note, "").Trim();
}
