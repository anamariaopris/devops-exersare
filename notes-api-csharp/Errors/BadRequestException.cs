namespace NotesApi.Errors;

public class BadRequestException(string message) : Exception(message);
