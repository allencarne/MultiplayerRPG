/// <summary>Why an upgrade can't go ahead. None means it can.</summary>
public enum UpgradeRefusal
{
    None,
    NoItem,
    NothingStaged,
    MaxQuality,
    NotEnoughCoins,
    NotEnoughMaterials,
    ItemGone,
}
