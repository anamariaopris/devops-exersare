namespace GreetingApi.Errors;

public class NotFoundException(string message) : Exception(message);
