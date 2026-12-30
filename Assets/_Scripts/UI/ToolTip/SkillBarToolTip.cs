using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SkillBarToolTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // Values are saved in prefabs: add new ones at the end only.
    public enum SkillType
    {
        Passive1,
        Passive2,
        Passive3,
        Basic,
        Offensive,
        Mobility,
        Defensive,
        Utility,
        Ultimate,
    }

    // Passive1-3 point at the first three talent nodes.
    const int FirstSkillType = (int)SkillType.Basic;

    [SerializeField] SkillType skillType;

    [SerializeField] Player player;
    [SerializeField] PlayerStats stats;
    [Tooltip("The player's class and picked skills and talents.")]
    [SerializeField] PlayerSkillLoadout loadout;

    [SerializeField] Image icon;
    [SerializeField] TextMeshProUGUI skillName;
    [SerializeField] TextMeshProUGUI description;
    [SerializeField] TextMeshProUGUI cooldown;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (player == null || loadout == null)
        {
            Debug.LogWarning($"{name}: SkillBarToolTip is missing its Player or PlayerSkillLoadout.", this);
            return;
        }

        SkillData skill = FindSkill();
        if (skill != null) player.ShowSkillToolTip(skill);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (player != null) player.HideToolTip();
    }

    SkillData FindSkill()
    {
        int type = (int)skillType;
        if (type < FirstSkillType) return loadout.GetActiveTalent(type);
        return loadout.GetEquippedSkill((ActiveSkillData.SkillType)(type - FirstSkillType));
    }
}
