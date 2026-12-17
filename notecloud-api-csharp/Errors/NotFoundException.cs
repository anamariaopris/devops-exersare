namespace NoteCloud.Errors;

public class NotFoundException(string message) : Exception(message);
