namespace UserManagementAPI.Exceptions;

public class UserValidationException : Exception
{
    public UserValidationException(string message) : base(message)
    {
    }

    public UserValidationException(string message, Exception innerException) 
        : base(message, innerException)
    {
    }
}

public class UserNotFoundException : Exception
{
    public UserNotFoundException(int userId) 
        : base($"User with ID {userId} was not found.")
    {
        UserId = userId;
    }

    public int UserId { get; }
}

public class DuplicateEmailException : Exception
{
    public DuplicateEmailException(string email) 
        : base($"A user with email '{email}' already exists.")
    {
        Email = email;
    }

    public string Email { get; }
}
