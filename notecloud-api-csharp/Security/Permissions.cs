namespace NoteCloud.Security;

public static class Permissions
{
    public const string ClaimType = "permission";

    public const string ReadUsers = "read:users";
    public const string WriteUsers = "write:users";
    public const string ReadNote = "read:note";
    public const string WriteNote = "write:note";
    public const string ReadCategory = "read:category";
    public const string WriteCategory = "write:category";
    public const string ReadAnyNote = "read:any-note";
    public const string WriteAnyNote = "write:any-note";

    public static readonly string[] All =
    [
        ReadUsers, WriteUsers, ReadNote, WriteNote, ReadCategory, WriteCategory, ReadAnyNote, WriteAnyNote
    ];

    public static readonly string[] UserDefaults = [ReadNote, WriteNote, ReadCategory];
}
