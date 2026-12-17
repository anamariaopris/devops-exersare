namespace StatusApi.Errors;

public class ConflictException(string message) : Exception(message);
