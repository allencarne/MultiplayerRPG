/// <summary>
/// What kind of chat message something is: a channel players talk in, or a kind of game message.
/// </summary>
/// <remarks>
/// The numbers will be sent over the network, so never change or reuse one; add new kinds at the end
/// of their group. Keep every number below 32: ChatTab stores the kinds it shows as bits. Saved tabs
/// store the names, so renaming a kind loses it from players' saved tabs.
/// </remarks>
public enum ChatCategory : byte
{
    Say = 0,
    World = 1,
    Whisper = 2,
    Party = 3,
    Guild = 4,
    Trade = 5,

    System = 16,
    Error = 17,
    Loot = 18,
    Combat = 19,
    Event = 20,
    Social = 21,
}
