using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The player's class and their picked skills and talents, owned by the server. The owning client
/// asks for changes; the server checks them against the player's level, class and combat state,
/// then writes the result into network lists every client reads.
/// </summary>
/// <remarks>
/// The server also turns the chosen talents into running passives, and uses the class here to look
/// up the skills a client casts, so a client can't pick a talent above its level, and the host
/// always uses the right class's skills for other players.
/// </remarks>
public class PlayerSkillLoadout : NetworkBehaviour
{
    const string ClassNotLoaded = "Your class hasn't loaded yet.";

    [SerializeField] private ClassCatalog classCatalog;
    [SerializeField] private PlayerStats stats;
    [SerializeField] private PlayerStateMachine stateMachine;

    private readonly NetworkVariable<PlayerStats.PlayerClass> netClass = new(writePerm: NetworkVariableWritePermission.Server);
    private readonly NetworkList<int> netSkillChoices = new NetworkList<int>();
    private readonly NetworkList<int> netTalentChoices = new NetworkList<int>();

    private readonly SkillLoadoutRules rules = new SkillLoadoutRules();
    private SkillLoadout loadout = new SkillLoadout(0, 0);
    private bool isDirty;
    private bool hasLoadedSave;

    /// <summary>Raised at most once a frame, on every client, after the class or any pick changes.</summary>
    public event Action LoadoutChanged;

    /// <summary>Raised on the owner when the server, or the local check, refuses a pick. Gives the reason.</summary>
    public event Action<string> PickRefused;

    public ClassCatalog Catalog => classCatalog;
    public ClassDefinition CurrentClass { get; private set; }
    public SkillLoadoutRules Rules => rules;
    public int Level => stats != null ? stats.PlayerLevel.Value : 1;
    public bool IsInCombat => stateMachine != null && stateMachine.Combat != null && stateMachine.Combat.InCombat.Value;

    /// <summary>The current picks. Read only: ask for changes with RequestSkillChoice and RequestTalentChoice.</summary>
    public SkillLoadout Loadout => loadout;

    private void Awake()
    {
        if (classCatalog == null || stats == null || stateMachine == null)
        {
            Debug.LogError($"{name}: PlayerSkillLoadout is missing its class catalog, stats or state machine.", this);
        }
    }

    public override void OnNetworkSpawn()
    {
        netClass.OnValueChanged += OnClassChanged;
        netSkillChoices.OnListChanged += OnChoicesChanged;
        netTalentChoices.OnListChanged += OnChoicesChanged;
        if (IsServer && stats != null) stats.PlayerLevel.OnValueChanged += OnLevelChanged;

        // Players who join late read the values already there.
        OnClassChanged(netClass.Value, netClass.Value);
    }

    public override void OnNetworkDespawn()
    {
        netClass.OnValueChanged -= OnClassChanged;
        netSkillChoices.OnListChanged -= OnChoicesChanged;
        netTalentChoices.OnListChanged -= OnChoicesChanged;
        if (stats != null) stats.PlayerLevel.OnValueChanged -= OnLevelChanged;
    }

    private void LateUpdate()
    {
        if (!isDirty) return;
        isDirty = false;
        RebuildFromNetwork();
        LoadoutChanged?.Invoke();
    }

    /// <summary>True once the server's picks for this class have arrived (at once on the host).</summary>
    public bool HasLoadedFor(PlayerStats.PlayerClass playerClass)
    {
        if (CurrentClass == null || CurrentClass.PlayerClass != playerClass) return false;
        if (IsServer) return hasLoadedSave;
        return netSkillChoices.Count == CurrentClass.Layout.SkillSlotCount && loadout.SkillSlotCount == netSkillChoices.Count;
    }

    public int GetSkillChoice(ActiveSkillData.SkillType slot) => loadout.GetSkillChoice((int)slot);

    /// <returns>The equipped skill, or null if the slot is empty.</returns>
    public ActiveSkillData GetEquippedSkill(ActiveSkillData.SkillType slot)
    {
        return CurrentClass != null ? CurrentClass.GetSkill(slot, GetSkillChoice(slot)) : null;
    }

    /// <returns>The talent's passive if it's unlocked and picked, otherwise null.</returns>
    public PassiveSkillData GetActiveTalent(int node)
    {
        if (CurrentClass == null || !rules.IsTalentActive(CurrentClass.Layout, loadout, node, Level)) return null;
        return CurrentClass.GetTalent(node, loadout.GetTalentChoice(node));
    }

    /// <summary>Owner only. Sends the saved class and picks to the server, which checks them.</summary>
    public void LoadFromSave(PlayerStats.PlayerClass playerClass, int[] skillChoices, int[] talentChoices)
    {
        if (IsServer) ApplySave(playerClass, skillChoices, talentChoices);
        else LoadServerRpc(playerClass, skillChoices, talentChoices);
    }

    /// <summary>Owner only. Asks the server to equip a skill option.</summary>
    public void RequestSkillChoice(ActiveSkillData.SkillType slot, int option)
    {
        // Checked here too so the player gets an answer at once; the server checks again.
        if (CurrentClass == null)
        {
            PickRefused?.Invoke(ClassNotLoaded);
            return;
        }
        if (!rules.CanChooseSkill(CurrentClass.Layout, (int)slot, option, Level, IsInCombat, out string reason))
        {
            PickRefused?.Invoke(reason);
            return;
        }
        if (IsServer) ChooseSkill(slot, option);
        else ChooseSkillServerRpc(slot, option);
    }

    /// <summary>Owner only. Asks the server to pick a talent option.</summary>
    public void RequestTalentChoice(int node, int option)
    {
        if (CurrentClass == null)
        {
            PickRefused?.Invoke(ClassNotLoaded);
            return;
        }
        if (!rules.CanChooseTalent(CurrentClass.Layout, node, option, Level, IsInCombat, out string reason))
        {
            PickRefused?.Invoke(reason);
            return;
        }
        if (IsServer) ChooseTalent(node, option);
        else ChooseTalentServerRpc(node, option);
    }

    // [ServerRpc] requires ownership by default: only this player's own client can call these.
    [ServerRpc]
    private void LoadServerRpc(PlayerStats.PlayerClass playerClass, int[] skillChoices, int[] talentChoices)
    {
        ApplySave(playerClass, skillChoices, talentChoices);
    }

    [ServerRpc]
    private void ChooseSkillServerRpc(ActiveSkillData.SkillType slot, int option) => ChooseSkill(slot, option);

    [ServerRpc]
    private void ChooseTalentServerRpc(int node, int option) => ChooseTalent(node, option);

    [ClientRpc]
    private void PickRefusedClientRpc(string reason, ClientRpcParams rpcParams = default) => PickRefused?.Invoke(reason);

    private void ApplySave(PlayerStats.PlayerClass playerClass, int[] skillChoices, int[] talentChoices)
    {
        // The class still comes from the client's save, like level and stats do today.
        stats.playerClass = playerClass;
        netClass.Value = playerClass;
        CurrentClass = FindClass(playerClass);
        if (CurrentClass == null) return;
        hasLoadedSave = true;

        SkillTreeLayout layout = CurrentClass.Layout;
        SkillLoadout saved = new SkillLoadout(skillChoices, talentChoices, layout.SkillSlotCount, layout.TalentNodeCount);
        SetServerLoadout(rules.Sanitize(layout, saved, Level));
    }

    private void ChooseSkill(ActiveSkillData.SkillType slot, int option)
    {
        if (CurrentClass == null) return;
        if (!rules.CanChooseSkill(CurrentClass.Layout, (int)slot, option, Level, IsInCombat, out string reason))
        {
            RefuseOnOwner(reason);
            return;
        }
        SkillLoadout next = CopyLoadout();
        next.SetSkillChoice((int)slot, option);
        SetServerLoadout(next);
    }

    private void ChooseTalent(int node, int option)
    {
        if (CurrentClass == null) return;
        if (!rules.CanChooseTalent(CurrentClass.Layout, node, option, Level, IsInCombat, out string reason))
        {
            RefuseOnOwner(reason);
            return;
        }
        SkillLoadout next = CopyLoadout();
        next.SetTalentChoice(node, option);
        SetServerLoadout(next);
    }

    // A level-up can unlock a single skill or talent: fill them in. Choices wait for the player.
    // Ignored until the save arrives, since loading the level also raises this.
    private void OnLevelChanged(int oldLevel, int newLevel)
    {
        if (!hasLoadedSave || CurrentClass == null) return;
        SetServerLoadout(rules.Sanitize(CurrentClass.Layout, loadout, newLevel));
    }

    private void SetServerLoadout(SkillLoadout next)
    {
        loadout = next;
        WriteList(netSkillChoices, next.CopySkillChoices());
        WriteList(netTalentChoices, next.CopyTalentChoices());
        ApplyTalentPassives();
    }

    // Writes only what changed, since each change is sent to every client.
    private void WriteList(NetworkList<int> list, int[] values)
    {
        if (list.Count != values.Length)
        {
            list.Clear();
            foreach (int value in values) list.Add(value);
            return;
        }
        for (int i = 0; i < values.Length; i++)
        {
            if (list[i] != values[i]) list[i] = values[i];
        }
    }

    private void ApplyTalentPassives()
    {
        PassiveSkillData[] passives = new PassiveSkillData[loadout.TalentNodeCount];
        for (int node = 0; node < passives.Length; node++) passives[node] = GetActiveTalent(node);
        stateMachine.SetTalentPassives(passives);
    }

    private void RefuseOnOwner(string reason)
    {
        if (IsOwner)
        {
            PickRefused?.Invoke(reason);
            return;
        }
        ClientRpcParams target = new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } } };
        PickRefusedClientRpc(reason, target);
    }

    private void OnClassChanged(PlayerStats.PlayerClass oldClass, PlayerStats.PlayerClass newClass)
    {
        // The owner and server already set this from the save; other clients learn it here. Never
        // on the owner: at spawn this still holds the default class, and the owner saves its class.
        if (!IsServer && !IsOwner && stats != null) stats.playerClass = newClass;
        CurrentClass = FindClass(newClass);
        isDirty = true;
    }

    private void OnChoicesChanged(NetworkListEvent<int> change) => isDirty = true;

    private void RebuildFromNetwork()
    {
        if (IsServer) return; // The server's loadout is the source; the lists are copies of it.
        int skillCount = CurrentClass != null ? CurrentClass.Layout.SkillSlotCount : netSkillChoices.Count;
        int talentCount = CurrentClass != null ? CurrentClass.Layout.TalentNodeCount : netTalentChoices.Count;
        loadout = new SkillLoadout(ReadList(netSkillChoices), ReadList(netTalentChoices), skillCount, talentCount);
    }

    private int[] ReadList(NetworkList<int> list)
    {
        int[] values = new int[list.Count];
        for (int i = 0; i < values.Length; i++) values[i] = list[i];
        return values;
    }

    private SkillLoadout CopyLoadout()
    {
        SkillTreeLayout layout = CurrentClass.Layout;
        return new SkillLoadout(loadout.CopySkillChoices(), loadout.CopyTalentChoices(), layout.SkillSlotCount, layout.TalentNodeCount);
    }

    private ClassDefinition FindClass(PlayerStats.PlayerClass playerClass)
    {
        ClassDefinition definition = classCatalog != null ? classCatalog.Find(playerClass) : null;
        if (definition == null) Debug.LogError($"{name}: the class catalog has no definition for {playerClass}.", this);
        return definition;
    }
}
