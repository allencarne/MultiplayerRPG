using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;

/// <summary>
/// Initializes Unity services and signs the player in anonymously, once.
/// Safe to call from several places at the same time; they all wait on the same sign-in.
/// </summary>
public class ServicesAuthenticator
{
    // Lets two local builds on one PC sign in as different players: MyGame.exe -authProfile Tester2
    private const string ProfileArgument = "-authProfile";

    // Multiplayer Play Mode launches each virtual player with "-name Player2", "-name Player3", ...
    private const string PlayModePlayerArgument = "-name";

    private const int MaxProfileLength = 30;

    private Task signInTask;

    public bool IsSignedIn =>
        UnityServices.State == ServicesInitializationState.Initialized &&
        AuthenticationService.Instance.IsSignedIn;

    public string PlayerId => IsSignedIn ? AuthenticationService.Instance.PlayerId : null;

    public Task EnsureSignedInAsync()
    {
        bool needsNewAttempt = signInTask == null
            || signInTask.IsFaulted
            || signInTask.IsCanceled
            || (signInTask.IsCompleted && !IsSignedIn);

        if (needsNewAttempt)
        {
            signInTask = SignInAsync();
        }

        return signInTask;
    }

    private async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync(CreateInitializationOptions());
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    private static InitializationOptions CreateInitializationOptions()
    {
        InitializationOptions options = new InitializationOptions();
        string profile = ResolveProfile(Environment.GetCommandLineArgs());
        if (!string.IsNullOrEmpty(profile))
        {
            options.SetProfile(profile);
        }

        return options;
    }

    /// <summary>
    /// Every game instance on one machine shares PlayerPrefs, where the anonymous sign-in is stored.
    /// Without a separate profile, every Multiplayer Play Mode window signs in as the same player,
    /// and a player can never quick-join a session they are already in, so each window ended up
    /// creating its own session.
    /// </summary>
    public static string ResolveProfile(string[] commandLineArgs)
    {
        string requested = GetArgumentValue(commandLineArgs, ProfileArgument);

#if UNITY_EDITOR
        if (string.IsNullOrEmpty(requested))
        {
            requested = GetArgumentValue(commandLineArgs, PlayModePlayerArgument);
        }
#endif

        return SanitizeProfile(requested);
    }

    private static string GetArgumentValue(string[] args, string argument)
    {
        if (args == null)
        {
            return null;
        }

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], argument, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    /// <summary>Profiles allow only letters, digits, '-' and '_', up to 30 characters.</summary>
    private static string SanitizeProfile(string profile)
    {
        if (string.IsNullOrEmpty(profile))
        {
            return null;
        }

        StringBuilder builder = new StringBuilder(profile.Length);
        foreach (char character in profile)
        {
            if (char.IsLetterOrDigit(character) || character == '-' || character == '_')
            {
                builder.Append(character);
            }

            if (builder.Length == MaxProfileLength)
            {
                break;
            }
        }

        return builder.Length > 0 ? builder.ToString() : null;
    }
}
