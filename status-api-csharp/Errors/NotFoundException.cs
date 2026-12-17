namespace StatusApi.Errors;

public class NotFoundException(string message) : Exception(message);
