namespace GreetingApi.Errors;

public class ConflictException(string message) : Exception(message);
