using System.Collections.Generic;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Data;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Party and build management: inspect stats, equip gear, assign Passive Orbs, and compare inventory.
    /// </summary>
    public sealed class PartyBuildView
    {
        private readonly VisualElement root;
        private readonly System.Action uiClicked;
        private readonly VisualElement heroRow;
        private readonly Label heroName;
        private readonly Label heroMeta;
        private readonly Label inspectBody;
        private readonly VisualElement equipmentSlots;
        private readonly VisualElement passiveSlots;
        private readonly ScrollView inventoryList;
        private readonly Label compareBody;
        private readonly Label feedback;
        private readonly Button unequipWeapon;
        private readonly Button unequipArmor;
        private readonly Button unequipAccessory;

        private GameCatalog catalog;
        private PartyLoadout loadout;
        private string heroId = "brakka_s4";
        private string selectedItemId;
        private string selectedPassiveId;

        public PartyBuildView(VisualElement buildRoot, System.Action onUiClicked)
        {
            this.root = buildRoot;
            this.uiClicked = onUiClicked;
            this.heroRow = this.root.Q("build-hero-row");
            this.heroName = this.root.Q<Label>("build-hero-name");
            this.heroMeta = this.root.Q<Label>("build-hero-meta");
            this.inspectBody = this.root.Q<Label>("build-inspect-body");
            this.equipmentSlots = this.root.Q("build-equipment-slots");
            this.passiveSlots = this.root.Q("build-passive-slots");
            this.inventoryList = this.root.Q<ScrollView>("build-inventory");
            this.compareBody = this.root.Q<Label>("build-compare-body");
            this.feedback = this.root.Q<Label>("build-feedback");
            this.unequipWeapon = this.root.Q<Button>("build-unequip-weapon");
            this.unequipArmor = this.root.Q<Button>("build-unequip-armor");
            this.unequipAccessory = this.root.Q<Button>("build-unequip-accessory");
            this.BindButton(this.unequipWeapon, () => this.Unequip(EquipmentSlot.Weapon));
            this.BindButton(this.unequipArmor, () => this.Unequip(EquipmentSlot.Armor));
            this.BindButton(this.unequipAccessory, () => this.Unequip(EquipmentSlot.Accessory));
            if (this.inspectBody != null)
            {
                this.inspectBody.enableRichText = false;
            }

            if (this.compareBody != null)
            {
                this.compareBody.enableRichText = false;
            }
        }

        public void Show(GameCatalog gameCatalog, PartyLoadout partyLoadout)
        {
            this.catalog = gameCatalog;
            this.loadout = partyLoadout;
            this.Refresh();
        }

        public void Refresh()
        {
            if (this.catalog == null || this.loadout == null || this.root == null)
            {
                return;
            }

            this.RebuildHeroes();
            var build = this.loadout.Evaluate(this.heroId);
            if (this.heroName != null)
            {
                this.heroName.text = build.DisplayName;
            }

            if (this.heroMeta != null)
            {
                this.heroMeta.text = build.ClassName + "  ·  " + build.Roles;
            }

            if (this.inspectBody != null)
            {
                this.inspectBody.text = BuildInspector.Describe(this.catalog, build);
            }

            this.RebuildEquipment(build);
            this.RebuildPassives();
            this.RebuildInventory();
            this.RefreshCompare();
        }

        private void RebuildHeroes()
        {
            if (this.heroRow == null)
            {
                return;
            }

            this.heroRow.Clear();
            foreach (var id in PartyLoadout.Slice4HeroIds)
            {
                string heroDefId = id;
                var hero = this.catalog.Heroes[heroDefId];
                var button = new Button { text = hero.name };
                button.AddToClassList("build-hero-pick");
                button.EnableInClassList("selected", heroDefId == this.heroId);
                button.clicked += () =>
                {
                    this.uiClicked?.Invoke();
                    this.heroId = heroDefId;
                    this.selectedItemId = null;
                    this.selectedPassiveId = null;
                    this.Refresh();
                };
                this.heroRow.Add(button);
            }
        }

        private void RebuildEquipment(CharacterBuild build)
        {
            if (this.equipmentSlots == null)
            {
                return;
            }

            this.equipmentSlots.Clear();
            this.AddSlot("Weapon", this.loadout.EquippedItemId(this.heroId, EquipmentSlot.Weapon));
            this.AddSlot("Armor", this.loadout.EquippedItemId(this.heroId, EquipmentSlot.Armor));
            this.AddSlot("Accessory", this.loadout.EquippedItemId(this.heroId, EquipmentSlot.Accessory));
        }

        private void AddSlot(string slotName, string itemId)
        {
            var card = new VisualElement();
            card.AddToClassList("build-slot");
            var title = new Label(slotName);
            title.AddToClassList("build-slot-title");
            string body = "Empty";
            if (!string.IsNullOrEmpty(itemId) && this.catalog.Items.TryGetValue(itemId, out var item))
            {
                body = item.name;
            }

            var label = new Label(body);
            label.AddToClassList("build-slot-body");
            card.Add(title);
            card.Add(label);
            this.equipmentSlots.Add(card);
        }

        private void RebuildPassives()
        {
            if (this.passiveSlots == null)
            {
                return;
            }

            this.passiveSlots.Clear();
            var assigned = this.loadout.EnsureCharacter(this.heroId).PassiveOrbIds;
            if (assigned.Count == 0)
            {
                this.passiveSlots.Add(new Label("No Passive Orbs assigned."));
                return;
            }

            foreach (var passiveId in assigned)
            {
                string id = passiveId;
                var passive = this.catalog.Passives[id];
                var row = new VisualElement();
                row.AddToClassList("build-passive-row");
                row.Add(new Label(passive.name + " — " + passive.desc));
                var remove = new Button { text = "Remove" };
                remove.AddToClassList("build-small-action");
                remove.clicked += () =>
                {
                    this.uiClicked?.Invoke();
                    this.SetFeedback(this.loadout.TryUnassignPassive(this.heroId, id));
                    this.Refresh();
                };
                row.Add(remove);
                this.passiveSlots.Add(row);
            }
        }

        private void RebuildInventory()
        {
            if (this.inventoryList == null)
            {
                return;
            }

            this.inventoryList.Clear();
            foreach (var itemId in this.loadout.EquipmentPool)
            {
                string id = itemId;
                var item = this.catalog.Items[id];
                var button = new Button { text = item.name + "  ·  " + item.slot };
                button.AddToClassList("build-inventory-item");
                button.EnableInClassList("selected", id == this.selectedItemId);
                button.clicked += () =>
                {
                    this.uiClicked?.Invoke();
                    this.selectedItemId = id;
                    this.selectedPassiveId = null;
                    this.RefreshCompare();
                    this.Refresh();
                };
                this.inventoryList.Add(button);
            }

            foreach (var passiveId in this.loadout.PassivePool)
            {
                string id = passiveId;
                var passive = this.catalog.Passives[id];
                var button = new Button { text = passive.name + "  ·  passive" };
                button.AddToClassList("build-inventory-item");
                button.EnableInClassList("selected", id == this.selectedPassiveId);
                button.clicked += () =>
                {
                    this.uiClicked?.Invoke();
                    this.selectedPassiveId = id;
                    this.selectedItemId = null;
                    this.Refresh();
                };
                this.inventoryList.Add(button);
            }
        }

        private void RefreshCompare()
        {
            if (this.compareBody == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(this.selectedPassiveId) && this.catalog.Passives.TryGetValue(this.selectedPassiveId, out var passive))
            {
                this.compareBody.text = passive.name + "\n" + passive.desc + "\n\nAssign this Passive Orb to the selected character.";
                return;
            }

            if (string.IsNullOrEmpty(this.selectedItemId) || !this.catalog.Items.TryGetValue(this.selectedItemId, out var item))
            {
                this.compareBody.text = "Select equipment or a Passive Orb from the shared inventory.";
                return;
            }

            string equippedId = this.loadout.EquippedItemId(this.heroId, item.SlotKind);
            ItemDef equipped = null;
            if (!string.IsNullOrEmpty(equippedId))
            {
                this.catalog.Items.TryGetValue(equippedId, out equipped);
            }

            this.compareBody.text = BuildInspector.Compare(this.catalog, item, equipped);
        }

        public void EquipSelected()
        {
            if (!string.IsNullOrEmpty(this.selectedPassiveId))
            {
                this.SetFeedback(this.loadout.TryAssignPassive(this.heroId, this.selectedPassiveId));
                this.selectedPassiveId = null;
                this.Refresh();
                return;
            }

            if (string.IsNullOrEmpty(this.selectedItemId))
            {
                this.SetFeedback("Select an item first.");
                return;
            }

            this.SetFeedback(this.loadout.TryEquip(this.heroId, this.selectedItemId));
            this.selectedItemId = null;
            this.Refresh();
        }

        public void TransferSelected()
        {
            string nextHero = this.NextHeroId();
            if (!string.IsNullOrEmpty(this.selectedPassiveId))
            {
                this.SetFeedback(this.loadout.TryAssignPassive(this.heroId, this.selectedPassiveId));
                this.Refresh();
                return;
            }

            if (string.IsNullOrEmpty(this.selectedItemId) || !this.catalog.Items.TryGetValue(this.selectedItemId, out var item))
            {
                // Transfer currently equipped weapon to the next hero as a simple reassignment path.
                this.SetFeedback(this.loadout.TryTransferEquipment(this.heroId, nextHero, EquipmentSlot.Weapon));
                this.Refresh();
                return;
            }

            var equip = this.loadout.TryEquip(nextHero, this.selectedItemId);
            this.SetFeedback(equip);
            this.selectedItemId = null;
            this.Refresh();
        }

        private void Unequip(EquipmentSlot slot)
        {
            this.uiClicked?.Invoke();
            this.SetFeedback(this.loadout.TryUnequip(this.heroId, slot));
            this.Refresh();
        }

        private string NextHeroId()
        {
            var ids = PartyLoadout.Slice4HeroIds;
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == this.heroId)
                {
                    return ids[(i + 1) % ids.Length];
                }
            }

            return ids[0];
        }

        private void SetFeedback(CompatibilityResult result)
        {
            this.SetFeedback(result.IsCompatible ? "Build updated." : result.Reason);
        }

        private void SetFeedback(string text)
        {
            if (this.feedback != null)
            {
                this.feedback.text = text ?? "";
            }
        }

        private void BindButton(Button button, System.Action handler)
        {
            if (button == null)
            {
                return;
            }

            button.clicked += () =>
            {
                this.uiClicked?.Invoke();
                handler();
            };
        }
    }
}
