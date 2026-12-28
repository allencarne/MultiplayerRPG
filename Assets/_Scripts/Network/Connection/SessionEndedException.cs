using System;

/// <summary>
/// Thrown when a session was joined but its game had already ended, so no connection was made.
/// </summary>
public class SessionEndedException : Exception
{
    public SessionEndedException() : base("That game has ended. Please try again.")
    {
    }
}
