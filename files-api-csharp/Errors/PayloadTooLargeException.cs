namespace FilesApi.Errors;

public class PayloadTooLargeException(string message) : Exception(message);
