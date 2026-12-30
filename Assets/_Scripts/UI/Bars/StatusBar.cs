using TMPro;
using UnityEngine;

public class StatusBar : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI nameText;
    [SerializeField] TextMeshProUGUI levelText;
    [SerializeField] NPC npc;
    [SerializeField] Enemy enemy;

    private void Start()
    {
        UpdateStatusBar();
    }

    public void UpdateStatusBar()
    {
        if (npc != null)
        {
            // Class icon (once the NPC has one), name, then role icon. Shared with the dialogue and quest windows.
            nameText.text = npc.Data.GetNameWithIcons();

            levelText.text = "Lvl: " + npc.Data.NPC_Level.ToString();
        }

        if (enemy != null)
        {
            nameText.text = enemy.Data.Enemy_Name;
            levelText.text = "Lvl: " + enemy.Data.Enemy_Level.ToString();
        }
    }
}
