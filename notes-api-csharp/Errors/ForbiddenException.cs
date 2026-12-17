namespace NotesApi.Errors;

public class ForbiddenException(string message) : Exception(message);
