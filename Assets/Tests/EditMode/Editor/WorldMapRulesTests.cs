using NUnit.Framework;
using UnityEngine;

public class WorldMapRulesTests
{
    private readonly MapViewMath math = new MapViewMath();

    [Test]
    public void FitZoom_ShowsTheWholeMap()
    {
        // A 400x200 map in a 640x360 view: the width limits it.
        Assert.AreEqual(1.6f, math.FitZoom(new Vector2(640f, 360f), new Vector2(400f, 200f)), 0.0001f);
    }

    [Test]
    public void ClampPan_StopsAtTheMapEdge()
    {
        // The map is 1000 wide in a 640 view, so it can move 180 either way.
        Vector2 pan = math.ClampPan(new Vector2(500f, 0f), new Vector2(1000f, 1000f), new Vector2(640f, 360f));
        Assert.AreEqual(180f, pan.x, 0.0001f);
    }

    [Test]
    public void ClampPan_CentresAMapSmallerThanTheView()
    {
        Vector2 pan = math.ClampPan(new Vector2(50f, -30f), new Vector2(300f, 200f), new Vector2(640f, 360f));
        Assert.AreEqual(Vector2.zero, pan);
    }

    [Test]
    public void ZoomAbout_KeepsThePointUnderTheMouseStill()
    {
        Rect bounds = new Rect(0f, 0f, 400f, 200f);
        Vector2 mouse = new Vector2(120f, -40f);
        Vector2 pan = new Vector2(30f, 10f);
        Vector2 before = math.ViewToWorld(mouse, pan, 2f, bounds);

        Vector2 newPan = math.ZoomAbout(pan, 2f, 5f, mouse);

        Vector2 after = math.ViewToWorld(mouse, newPan, 5f, bounds);
        Assert.AreEqual(before.x, after.x, 0.001f);
        Assert.AreEqual(before.y, after.y, 0.001f);
    }

    [Test]
    public void PanToCenter_PutsThePositionInTheMiddle()
    {
        Rect bounds = new Rect(-10f, -20f, 400f, 200f);
        Vector2 target = new Vector2(55f, 12f);
        Vector2 pan = math.PanToCenter(target, bounds, 3f);
        Vector2 atMiddle = math.ViewToWorld(Vector2.zero, pan, 3f, bounds);
        Assert.AreEqual(target.x, atMiddle.x, 0.001f);
        Assert.AreEqual(target.y, atMiddle.y, 0.001f);
    }

    [Test]
    public void Visibility_FadesAtTheEdgesOfItsRange()
    {
        Vector2 range = new Vector2(2f, 6f);
        Assert.AreEqual(0f, math.Visibility(1f, range, 0.5f), "Too far out.");
        Assert.AreEqual(0.5f, math.Visibility(1.75f, range, 0.5f), 0.0001f, "Fading in.");
        Assert.AreEqual(1f, math.Visibility(4f, range, 0.5f), "Inside.");
        Assert.AreEqual(0f, math.Visibility(7f, range, 0.5f), "Too close.");
        Assert.AreEqual(1f, math.Visibility(50f, new Vector2(2f, 0f), 0.5f), "No upper limit.");
    }

    [Test]
    public void Completion_AddsUpAndRoundsDown()
    {
        MapCompletion completion = new MapCompletion();
        completion.Add(1, 4);  // statues
        completion.Add(4, 9);  // chests
        completion.Add(1, 2);  // quests

        Assert.AreEqual(6, completion.Done);
        Assert.AreEqual(15, completion.Total);
        Assert.AreEqual(40, completion.Percent);
    }

    [Test]
    public void Completion_ShowsAHundredOnlyWhenEverythingIsDone()
    {
        MapCompletion completion = new MapCompletion();
        completion.Add(199, 200);
        Assert.AreEqual(99, completion.Percent);
    }

    [Test]
    public void SeaExtender_GrowsThePictureAndKeepsTheMapInPlace()
    {
        GameObject pictureObject = new GameObject("Picture", typeof(RectTransform));
        try
        {
            UnityEngine.UI.RawImage picture = pictureObject.AddComponent<UnityEngine.UI.RawImage>();
            new MapSeaExtender().Fit(picture, new Vector2(100f, 50f), new Vector2(20f, 10f));

            Assert.AreEqual(new Vector2(-20f, -10f), picture.rectTransform.offsetMin);
            Assert.AreEqual(new Vector2(20f, 10f), picture.rectTransform.offsetMax);
            Rect uv = picture.uvRect;
            Assert.AreEqual(-0.2f, uv.x, 1e-5f, "20 of 100 pixels added on the left.");
            Assert.AreEqual(1.4f, uv.width, 1e-5f);
            Assert.AreEqual(-0.2f, uv.y, 1e-5f, "10 of 50 pixels added below.");
            Assert.AreEqual(1.4f, uv.height, 1e-5f);
        }
        finally
        {
            Object.DestroyImmediate(pictureObject);
        }
    }

    [Test]
    public void NPCRules_MarkShopsUpgradesAndQuestGiversOnly()
    {
        NPCMapRules rules = new NPCMapRules();
        Item item = ScriptableObject.CreateInstance<Item>();
        Quest quest = ScriptableObject.CreateInstance<Quest>();
        NPCData vendor = MakeNPC(NPCClass.Vendor);
        vendor.VendorItems = new[] { item };
        NPCData refiner = MakeNPC(NPCClass.Refiner);
        NPCData questGiver = MakeNPC(NPCClass.Quest);
        questGiver.Quests = new System.Collections.Generic.List<Quest> { quest };
        NPCData guard = MakeNPC(NPCClass.Guard);
        NPCData emptyShop = MakeNPC(NPCClass.Vendor);
        try
        {
            Assert.IsTrue(rules.TryGetKind(vendor, out MapMarkerKind kind));
            Assert.AreEqual(MapMarkerKind.Vendor, kind);
            Assert.IsTrue(rules.TryGetKind(refiner, out kind));
            Assert.AreEqual(MapMarkerKind.Upgrades, kind);
            Assert.IsTrue(rules.TryGetKind(questGiver, out kind));
            Assert.AreEqual(MapMarkerKind.QuestGiver, kind);
            Assert.IsFalse(rules.TryGetKind(guard, out _), "Guards would only clutter the map.");
            Assert.IsFalse(rules.TryGetKind(emptyShop, out _), "A vendor with nothing to sell isn't a shop.");
            Assert.IsFalse(rules.TryGetKind(null, out _));
        }
        finally
        {
            foreach (Object asset in new Object[] { item, quest, vendor, refiner, questGiver, guard, emptyShop }) Object.DestroyImmediate(asset);
        }
    }

    [Test]
    public void EventDescriber_IdleTotemInvitesAStart()
    {
        MapEventSummary idle = new MapEventSummary { Id = 7, Position = new Vector2(3f, 4f) };
        MapMarkerRecord record = new MapEventDescriber().Describe(idle, 100d);

        Assert.AreEqual(MapMarkerKind.Totem, record.Kind);
        Assert.AreEqual("event:7", record.Id);
        Assert.AreEqual(new Vector2(3f, 4f), record.Position);
        StringAssert.Contains("start", record.Description);
    }

    [Test]
    public void EventDescriber_RunningEventShowsProgressAndTimeLeft()
    {
        MapEventSummary running = new MapEventSummary { Id = 7, Name = "Crab Swarm", Progress = 2, Goal = 5, EndsAt = 175d };
        MapEventDescriber describer = new MapEventDescriber();
        MapMarkerRecord record = describer.Describe(running, 100d);

        Assert.AreEqual(MapMarkerKind.Event, record.Kind);
        Assert.AreEqual("Crab Swarm", record.DisplayName);
        Assert.AreNotEqual("event:7", record.Id, "A new Id once running, so the marker pops when the event starts.");
        StringAssert.Contains("2/5", record.Description);
        StringAssert.Contains("1:15", record.Description);
        Assert.AreEqual(0, describer.SecondsLeft(running, 200d), "Never below zero.");
    }

    [Test]
    public void QuestLook_WithoutAQuestHidesOnlyQuestOnlyNPCs()
    {
        QuestMarkerLook villager = new QuestMarkerLook(null, new NPCMapInfo(null, null, null, true));
        QuestMarkerLook vendor = new QuestMarkerLook(null, new NPCMapInfo(null, null, null, false));

        Assert.IsTrue(villager.IsHidden, "A villager is only on the map while they have a quest for you.");
        Assert.IsFalse(vendor.IsHidden, "A vendor stays on the map with its shop icon.");
        Assert.IsNull(vendor.Icon, "No quest: the kind's own icon is kept.");
        Assert.AreEqual("", vendor.Note);
        villager.Dispose();
        vendor.Dispose();
    }

    private NPCData MakeNPC(NPCClass npcClass)
    {
        NPCData data = ScriptableObject.CreateInstance<NPCData>();
        data.npcClass = npcClass;
        data.NPCName = npcClass.ToString();
        return data;
    }

    [Test]
    public void AreaLocator_PicksTheNearestArea()
    {
        MapMarkerRecord[] markers =
        {
            new MapMarkerRecord { Kind = MapMarkerKind.Area, DisplayName = "Palm Fields", Position = new Vector2(0f, 0f) },
            new MapMarkerRecord { Kind = MapMarkerKind.Statue, DisplayName = "Statue", Position = new Vector2(9f, 0f) },
            new MapMarkerRecord { Kind = MapMarkerKind.Area, DisplayName = "Reef Watch", Position = new Vector2(20f, 0f) },
        };
        MapAreaLocator locator = new MapAreaLocator();

        Assert.AreEqual("Palm Fields", locator.FindArea(markers, new Vector2(9f, 0f)), "The statue nearer by isn't an area.");
        Assert.AreEqual("Reef Watch", locator.FindArea(markers, new Vector2(11f, 0f)));
    }

    [Test]
    public void AreaLocator_ReturnsNullWithoutAreas()
    {
        MapMarkerRecord[] markers = { new MapMarkerRecord { Kind = MapMarkerKind.Chest, DisplayName = "Chest" } };
        Assert.IsNull(new MapAreaLocator().FindArea(markers, Vector2.zero));
    }

    [Test]
    public void Completion_IgnoresEmptyAndOvercountedKinds()
    {
        MapCompletion completion = new MapCompletion();
        completion.Add(0, 0);
        completion.Add(5, 3);
        Assert.AreEqual(3, completion.Done);
        Assert.AreEqual(3, completion.Total);
    }
}
