namespace NotesApi.Errors;

public class NotFoundException(string message) : Exception(message);
