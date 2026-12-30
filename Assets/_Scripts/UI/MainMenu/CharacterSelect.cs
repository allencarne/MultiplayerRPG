using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CharacterSelect : MonoBehaviour
{
    [SerializeField] CharacterCreator characterCreator;
    [SerializeField] GameObject CharacterCreatorPanel;
    [SerializeField] CharacterCustomizationData customizationData;
    [SerializeField] QuestList questList;
    [SerializeField] ItemList itemList;

    [Header("Character 1")]
    [SerializeField] GameObject playerPreview1;
    [SerializeField] TextMeshProUGUI Character1NameText;
    [SerializeField] PlayerPreviewDisplay preview1;
    [SerializeField] Button deleteButton1;
    [SerializeField] GameObject statPreview1;

    [Header("Character 2")]
    [SerializeField] GameObject playerPreview2;
    [SerializeField] TextMeshProUGUI Character2NameText;
    [SerializeField] PlayerPreviewDisplay preview2;
    [SerializeField] Button deleteButton2;
    [SerializeField] GameObject statPreview2;

    [Header("Character 3")]
    [SerializeField] GameObject playerPreview3;
    [SerializeField] TextMeshProUGUI Character3NameText;
    [SerializeField] PlayerPreviewDisplay preview3;
    [SerializeField] Button deleteButton3;
    [SerializeField] GameObject statPreview3;

    CharacterLookReader lookReader;

    private void Awake()
    {
        lookReader = new CharacterLookReader(customizationData, itemList);
    }

    private void Start()
    {
        bool character1Exists = PlayerPrefs.GetInt("Character1") == 1;
        bool character2Exists = PlayerPrefs.GetInt("Character2") == 1;
        bool character3Exists = PlayerPrefs.GetInt("Character3") == 1;

        if (!character1Exists && !character2Exists && !character3Exists)
        {
            CharacterCreatorPanel.SetActive(true);
            playerPreview1.SetActive(false);
            playerPreview2.SetActive(false);
            playerPreview3.SetActive(false);
        }

        deleteButton1.gameObject.SetActive(false);
        statPreview1.SetActive(false);
        deleteButton2.gameObject.SetActive(false);
        statPreview2.SetActive(false);
        deleteButton3.gameObject.SetActive(false);
        statPreview3.SetActive(false);

        LoadCharacters();
    }

    public void LoadCharacters()
    {
        bool character1Exists = PlayerPrefs.GetInt("Character1") == 1;
        bool character2Exists = PlayerPrefs.GetInt("Character2") == 1;
        bool character3Exists = PlayerPrefs.GetInt("Character3") == 1;

        if (character1Exists)
        {
            Character1NameText.text = PlayerPrefs.GetString("Character1Name");
            preview1.Show(lookReader.ReadSlot(1));
            deleteButton1.gameObject.SetActive(true);
            statPreview1.SetActive(true);
        }
        else
        {
            preview1.Hide();
        }

        if (character2Exists)
        {
            Character2NameText.text = PlayerPrefs.GetString("Character2Name");
            preview2.Show(lookReader.ReadSlot(2));
            deleteButton2.gameObject.SetActive(true);
            statPreview2.SetActive(true);
        }
        else
        {
            preview2.Hide();
        }

        if (character3Exists)
        {
            Character3NameText.text = PlayerPrefs.GetString("Character3Name");
            preview3.Show(lookReader.ReadSlot(3));
            deleteButton3.gameObject.SetActive(true);
            statPreview3.SetActive(true);
        }
        else
        {
            preview3.Hide();
        }
    }

    public void DeleteCharacter1()
    {
        PlayerPrefs.SetString("Character1Name", "Empty");
        PlayerPrefs.SetInt("Character1SkinColor", 0);
        PlayerPrefs.SetInt("Character1HairStyle", 0);
        PlayerPrefs.SetInt("Character1HairColor", 0);
        PlayerPrefs.SetInt("Character1EyeStyle", 0);
        PlayerPrefs.SetInt("Character1EyeColor", 0);
        PlayerPrefs.SetInt("Character1", 0);

        ResetCharacterSaveData(1);

        Character1NameText.text = "Empty";
        preview1.Hide();
    }

    public void DeleteCharacter2()
    {
        PlayerPrefs.SetString("Character2Name", "Empty");
        PlayerPrefs.SetInt("Character2SkinColor", 0);
        PlayerPrefs.SetInt("Character2HairStyle", 0);
        PlayerPrefs.SetInt("Character2HairColor", 0);
        PlayerPrefs.SetInt("Character2EyeStyle", 0);
        PlayerPrefs.SetInt("Character2EyeColor", 0);
        PlayerPrefs.SetInt("Character2", 0);

        ResetCharacterSaveData(2);

        Character2NameText.text = "Empty";
        preview2.Hide();
    }

    public void DeleteCharacter3()
    {
        PlayerPrefs.SetString("Character3Name", "Empty");
        PlayerPrefs.SetInt("Character3SkinColor", 0);
        PlayerPrefs.SetInt("Character3HairStyle", 0);
        PlayerPrefs.SetInt("Character3HairColor", 0);
        PlayerPrefs.SetInt("Character3EyeStyle", 0);
        PlayerPrefs.SetInt("Character3EyeColor", 0);
        PlayerPrefs.SetInt("Character3", 0);

        ResetCharacterSaveData(3);

        Character3NameText.text = "Empty";
        preview3.Hide();
    }

    public void SelectCharacter1()
    {
        bool character1Exists = PlayerPrefs.GetInt("Character1") == 1;

        if (character1Exists)
        {
            PlayerPrefs.SetInt("SelectedCharacter", 1);

            SceneManager.LoadScene("Beach");
        }
        else
        {
            characterCreator.ResetCreatorUI();
            CharacterCreatorPanel.SetActive(true);
            playerPreview1.SetActive(false);
            playerPreview2.SetActive(false);
            playerPreview3.SetActive(false);
        }

        deleteButton1.gameObject.SetActive(false);
        statPreview1.SetActive(false);
    }

    public void SelectCharacter2()
    {
        bool character2Exists = PlayerPrefs.GetInt("Character2") == 1;

        if (character2Exists)
        {
            PlayerPrefs.SetInt("SelectedCharacter", 2);

            SceneManager.LoadScene("Beach");
        }
        else
        {
            characterCreator.ResetCreatorUI();
            CharacterCreatorPanel.SetActive(true);
            playerPreview1.SetActive(false);
            playerPreview2.SetActive(false);
            playerPreview3.SetActive(false);
        }

        deleteButton2.gameObject.SetActive(false);
        statPreview2.SetActive(false);
    }

    public void SelectCharacter3()
    {
        bool character3Exists = PlayerPrefs.GetInt("Character3") == 1;

        if (character3Exists)
        {
            PlayerPrefs.SetInt("SelectedCharacter", 3);

            SceneManager.LoadScene("Beach");
        }
        else
        {
            characterCreator.ResetCreatorUI();
            CharacterCreatorPanel.SetActive(true);
            playerPreview1.SetActive(false);
            playerPreview2.SetActive(false);
            playerPreview3.SetActive(false);
        }

        deleteButton3.gameObject.SetActive(false);
        statPreview3.SetActive(false);
    }

    private void ResetCharacterSaveData(int slot)
    {
        string[] keys = new string[]
        {
        $"{slot}PlayerLevel",
        $"{slot}PlayerClass",
        $"{slot}CurrentExperience",
        $"{slot}Coins",
        $"{slot}AP",
        $"{slot}MaxHealth",
        $"{slot}CurrentHealth",
        $"{slot}HealthRegen",
        $"{slot}Recharge",
        $"{slot}Dexterity",
        $"{slot}MaxEndurance",
        $"{slot}CurrentEndurance",
        $"{slot}EnduranceRecharge",
        $"{slot}EnduranceRegen",
        $"{slot}Precision",
        $"{slot}Ferocity",
        $"{slot}Power",
        $"{slot}Vamp",
        $"{slot}Armor",
        $"{slot}Lethality",
        $"{slot}MaxMana",
        $"{slot}CurrentMana",
        $"{slot}ManaRecharge",
        $"{slot}Speed",
        $"{slot}FirstPassive",
        $"{slot}SecondPassive",
        $"{slot}ThirdPassive",
        $"{slot}Basic",
        $"{slot}Offensive",
        $"{slot}Mobility",
        $"{slot}Defensive",
        $"{slot}Utility",
        $"{slot}Ultimate",
        };

        foreach (string key in keys)
        {
            PlayerPrefs.DeleteKey(key);
        }

        // Delete inventory slots
        for (int i = 0; i < 30; i++)
        {
            PlayerPrefs.DeleteKey($"Character{slot}_InventorySlot_{i}");
        }

        // Delete equipment slots
        for (int i = 0; i < 8; i++)
        {
            PlayerPrefs.DeleteKey($"Character{slot}_EquipmentSlot_{i}");
        }

        // Delete consumable slots
        for (int i = 0; i < 2; i++)
        {
            PlayerPrefs.DeleteKey($"Character{slot}_ConsumableSlot_{i}");
        }

        foreach (Quest quest in questList.QuestDatabase)
        {
            if (quest == null) continue;

            string questKeyBase = $"Character{slot}_{quest.QuestID}";
            string stateKey = $"{questKeyBase}_State";

            if (!PlayerPrefs.HasKey(stateKey)) continue;

            PlayerPrefs.DeleteKey(stateKey);

            foreach (QuestObjective obj in quest.Objectives)
            {
                if (obj == null) continue;

                PlayerPrefs.DeleteKey($"{questKeyBase}_Obj_{obj.ObjectiveID}");
            }
        }
    }
}