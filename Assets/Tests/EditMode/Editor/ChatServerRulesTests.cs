using System.Collections.Generic;
using NUnit.Framework;

public class ChatServerRulesTests
{
    private const string Name = "Ana";

    private ChatServerRules NewRules(int burst = 5) => new ChatServerRules(new ChatRateLimiter(burst, 1d), new ChatTextRules());

    private List<ChatRecipient> Players() => new List<ChatRecipient>
    {
        new ChatRecipient(0, "Ana", "Beach"),
        new ChatRecipient(1, "Bob", "Beach"),
        new ChatRecipient(2, "Cy", "Forest"),
        new ChatRecipient(3, "Dee", string.Empty),
    };

    [Test]
    public void Check_AllowsOpenChannels_AndCleansText()
    {
        ChatServerDecision decision = NewRules().Check(ChatCategory.Say, Name, string.Empty, "  hi\nthere  ", 0d);

        Assert.IsTrue(decision.IsAllowed);
        Assert.AreEqual(ChatCategory.Say, decision.Channel);
        Assert.AreEqual("hithere", decision.Text, "New lines are dropped and the ends trimmed.");
    }

    [Test]
    public void Check_CutsLongMessages()
    {
        ChatServerDecision decision = NewRules().Check(ChatCategory.World, Name, string.Empty, new string('a', 500), 0d);
        Assert.AreEqual(ChatTextRules.MaxMessageLength, decision.Text.Length);
    }

    [Test]
    public void Check_RefusesChannelsThatArentOpen()
    {
        ChatServerRules rules = NewRules();

        Assert.AreEqual("That channel is coming soon.", rules.Check(ChatCategory.Party, Name, string.Empty, "hi", 0d).Refusal);
        Assert.AreEqual("That channel is coming soon.", rules.Check(ChatCategory.Trade, Name, string.Empty, "hi", 0d).Refusal);
        Assert.AreEqual("You can't send that kind of message.", rules.Check(ChatCategory.System, Name, string.Empty, "hi", 0d).Refusal);
        Assert.IsFalse(rules.Check((ChatCategory)200, Name, string.Empty, "hi", 0d).IsAllowed, "A made-up channel number is refused.");
    }

    [Test]
    public void Check_RefusesASenderWithNoName()
    {
        Assert.IsFalse(NewRules().Check(ChatCategory.Say, " ", string.Empty, "hi", 0d).IsAllowed);
    }

    [Test]
    public void Check_DropsBlankMessagesQuietly()
    {
        ChatServerDecision decision = NewRules().Check(ChatCategory.Say, Name, string.Empty, " \t ", 0d);

        Assert.IsFalse(decision.IsAllowed);
        Assert.AreEqual(string.Empty, decision.Refusal, "Nothing worth telling the player.");
    }

    [Test]
    public void Check_RefusesWhispersWithNoTarget()
    {
        Assert.IsFalse(NewRules().Check(ChatCategory.Whisper, Name, "  ", "hi", 0d).IsAllowed);
        Assert.AreEqual("Bob", NewRules().Check(ChatCategory.Whisper, Name, " Bob ", "hi", 0d).Target);
    }

    [Test]
    public void Check_RefusesFlooding()
    {
        ChatServerRules rules = NewRules(burst: 2);

        Assert.IsTrue(rules.Check(ChatCategory.Say, Name, string.Empty, "1", 0d).IsAllowed);
        Assert.IsTrue(rules.Check(ChatCategory.Say, Name, string.Empty, "2", 0d).IsAllowed);
        StringAssert.Contains("too fast", rules.Check(ChatCategory.Say, Name, string.Empty, "3", 0d).Refusal);
        Assert.IsTrue(rules.Check(ChatCategory.Say, Name, string.Empty, "4", 1d).IsAllowed, "Allowed again after a second.");
    }

    [Test]
    public void PickRecipients_WorldGoesToEveryone()
    {
        List<int> into = new List<int>();
        NewRules().PickRecipients(ChatCategory.World, 0, Players(), into);
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, into);
    }

    [Test]
    public void PickRecipients_SayStaysInTheSendersArea()
    {
        List<int> into = new List<int>();
        NewRules().PickRecipients(ChatCategory.Say, 0, Players(), into);
        CollectionAssert.AreEqual(new[] { 0, 1 }, into, "Ana and Bob are on the Beach; the sender sees their own line.");

        NewRules().PickRecipients(ChatCategory.Say, 3, Players(), into);
        CollectionAssert.AreEqual(new[] { 3 }, into, "No map counts as its own area.");
    }

    [Test]
    public void PickRecipients_UnknownSenderGetsNoOne()
    {
        List<int> into = new List<int> { 9 };
        NewRules().PickRecipients(ChatCategory.World, -1, Players(), into);
        Assert.IsEmpty(into);
    }

    [Test]
    public void FindWhisperTarget_MatchesNamesIgnoringCase()
    {
        Assert.AreEqual(2, NewRules().FindWhisperTarget("cY", 0, Players(), out string refusal));
        Assert.AreEqual(string.Empty, refusal);
    }

    [Test]
    public void FindWhisperTarget_RefusesOfflinePlayersAndYourself()
    {
        ChatServerRules rules = NewRules();

        Assert.AreEqual(-1, rules.FindWhisperTarget("Zed", 0, Players(), out string offline));
        Assert.AreEqual("Zed isn't online.", offline);
        Assert.AreEqual(-1, rules.FindWhisperTarget("ana", 0, Players(), out string self));
        Assert.AreEqual("You can't whisper yourself.", self);
    }
}
