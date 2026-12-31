/// <summary>What a line typed into the chat box asks for.</summary>
public enum ChatCommandKind
{
    /// <summary>Nothing was typed.</summary>
    None,

    /// <summary>Send Text in Channel, to Target when it's a whisper.</summary>
    Send,

    /// <summary>Set the chat box to talk in Channel (and whisper Target) from now on.</summary>
    SwitchChannel,
    Clear,
    Help,

    /// <summary>The line couldn't be used; Text says why, for showing as an error in chat.</summary>
    Error,
}
