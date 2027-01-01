using System.Collections.Generic;
using UnityEditor;

/// <summary>
/// ONE-TIME TOOL PART. Makes the notification channel assets for Attributes, Skills and Inventory.
/// An asset that already exists is kept as it is, so your edits survive running the tool again.
/// </summary>
public class NotificationChannelFactory
{
    private const string ParentFolder = "Assets/ScriptableObjects/UI";
    private const string FolderName = "Notifications";
    private const string Folder = ParentFolder + "/" + FolderName;
    private const float ReminderSeconds = 10f;

    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public NotificationChannelFactory(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    public NotificationChannel Attributes { get; private set; }
    public NotificationChannel Skills { get; private set; }
    public NotificationChannel Inventory { get; private set; }

    public void CreateAll()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(ParentFolder, FolderName);
        // Attribute points and talents stay until spent; gear upgrades clear once the bags are opened.
        Attributes = GetOrCreate("SO_Notification_Attributes", "{0} attribute point to spend", "{0} attribute points to spend", false, ReminderSeconds);
        Skills = GetOrCreate("SO_Notification_Skills", "New skill or talent ready", "{0} skills and talents ready", false, ReminderSeconds);
        Inventory = GetOrCreate("SO_Notification_Inventory", "Gear upgrade in your bags", "{0} gear upgrades in your bags", true, ReminderSeconds);
        AssetDatabase.SaveAssets();
    }

    private NotificationChannel GetOrCreate(string assetName, string singular, string plural, bool clearsWhenViewed, float reminder)
    {
        string path = Folder + "/" + assetName + ".asset";
        NotificationChannel existing = AssetDatabase.LoadAssetAtPath<NotificationChannel>(path);
        if (existing != null)
        {
            report.Add($"Kept the existing {assetName}.");
            return existing;
        }
        NotificationChannel channel = UnityEngine.ScriptableObject.CreateInstance<NotificationChannel>();
        AssetDatabase.CreateAsset(channel, path);
        SerializedObject fields = new SerializedObject(channel);
        writer.SetString(fields, "singularMessage", singular);
        writer.SetString(fields, "pluralMessage", plural);
        writer.SetBool(fields, "showsCount", true);
        writer.SetBool(fields, "clearsWhenViewed", clearsWhenViewed);
        writer.SetBool(fields, "announces", true);
        writer.SetFloat(fields, "reminderSeconds", reminder);
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(channel);
        report.Add($"Made {path}.");
        return channel;
    }
}
