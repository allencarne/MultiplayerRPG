using System;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

/// <summary>
/// Short, player-facing explanations for connection failures. Technical details go to the console.
/// </summary>
public static class ConnectionErrorMessages
{
    private const string Generic = "Couldn't connect. Please try again.";
    private const string NoInternet = "Can't reach the online services. Check your internet connection.";
    private const string TooManyRequests = "Too many attempts. Wait a few seconds and try again.";

    public static bool IsRateLimited(Exception exception)
    {
        if (exception is SessionException session && session.Error == SessionError.RateLimitExceeded)
        {
            return true;
        }

        if (exception is RequestFailedException request && request.ErrorCode == CommonErrorCodes.TooManyRequests)
        {
            return true;
        }

        // Session searches wrap Lobby's rate-limit error as "Unknown" and keep only its message.
        return exception?.Message != null
            && exception.Message.IndexOf("rate_limit", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static string FromException(Exception exception)
    {
        if (IsRateLimited(exception))
        {
            return TooManyRequests;
        }

        switch (exception)
        {
            case ServerUnavailableException unavailable:
                return unavailable.Message;
            case SessionEndedException ended:
                return ended.Message;
            case SessionException session:
                return FromSessionError(session.Error);
            case RequestFailedException request:
                return FromRequestError(request.ErrorCode);
            default:
                return Generic;
        }
    }

    public static string FromServerStatus(ServerStatusInfo status)
    {
        switch (status.Status)
        {
            case ServerStatus.Full:
                return "The server is full. Try again soon.";
            case ServerStatus.VersionMismatch:
                return "Your game version doesn't match the server. Please update.";
            case ServerStatus.Unknown:
                return NoInternet;
            case ServerStatus.Checking:
                return "Still checking the server. Try again in a moment.";
            default:
                return "The server is offline.";
        }
    }

    private static string FromSessionError(SessionError error)
    {
        switch (error)
        {
            case SessionError.RateLimitExceeded:
                return TooManyRequests;
            case SessionError.SessionNotFound:
            case SessionError.SessionDeleted:
                return "That game has ended. Please try again.";
            case SessionError.NetworkSetupFailed:
            case SessionError.NetworkManagerStartFailed:
                return "Couldn't connect to that game. It may have just closed. Please try again.";
            case SessionError.NotAuthorized:
            case SessionError.Forbidden:
                return "Sign-in failed. Please try again.";
            default:
                return Generic;
        }
    }

    private static string FromRequestError(int errorCode)
    {
        switch (errorCode)
        {
            case CommonErrorCodes.TransportError:
            case CommonErrorCodes.Timeout:
            case CommonErrorCodes.ServiceUnavailable:
                return NoInternet;
            case CommonErrorCodes.TooManyRequests:
                return TooManyRequests;
            default:
                return Generic;
        }
    }
}
