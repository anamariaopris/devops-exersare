namespace GreetingApi.Errors;

public class BadRequestException(string message) : Exception(message);
