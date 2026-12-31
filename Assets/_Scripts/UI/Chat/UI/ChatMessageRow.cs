using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>One line in a chat window. Clicking a link in it (a player's name) is reported with the link's id.</summary>
public class ChatMessageRow : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private TMP_Text text;

    public event Action<string> LinkClicked;

    public ChatMessage Message { get; private set; }

    public void Show(ChatMessage message, string line)
    {
        Message = message;
        if (text != null) text.text = line;
        else Debug.LogWarning($"{name}: ChatMessageRow has no Text to show the line in.", this);
    }

    public void SetTextSize(float size)
    {
        if (text != null && !Mathf.Approximately(text.fontSize, size)) text.fontSize = size;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (text == null || eventData.button != PointerEventData.InputButton.Left) return;
        int link = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, eventData.pressEventCamera);
        if (link >= 0) LinkClicked?.Invoke(text.textInfo.linkInfo[link].GetLinkID());
    }
}
