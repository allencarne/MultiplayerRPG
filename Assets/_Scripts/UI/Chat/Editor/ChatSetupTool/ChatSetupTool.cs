using UnityEngine;

/// <summary>
/// ONE-TIME TOOL. Sets up chat steps 5 to 7: the mobile chat and minimap sizes, the Settings panel's
/// Chat tab, and game messages in chat. Run its three buttons in order, check the result, then
/// delete this asset and the ChatSetupTool folder.
/// </summary>
[CreateAssetMenu(fileName = "ChatSetupTool", menuName = "Scriptable Objects/UI/Migration/Chat Setup Tool")]
public class ChatSetupTool : ScriptableObject
{
    [Tooltip("Words the profanity filter starts with, saved to ChatWordList.asset. Edit that asset afterwards to add more.")]
    [SerializeField] private string[] seedWords =
    {
        "fuck", "fucking", "fucker", "motherfucker", "shit", "shitty", "bullshit", "bitch", "asshole", "bastard", "cunt", "dick", "piss",
    };

    public string[] SeedWords => seedWords;
}
