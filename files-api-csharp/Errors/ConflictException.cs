namespace FilesApi.Errors;

public class ConflictException(string message) : Exception(message);
