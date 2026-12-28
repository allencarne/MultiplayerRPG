using System;

/// <summary>
/// Thrown when the player tries to join the dedicated server but it can't take them.
/// The message is written for the player.
/// </summary>
public class ServerUnavailableException : Exception
{
    public ServerUnavailableException(string playerMessage) : base(playerMessage)
    {
    }
}
