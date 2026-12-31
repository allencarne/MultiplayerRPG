using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The chat box: Enter starts typing (or / to start a command), Enter sends and closes it, Escape
/// closes it without sending. The channel button beside it shows who the box talks to.
/// </summary>
/// <remarks>
/// Enter and / are read from the keyboard directly, not through an input action, so they aren't
/// rebindable yet. They're ignored while any text box is focused.
/// </remarks>
public class ChatInputBox : MonoBehaviour
{
    private const string CommandStart = "/";

    [SerializeField] private TMP_InputField field;
    [SerializeField] private Button channelButton;
    [SerializeField] private TMP_Text channelLabel;
    [Tooltip("Optional: sends what's typed, for touch screens.")]
    [SerializeField] private Button sendButton;

    private int closedFrame = -1;

    public event Action<string> Submitted;
    public event Action ChannelButtonClicked;

    public bool IsTyping => field != null && field.isFocused;

    private void Awake()
    {
        if (field == null)
        {
            Debug.LogError($"{name}: ChatInputBox has no input field.", this);
            enabled = false;
            return;
        }
        field.characterLimit = ChatTextRules.MaxMessageLength;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.richText = false;
        field.onFocusSelectAll = false; // Keeps the caret at the end of "/w Mira " instead of selecting it.
    }

    private void OnEnable()
    {
        if (field != null)
        {
            field.onSubmit.AddListener(HandleSubmit);
            field.onDeselect.AddListener(HandleClosed);
        }
        if (channelButton != null) channelButton.onClick.AddListener(HandleChannelButton);
        if (sendButton != null) sendButton.onClick.AddListener(HandleSendButton);
    }

    private void OnDisable()
    {
        if (field != null)
        {
            field.onSubmit.RemoveListener(HandleSubmit);
            field.onDeselect.RemoveListener(HandleClosed);
        }
        if (channelButton != null) channelButton.onClick.RemoveListener(HandleChannelButton);
        if (sendButton != null) sendButton.onClick.RemoveListener(HandleSendButton);
    }

    private void Update()
    {
        // The Enter that sent a message mustn't open the box again in the same or next frame.
        if (field.isFocused || Time.frameCount - closedFrame <= 1 || IsOtherTextBoxFocused()) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Open(null);
        else if (keyboard.slashKey.wasPressedThisFrame) Open(CommandStart);
    }

    /// <summary>Starts typing. With text, it replaces what's in the box, such as "/w Mira ".</summary>
    public void Open(string text)
    {
        if (field == null) return;
        if (text != null) field.text = text;
        field.Select();
        field.ActivateInputField();
        field.MoveTextEnd(false);
    }

    public void ShowChannel(string channelName, Color color)
    {
        if (channelLabel == null) return;
        channelLabel.text = channelName;
        channelLabel.color = color;
    }

    private void HandleSubmit(string text)
    {
        field.text = string.Empty;
        Close();
        Submitted?.Invoke(text);
    }

    private void Close()
    {
        field.DeactivateInputField();
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == field.gameObject) EventSystem.current.SetSelectedGameObject(null);
        closedFrame = Time.frameCount;
    }

    private void HandleClosed(string text) => closedFrame = Time.frameCount;

    private void HandleChannelButton() => ChannelButtonClicked?.Invoke();

    private void HandleSendButton()
    {
        if (field != null && field.text.Length > 0) HandleSubmit(field.text);
    }

    // Typing Enter in another text box (a tab's name, a search box) shouldn't jump into chat.
    private bool IsOtherTextBoxFocused()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.TryGetComponent(out TMP_InputField other) && other.isFocused;
    }
}
