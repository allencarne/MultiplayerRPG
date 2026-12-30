using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// An NPC's portrait for the dialogue and quest windows: a live close-up of the NPC filmed by the
/// preview rig, with the NPC's class icon as a badge in the corner. An NPC with a Portrait sprite on
/// its data shows that instead; without either, the first letter of its name.
/// </summary>
public class NPCPortraitUI : MonoBehaviour
{
    [Tooltip("The live close-up, filmed by a preview rig framed on the face.")]
    [SerializeField] private PlayerPreviewDisplay liveView;
    [Tooltip("Shows NPCData's Portrait sprite, for NPCs given hand-drawn portraits.")]
    [SerializeField] private Image customImage;
    [SerializeField] private TMP_Text initialText;
    [Tooltip("The NPC's combat class icon. Hidden for NPCs without a class.")]
    [SerializeField] private Image classBadge;

    private readonly NPCLookBuilder lookBuilder = new NPCLookBuilder();

    /// <param name="npc">May be null; the portrait then shows the name's first letter.</param>
    public void Show(NPC npc, string npcName)
    {
        NPCData data = npc != null ? npc.Data : null;
        Sprite custom = data != null ? data.Portrait : null;
        CharacterLook look = custom == null && npc != null ? lookBuilder.Build(data, npc.Custom) : null;

        ShowCustom(custom);
        ShowLive(look);
        ShowInitial(custom == null && look == null ? npcName : null);
        ShowBadge(data != null && data.CombatClass != null ? data.CombatClass.Icon : null);
    }

    private void ShowCustom(Sprite sprite)
    {
        if (customImage == null) return;
        customImage.sprite = sprite;
        customImage.enabled = sprite != null;
    }

    private void ShowLive(CharacterLook look)
    {
        if (liveView == null) return;
        if (look != null) liveView.Show(look);
        else liveView.Hide();
    }

    private void ShowInitial(string npcName)
    {
        if (initialText == null) return;
        bool isShown = !string.IsNullOrEmpty(npcName);
        if (initialText.gameObject.activeSelf != isShown) initialText.gameObject.SetActive(isShown);
        if (isShown) initialText.text = npcName.Substring(0, 1).ToUpperInvariant();
    }

    private void ShowBadge(Sprite icon)
    {
        if (classBadge == null) return;
        classBadge.sprite = icon;
        bool isShown = icon != null;
        if (classBadge.gameObject.activeSelf != isShown) classBadge.gameObject.SetActive(isShown);
    }
}
