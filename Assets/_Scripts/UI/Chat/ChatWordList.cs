using System.Collections.Generic;
using UnityEngine;

/// <summary>The words the chat's profanity filter masks. Whole words, any case. Add to it in the Inspector.</summary>
[CreateAssetMenu(fileName = "ChatWordList", menuName = "Scriptable Objects/UI/Chat/Word List")]
public class ChatWordList : ScriptableObject
{
    [SerializeField] private string[] words = new string[0];

    public IReadOnlyList<string> Words => words;
}
