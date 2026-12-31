/// <summary>Where a chat category is listed in the tab editor, and whether players can type in it.</summary>
public enum ChatCategoryGroup
{
    /// <summary>A channel players type in (Say, World, Whisper). Its text is escaped, never styled.</summary>
    PlayerChat,

    /// <summary>A message the game writes (errors, loot, events). Its text may use rich text tags.</summary>
    GameMessage,
}
