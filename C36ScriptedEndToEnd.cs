// TAC-83 C36 scripted end-to-end harness.
// Drives SampleScene with Input System mouse and keyboard events only.
using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Presentation.Shell;
using AppRoot = Tactics.Runtime.Presentation.Application;

var log = new StringBuilder();
int failures = 0;

void Pass(string name, bool ok, string detail)
{
    log.Append(ok ? "PASS" : "FAIL").Append(" | ").Append(name).Append(" | ").Append(detail).Append('\n');
    if (!ok)
    {
        failures++;
    }
}

async System.Threading.Tasks.Task Frames(int count)
{
    int frame = Time.frameCount;
    await Wait.Until(() => Time.frameCount >= frame + count, timeoutMs: 30000);
}

async System.Threading.Tasks.Task SaveStill(string path)
{
    await Frames(2);
    var texture = ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
    UnityEngine.Object.Destroy(texture);
    log.Append("STILL | ").Append(path).Append(" | ").Append(Screen.width).Append("x").Append(Screen.height).Append('\n');
}

var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
mouse.MakeCurrent();
var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
keyboard.MakeCurrent();

CombatHud Hud()
{
    return UnityEngine.Object.FindAnyObjectByType<CombatHud>();
}

GameSession Session()
{
    var app = UnityEngine.Object.FindAnyObjectByType<AppRoot>();
    var field = typeof(AppRoot).GetField("game", BindingFlags.Instance | BindingFlags.NonPublic);
    return field.GetValue(app) as GameSession;
}

HudIconTile FindCaption(VisualElement root, string caption)
{
    HudIconTile found = null;
    if (root == null)
    {
        return null;
    }

    root.Query<HudIconTile>().ForEach(tile =>
    {
        if (found == null && tile.Caption == caption)
        {
            found = tile;
        }
    });
    return found;
}

bool Shown(VisualElement element)
{
    if (element == null)
    {
        return false;
    }

    VisualElement current = element;
    while (current != null)
    {
        if (current.resolvedStyle.display == DisplayStyle.None)
        {
            return false;
        }

        current = current.parent;
    }

    return true;
}

async System.Threading.Tasks.Task Click(VisualElement element)
{
    if (element == null)
    {
        throw new Exception("missing click target");
    }

    await Frames(2);
    Rect bound = element.worldBound;
    if (float.IsNaN(bound.width) || bound.width < 8f || bound.height < 8f)
    {
        await Frames(8);
        bound = element.worldBound;
    }
    float clickY = bound.center.y;
    if (bound.yMax > Screen.height - 140f)
    {
        clickY = bound.yMin + 36f;
    }

    Vector2 screen = new Vector2(bound.center.x, Screen.height - clickY);
    InputSystem.QueueStateEvent(mouse, new MouseState { position = screen, buttons = 0 });
    InputSystem.Update();
    InputSystem.QueueStateEvent(mouse, new MouseState { position = screen, buttons = 1 });
    InputSystem.Update();
    InputSystem.QueueStateEvent(mouse, new MouseState { position = screen, buttons = 0 });
    InputSystem.Update();
    await Frames(8);
}

async System.Threading.Tasks.Task PressEscape()
{
    keyboard.MakeCurrent();
    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
    await Frames(3);
    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
    await Frames(8);
}

string EquipmentDump(CombatHud hud)
{
    string text = "";
    hud.Root.Q("build-equipment-slots").Query<HudIconTile>().ForEach(tile =>
    {
        text += (tile.Caption ?? "") + ";";
    });
    return text;
}

void AssertPrepareRestored(string step)
{
    var hud = Hud();
    var prepare = hud.Root.Q("prepare-screen");
    var title = hud.Root.Q<Label>("party-build-title");
    var seats = hud.Root.Q("prepare-seats");
    var stash = hud.Root.Q("build-stash-column");
    var inventory = hud.Root.Q("build-inventory-column");
    bool opaque = prepare != null
        && prepare.ClassListContains("visible")
        && prepare.ClassListContains("town-prepare")
        && prepare.resolvedStyle.backgroundColor.a >= 0.99f;
    bool packing = Shown(seats) && Shown(stash) && Shown(inventory);
    Pass(
        step + " shows Prepare",
        !hud.IsPartyOpen
            && title != null
            && title.text == "Prepare"
            && opaque
            && packing,
        "partyOpen=" + hud.IsPartyOpen
            + " heading=" + (title != null ? title.text : "null")
            + " opaque=" + opaque
            + " packing=" + packing
            + " bgA=" + (prepare != null ? prepare.resolvedStyle.backgroundColor.a.ToString("0.00") : "null"));
}

bool InventoryHas(GameSession session, string itemName)
{
    if (session == null)
    {
        return false;
    }

    for (int i = 0; i < session.Party.Inventory.SlotCount; i++)
    {
        var item = session.Party.Inventory.ItemAt(i);
        if (item != null && item.Template != null && item.Template.Name == itemName)
        {
            return true;
        }
    }

    return false;
}

bool MemberHasWeapon(GameSession session, string memberName, string weaponName)
{
    if (session == null)
    {
        return false;
    }

    for (int i = 0; i < session.Party.PartyMembers.Count; i++)
    {
        var member = session.Party.PartyMembers[i];
        if (member.DisplayName != memberName)
        {
            continue;
        }

        var weapon = session.Party.EquippedItem(member, Tactics.Runtime.Domain.Items.EquipmentSlot.Weapon);
        return weapon != null && weapon.Name == weaponName;
    }

    return false;
}

bool InventoryTileVisible(string caption)
{
    var tile = FindCaption(Hud().Root.Q("build-inventory"), caption);
    return tile != null && Shown(tile);
}

async System.Threading.Tasks.Task WaitForInventoryTile(string caption)
{
    await Frames(12);
}

void AssertPackedAndLoadout(string step, string packedItem, string changedMember, string removedWeapon)
{
    var session = Session();
    bool potionHeld = InventoryHas(session, packedItem);
    bool potionShown = InventoryTileVisible(packedItem);
    bool weaponRemoved = !MemberHasWeapon(session, changedMember, removedWeapon);
    bool weaponInInventory = InventoryHas(session, removedWeapon);
    bool weaponShown = InventoryTileVisible(removedWeapon);
    Pass(
        step + " packed item persists",
        potionHeld && potionShown,
        "sessionInventoryHasPotion=" + potionHeld + " inventoryShowsPotion=" + potionShown);
    Pass(
        step + " loadout change persists",
        weaponRemoved && weaponInInventory && weaponShown,
        "member=" + changedMember
            + " weaponRemoved=" + weaponRemoved
            + " weaponInInventory=" + weaponInInventory
            + " inventoryShowsWeapon=" + weaponShown);
}

// Game view 1920x1080
var gvType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
var gv = EditorWindow.GetWindow(gvType);
gv.Show();
gv.Focus();
gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(gv, 3, null);
await Frames(6);
Pass("screen is 1920x1080", Screen.width == 1920 && Screen.height == 1080, Screen.width + "x" + Screen.height);

var hud = Hud();
Pass("SampleScene HUD present", hud != null && hud.Root != null, hud != null ? "hud" : "missing");

await Click(hud.Root.Q<Button>("title-start"));
hud = Hud();
Pass("Title New Game opens Town", hud.Root.Q("town-screen").ClassListContains("visible"), "town");

await Click(hud.Root.Q<Button>("town-prepare"));
hud = Hud();
AssertPrepareRestored("Town entry");

await Click(hud.Root.Q<Button>("hud-party"));
hud = Hud();
Pass(
    "Party opens from Prepare",
    hud.IsPartyOpen && hud.Root.Q<Label>("party-build-title").text == "Party",
    "heading=" + hud.Root.Q<Label>("party-build-title").text);

await Frames(20);
Pass(
    "Health Potion is in Stash",
    FindCaption(Hud().Root.Q("build-stash"), "Health Potion") != null,
    "stash potion");

var potionTile = FindCaption(Hud().Root.Q("build-stash"), "Health Potion");
var stashScroll = Hud().Root.Q<ScrollView>("build-stash");
if (stashScroll != null)
{
    stashScroll.ScrollTo(potionTile);
    await Frames(4);
}

await Click(FindCaption(Hud().Root.Q("build-stash"), "Health Potion"));
hud = Hud();
await WaitForInventoryTile("Health Potion");
Pass(
    "Inventory shows packed Health Potion",
    InventoryTileVisible("Health Potion"),
    "feedback=" + hud.Root.Q<Label>("build-feedback").text
        + " visible=" + InventoryTileVisible("Health Potion"));

// Keep Inventory on All so the packed consumable and later unequipped Weapon stay visible.
Button inventoryAll = null;
Hud().Root.Q("build-inventory-column").Query<Button>().ForEach(button =>
{
    if (inventoryAll == null && button.text == "All")
    {
        inventoryAll = button;
    }
});
if (inventoryAll != null)
{
    await Click(inventoryAll);
}

string equipmentBefore = EquipmentDump(Hud());
await Frames(12);

HudIconTile equipped = null;
Hud().Root.Q("build-equipment-slots").Query<HudIconTile>().ForEach(tile =>
{
    if (equipped == null && !string.IsNullOrEmpty(tile.Caption))
    {
        equipped = tile;
    }
});
string unequippedCaption = equipped.Caption;
string changedMember = Hud().PartyLoadout != null && Hud().PartyLoadout.SelectedPartyMember != null
    ? Hud().PartyLoadout.SelectedPartyMember.DisplayName
    : "";
await Click(equipped);
await WaitForInventoryTile(unequippedCaption);
hud = Hud();
string equipmentAfter = EquipmentDump(hud);
var sessionAfterChange = Session();
Pass(
    "paperdoll Loadout changed",
    equipmentAfter != equipmentBefore
        && !MemberHasWeapon(sessionAfterChange, changedMember, unequippedCaption)
        && InventoryHas(sessionAfterChange, unequippedCaption),
    "before=" + equipmentBefore + " after=" + equipmentAfter + " moved=" + unequippedCaption + " member=" + changedMember);

// Close button
await Click(Hud().Root.Q<Button>("build-close"));
await WaitForInventoryTile("Health Potion");
await WaitForInventoryTile(unequippedCaption);
AssertPrepareRestored("Party Close button");
AssertPackedAndLoadout("Party Close button", "Health Potion", changedMember, unequippedCaption);
await Click(Hud().Root.Q("prepare-seat-0"));
await SaveStill("/tmp/tac83-c36/c36-after-close-button.png");

// HUD Party toggle
await Click(Hud().Root.Q<Button>("hud-party"));
Pass("Party reopens before HUD toggle close", Hud().IsPartyOpen, "partyOpen=" + Hud().IsPartyOpen);
Pass(
    "Party reopen before HUD toggle still shows packed Inventory",
    InventoryTileVisible("Health Potion") && InventoryTileVisible(unequippedCaption),
    "potion=" + InventoryTileVisible("Health Potion") + " weapon=" + InventoryTileVisible(unequippedCaption));
await Click(Hud().Root.Q<Button>("hud-party"));
await WaitForInventoryTile("Health Potion");
await WaitForInventoryTile(unequippedCaption);
AssertPrepareRestored("HUD Party toggle");
AssertPackedAndLoadout("HUD Party toggle", "Health Potion", changedMember, unequippedCaption);
await Click(Hud().Root.Q("prepare-seat-2"));
await SaveStill("/tmp/tac83-c36/c36-after-hud-toggle.png");

// Escape
await Click(Hud().Root.Q<Button>("hud-party"));
Pass("Party reopens before Escape close", Hud().IsPartyOpen, "partyOpen=" + Hud().IsPartyOpen);
Pass(
    "Party reopen before Escape still shows packed Inventory",
    InventoryTileVisible("Health Potion") && InventoryTileVisible(unequippedCaption),
    "potion=" + InventoryTileVisible("Health Potion") + " weapon=" + InventoryTileVisible(unequippedCaption));
await PressEscape();
await WaitForInventoryTile("Health Potion");
await WaitForInventoryTile(unequippedCaption);
AssertPrepareRestored("Escape");
AssertPackedAndLoadout("Escape", "Health Potion", changedMember, unequippedCaption);
await Click(Hud().Root.Q("prepare-seat-1"));
await SaveStill("/tmp/tac83-c36/c36-after-escape.png");

// Return to Town and re-enter Prepare
await Click(Hud().Root.Q<Button>("prepare-return-town"));
hud = Hud();
Pass("Return to Town shows Town", hud.Root.Q("town-screen").ClassListContains("visible"), "town");
await Click(Hud().Root.Q<Button>("town-prepare"));
await WaitForInventoryTile("Health Potion");
await WaitForInventoryTile(unequippedCaption);
AssertPrepareRestored("Prepare re-entry");
AssertPackedAndLoadout("Prepare re-entry", "Health Potion", changedMember, unequippedCaption);
await Click(Hud().Root.Q("prepare-seat-0"));
Button reentryConsumables = null;
Hud().Root.Q("build-inventory-column").Query<Button>().ForEach(button =>
{
    if (reentryConsumables == null && button.text == "Consumables")
    {
        reentryConsumables = button;
    }
});
if (reentryConsumables != null)
{
    await Click(reentryConsumables);
}

Pass(
    "Prepare re-entry Inventory still shows packed Health Potion",
    InventoryTileVisible("Health Potion"),
    "visible=" + InventoryTileVisible("Health Potion"));
await SaveStill("/tmp/tac83-c36/c36-after-prepare-reentry.png");

// Embark once
var session = Session();
bool startedBefore = session != null && session.Adventure != null && session.Adventure.IsStarted;
await Click(Hud().Root.Q<Button>("prepare-start-combat"));
await Frames(10);
hud = Hud();
session = Session();
bool outset = hud.Root.Q("outset-screen") != null && hud.Root.Q("outset-screen").ClassListContains("visible");
bool startedAfter = session != null && session.Adventure != null && session.Adventure.IsStarted;
bool carried = InventoryHas(session, "Health Potion");
bool loadoutCarried = session != null
    && !MemberHasWeapon(session, changedMember, unequippedCaption)
    && InventoryHas(session, unequippedCaption);
Pass(
    "Embark carries loadout change",
    loadoutCarried,
    "member=" + changedMember + " unequipped=" + unequippedCaption + " equipmentAfter=" + equipmentAfter);
Pass("Embark starts Outset", outset && startedAfter && !startedBefore, "outset=" + outset + " started=" + startedAfter);
Pass("Embark carries packed Health Potion", carried, "carried=" + carried);
Pass("Embark happened once", startedAfter && outset && !startedBefore, "startedBefore=" + startedBefore);

// Second embark click must not be required; confirm still on Outset.
Pass("Outset remains after one Embark", hud.Root.Q("outset-screen").ClassListContains("visible"), "outset");
await SaveStill("/tmp/tac83-c36/c36-outset.png");

log.Append(failures == 0 ? "RESULT PASS\n" : "RESULT FAIL\n");
log.Append("failures=").Append(failures).Append('\n');
System.IO.File.WriteAllText("/tmp/tac83-c36/c36-run-log.txt", log.ToString());
return log.ToString();
