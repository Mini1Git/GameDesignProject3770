using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[Serializable]
public class inventoryStatRow
{
    public Stats stat;
    public Button selectButton;
    public Button increaseButton;
    public TMP_Text valueText;
}

public class inventoryUI : MonoBehaviour
{
    public inventory playerInventory;
    public GameObject panel;
    public Image dragIcon;
    [Header("Inventory skin")]
    public Sprite windowSprite;
    public Sprite buttonSprite;
    public Sprite slotSprite;
    public Sprite selectionSprite;
    [SerializeField, HideInInspector] Image informationFrame;
    [SerializeField, HideInInspector] Image selectionFrame;
    [Header("Shared information area")]
    public TMP_Text informationTitle;
    public TMP_Text informationBody;
    public ScrollRect informationScroll;
    public Image informationIcon;
    public Button actionButton;
    public TMP_Text actionText;
    public Button dropButton;
    public Button closeButton;
    public TMP_Text statusText;
    [Header("Existing progression systems")]
    public TMP_Text levelText;
    public TMP_Text statPointsText;
    public TMP_Text skillPointsText;
    public inventoryStatRow[] statRows = Array.Empty<inventoryStatRow>();
    public float weaponIconTilt = -45f;
    public float hoverScale = 1.05f;
    public float hoverAlpha = 0.95f;
    public float hoverDuration = 0.1f;
    public Color slotColor = new Color(0.18f, 0.18f, 0.2f, 0.95f);
    public Color quickSlotColor = new Color(0.32f, 0.25f, 0.16f, 0.95f);
    public Color spellSlotColor = new Color(0.17f, 0.2f, 0.36f, 0.95f);
    public Color activeSlotColor = new Color(0.85f, 0.68f, 0.3f, 1f);
    public Color blockedSlotColor = new Color(0.08f, 0.08f, 0.08f, 0.6f);
    public bool isOpen { get; private set; }

    PlayerInput playerInput;
    inventorySlot[] slots;
    skillButton[] skills;
    inventorySlot dragSource;
    inventorySlot selectedSlot;
    skillButton selectedSkill;
    Stats selectedStat;
    enum Selection { None, Item, Stat, Skill }
    Selection selection;
    player playerController;
    LevelingSystem leveling;
    SkillSystem skillSystem;

    void Awake()
    {
        playerInput = new PlayerInput();
        slots = GetComponentsInChildren<inventorySlot>(true);
        skills = GetComponentsInChildren<skillButton>(true);
        ApplySkin((image, sprite) => image.sprite = sprite);
        if (playerInventory == null) playerInventory = FindAnyObjectByType<inventory>();
        if (playerInventory == null) { enabled = false; return; }
        playerController = playerInventory.GetComponent<player>();
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }
    // The Inspector uses these same bindings to preview and save sprite changes.
    public void ApplySkin(Action<Image, Sprite> assign)
    {
        if (panel != null && panel.TryGetComponent<Image>(out var window)) assign(window, windowSprite);
        if (informationFrame != null) assign(informationFrame, windowSprite);
        foreach (Button button in GetComponentsInChildren<Button>(true))
            if (button.targetGraphic is Image background) assign(background, buttonSprite);
        foreach (inventorySlot slot in GetComponentsInChildren<inventorySlot>(true))
            if (slot.background != null) assign(slot.background, slotSprite);
        if (selectionFrame != null) assign(selectionFrame, selectionSprite);
    }
    void OnEnable()
    {
        playerInput.PlayerGame.toggleInventory.performed += onToggleInventory;
        playerInput.Enable();
        playerInventory.onChanged += refresh;
    }
    void Start()
    {
        leveling = LevelingSystem.Instance;
        skillSystem = SkillSystem.Instance;
        if (leveling != null) leveling.onChanged += refresh;
        if (skillSystem != null) skillSystem.onChanged += refresh;
        foreach (inventoryStatRow row in statRows)
        {
            Stats stat = row.stat;
            if (row.selectButton != null) row.selectButton.onClick.AddListener(() => selectStat(stat));
            if (row.increaseButton != null) row.increaseButton.onClick.AddListener(() => IncreaseStat(stat));
        }
        if (actionButton != null) actionButton.onClick.AddListener(PerformSelectedAction);
        if (dropButton != null) dropButton.onClick.AddListener(DropSelected);
        if (closeButton != null) closeButton.onClick.AddListener(() => setOpen(false));
        setOpen(false);
        refresh();
    }
    void OnDisable()
    {
        if (playerInput == null) return;
        playerInput.PlayerGame.toggleInventory.performed -= onToggleInventory;
        playerInput.Disable();
        if (playerInventory != null) playerInventory.onChanged -= refresh;
        if (isOpen && playerController != null) playerController.canAct = true;
    }
    void OnDestroy()
    {
        if (leveling != null) leveling.onChanged -= refresh;
        if (skillSystem != null) skillSystem.onChanged -= refresh;
        playerInput?.Dispose();
    }
    void onToggleInventory(InputAction.CallbackContext ctx)
    {
        if (!pauseMenu.GameIsPaused && Time.timeScale > 0) setOpen(!isOpen);
    }
    public void setOpen(bool open)
    {
        isOpen = open;
        dragSource = null;
        if (dragIcon != null) dragIcon.gameObject.SetActive(false);
        panel.SetActive(open);
        playerController.canAct = !open;
        if (open)
        {
            playerController.isSprinting = false;
            playerController.isDashing = false;
            playerController.GetComponent<PlayerMeleeAttack>()?.CancelAttack();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            refresh();
        }
        else if (playerController.newCamControls)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
    public void refresh()
    {
        if (!isOpen || playerInventory == null) return;
        itemData dragged = dragSource == null ? null : playerInventory.getItem(dragSource.group, dragSource.index);
        foreach (inventorySlot slot in slots)
        {
            itemData item = playerInventory.getItem(slot.group, slot.index);
            slot.show(item, getSlotColor(slot, dragged), slot == dragSource, getIconRotation(item));
        }
        if (selectionFrame != null)
        {
            bool inspectingSlot = selection == Selection.Item && selectedSlot != null;
            if (inspectingSlot && selectionFrame.transform.parent != selectedSlot.transform)
                selectionFrame.rectTransform.SetParent(selectedSlot.transform, false);
            selectionFrame.enabled = inspectingSlot && selectionSprite != null;
        }
        if (leveling != null)
        {
            if (levelText != null) levelText.text = $"Level {leveling.currentLevel}   XP {leveling.currentXP} / {leveling.xpToNextLVL}";
            if (statPointsText != null) statPointsText.text = $"Attribute points: {leveling.availableStatPoints}";
            foreach (inventoryStatRow row in statRows)
            {
                if (row.valueText != null) row.valueText.text = leveling.getPlayerStat(row.stat).ToString();
                if (row.increaseButton != null) row.increaseButton.interactable = leveling.availableStatPoints > 0;
            }
        }
        if (skillPointsText != null && skillSystem != null) skillPointsText.text = $"Skill points: {skillSystem.availableSkillPoints}";
        foreach (skillButton skill in skills) skill.applyColoursInEditor();
        RefreshInformation();
    }
    Quaternion getIconRotation(itemData item) { return Quaternion.Euler(0, 0, item is weaponData ? weaponIconTilt : 0); }
    Color getSlotColor(inventorySlot slot, itemData dragged)
    {
        if (dragged != null && !playerInventory.canMove(dragSource.group, dragSource.index, slot.group, slot.index)) return blockedSlotColor;
        if (slot.group == slotGroup.quick) return slot.index == playerInventory.activeQuickSlot ? activeSlotColor : quickSlotColor;
        if (slot.group == slotGroup.spell) return slot.index == playerInventory.activeSpellSlot ? activeSlotColor : spellSlotColor;
        return slotColor;
    }
    public void selectItem(inventorySlot slot)
    {
        selectedSlot = slot;
        Inspect(Selection.Item);
    }
    public void selectStat(Stats stat) { selectedStat = stat; Inspect(Selection.Stat); }
    public void selectSkill(skillButton skill) { selectedSkill = skill; Inspect(Selection.Skill); }
    void Inspect(Selection target)
    {
        selection = target;
        ShowStatus("");
        refresh();
        if (informationScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            informationScroll.StopMovement();
            informationScroll.verticalNormalizedPosition = 1;
        }
    }
    void IncreaseStat(Stats stat)
    {
        if (leveling != null && leveling.TryIncreaseStat(stat)) ShowStatus(stat + " increased.");
    }
    public void ShowStatus(string message) { if (statusText != null) statusText.text = message; }

    void RefreshInformation()
    {
        if (informationTitle == null || informationBody == null) return;
        if (informationIcon != null) informationIcon.enabled = false;
        if (actionButton != null) actionButton.gameObject.SetActive(false);
        if (dropButton != null) dropButton.gameObject.SetActive(false);
        informationTitle.text = "Information";
        informationBody.text = "Select an item, weapon, spell, attribute or skill.\n\nClicking selects only. Use the action buttons or drag items to change equipment.";
        if (selection == Selection.Item && selectedSlot != null)
        {
            itemData item = playerInventory.getItem(selectedSlot.group, selectedSlot.index);
            if (item == null) return;
            informationTitle.text = item.itemName;
            if (informationIcon != null) { informationIcon.sprite = item.icon; informationIcon.enabled = item.icon != null; }
            informationBody.text = DescribeItem(item);
            if (dropButton != null) dropButton.gameObject.SetActive(true);
            if (item is consumableData) SetAction("Use one", true);
            else if (item is weaponData) SetAction(selectedSlot.group == slotGroup.quick ? "Select carried weapon" : "Equip in active weapon slot", selectedSlot.group != slotGroup.quick || selectedSlot.index != playerInventory.activeQuickSlot);
            else if (item is spell_SO) SetAction(selectedSlot.group == slotGroup.spell ? "Select equipped spell" : "Equip in active spell slot", selectedSlot.group != slotGroup.spell || selectedSlot.index != playerInventory.activeSpellSlot);
        }
        else if (selection == Selection.Stat && leveling != null)
        {
            informationTitle.text = selectedStat.ToString();
            informationBody.text = DescribeStat(selectedStat);
        }
        else if (selection == Selection.Skill && selectedSkill != null && selectedSkill.associatedSkill != null && skillSystem != null && leveling != null)
        {
            skill_SO skill = selectedSkill.associatedSkill;
            informationTitle.text = skill.skillName;
            bool learned = skillSystem.skillsDictionary.TryGetValue(skill, out bool unlocked) && unlocked;
            var text = new StringBuilder(SkillDescription(skill));
            text.Append("\n\nRequirements:\n");
            bool meets = true;
            foreach (var requirement in skill.requiredStats)
            {
                int actual = leveling.getPlayerStat(requirement.Key);
                text.AppendLine($"{requirement.Key}: {actual} / {requirement.Value}");
                if (actual < requirement.Value) meets = false;
            }
            if (skill.requiredStats.Count == 0) text.AppendLine("None");
            text.Append(learned ? "\nAlready learned." : "\nCost: 1 skill point.");
            informationBody.text = text.ToString();
            SetAction(learned ? "Learned" : "Learn skill", !learned && meets && skillSystem.availableSkillPoints > 0);
        }
    }
    void SetAction(string label, bool enabled)
    {
        if (actionButton == null) return;
        actionButton.gameObject.SetActive(true);
        actionButton.interactable = enabled;
        if (actionText != null) actionText.text = label;
    }
    string DescribeItem(itemData item)
    {
        var text = new StringBuilder();
        if (item is weaponData weapon)
        {
            float basis = Mathf.Max(1, weapon.baseDamage), bonus = weapon.GetDamage(leveling) - basis;
            text.AppendLine($"T{weapon.tier}  |  {weapon.attackShape}");
            string attackDescription = weapon.attackShape switch
            {
                AttackShape.Circle => "Strikes targets within a circle around the impact point.",
                AttackShape.Thrust => "Strikes forward along the path of the weapon.",
                _ => "Hits targets along the arc of the swing."
            };
            text.AppendLine(string.IsNullOrWhiteSpace(item.description) ? attackDescription : item.description);
            text.AppendLine($"\nLIGHT DAMAGE\nBase: {basis:0.##}\nCharacter bonus: +{bonus:0.##}\nFinal: {weapon.GetLightDamage(leveling)}");
            text.AppendLine("Final damage uses the same rounding as combat.");
            int charged = Mathf.Max(1, Mathf.RoundToInt(weapon.GetLightDamage(leveling) * Mathf.Max(1f, weapon.chargedDamageMultiplier) * Mathf.Max(1, weapon.fullChargeDamageMultiplier)));
            text.AppendLine($"\nFull-charge damage per hit: {charged}\nAttack speed multiplier: {weapon.attackSpeed:0.##}x\nLight stamina cost: {weapon.lightStaminaCost}\nFull-charge total stamina: {weapon.staminaCost}\nFull-charge time: {weapon.fullChargeDuration:0.##} s");
            if (weapon.chargedHitWindows != null && weapon.chargedHitWindows.Length > 1) text.AppendLine($"Heavy attack hit windows: {weapon.chargedHitWindows.Length}");
        }
        else if (item is spell_SO spell)
        {
            text.AppendLine("Spell  |  " + spell.elementType);
            text.AppendLine(string.IsNullOrWhiteSpace(spell.spellDescription) ? item.description : spell.spellDescription);
            text.AppendLine($"\nBase damage: {spell.damage}\nMana cost: {spell.manaCost}\nEffect duration: {spell.debuffDuration:0.##} s");
        }
        else if (item is consumableData consumable)
        {
            text.AppendLine("Consumable");
            text.AppendLine(item.description);
            text.AppendLine($"\nRestores {consumable.restoreAmount:0.##} + {consumable.restoreMaxFraction * 100:0.##}% of maximum {consumable.resource}.\nQuantity: {playerInventory.GetQuantity(selectedSlot.group, selectedSlot.index)} / {consumable.MaxStack}\nUsed immediately. Not consumed when the resource is full.");
        }
        else text.Append(item.description);
        return text.ToString();
    }
    string DescribeStat(Stats stat)
    {
        string effect;
        switch (stat)
        {
            case Stats.Strength: effect = "Increases melee weapon damage with diminishing returns. Weapon details separate base damage, character bonus and final damage."; break;
            case Stats.Vitality: effect = $"Increases maximum health.\nCurrent maximum: {playerController.maxHealth:0.##}\nHealth per added point: {playerController.healthGrowthRate:0.##}"; break;
            case Stats.Agility: effect = "Increases movement speed with diminishing returns up to the movement bonus cap. It does not increase the current weapon attack speed multiplier."; break;
            case Stats.Magic: effect = $"Increases maximum mana.\nCurrent maximum: {playerController.maxMana:0.##}\nMana per added point: {playerController.manaGrowthRate:0.##}\nIt does not directly increase current spell damage."; break;
            default: effect = $"Increases maximum stamina, allowing more attacks, sprinting and dashes before resting.\nCurrent maximum: {playerController.maxStamina:0.##}\nStamina per added point: {playerController.staminaGrowthRate:0.##}\nStamina recovery speed is controlled separately."; break;
        }
        return $"Current value: {leveling.getPlayerStat(stat)}\n\n{effect}\n\nSome skills also require this attribute. Selecting an attribute spends no points; use its + button to increase it.";
    }
    string SkillDescription(skill_SO skill)
    {
        switch (skill.name.ToLowerInvariant())
        {
            case "dash": return "Unlocks the existing dash action (Space). Dashing consumes stamina.";
            case "sprint": return "Unlocks the existing sprint action (Shift). Sprinting consumes stamina.";
            case "hpregen": return $"Enables passive health regeneration at {playerController.healthRegenAmount:0.###} health per second.";
            case "manaregen": return "Improves the existing passive mana regeneration rate.";
            case "staminaregen": return "Improves stamina regeneration. Existing recovery delays and attack restrictions still apply.";
            default: return skill.skillName;
        }
    }
    void PerformSelectedAction()
    {
        if (!isOpen) return;
        if (selection == Selection.Skill && selectedSkill != null) { selectedSkill.skillCheck(); return; }
        if (selection != Selection.Item || selectedSlot == null) return;
        itemData item = playerInventory.getItem(selectedSlot.group, selectedSlot.index);
        if (item is consumableData)
        {
            bool used = playerInventory.UseItem(selectedSlot.group, selectedSlot.index);
            ShowStatus(used ? "Consumed one item." : "No resource restored; item was not consumed.");
            return;
        }
        slotGroup group = item is weaponData ? slotGroup.quick : slotGroup.spell;
        if (selectedSlot.group == group)
        {
            if (group == slotGroup.quick) playerInventory.activeQuickSlot = selectedSlot.index;
            else playerInventory.activeSpellSlot = selectedSlot.index;
            playerInventory.NotifyChanged();
            return;
        }
        int index = group == slotGroup.quick ? playerInventory.activeQuickSlot : playerInventory.activeSpellSlot;
        playerInventory.moveItem(selectedSlot.group, selectedSlot.index, group, index);
        foreach (inventorySlot slot in slots) if (slot.group == group && slot.index == index) { selectedSlot = slot; break; }
        refresh();
    }
    void DropSelected()
    {
        if (isOpen && selection == Selection.Item && selectedSlot != null) playerInventory.dropItem(selectedSlot.group, selectedSlot.index);
    }
    public void beginDrag(inventorySlot slot, Vector2 position)
    {
        if (!isOpen) return;
        itemData item = playerInventory.getItem(slot.group, slot.index);
        if (item == null) return;
        selectItem(slot);
        dragSource = slot;
        dragIcon.sprite = item.icon;
        dragIcon.enabled = item.icon != null;
        dragIcon.rectTransform.localRotation = getIconRotation(item);
        dragIcon.transform.position = position;
        dragIcon.gameObject.SetActive(true);
        refresh();
    }
    public void drag(Vector2 position) { if (dragSource != null) dragIcon.transform.position = position; }
    public void drop(inventorySlot target)
    {
        if (dragSource == null) return;
        selectedSlot = target;
        playerInventory.moveItem(dragSource.group, dragSource.index, target.group, target.index);
    }
    public void endDrag(Vector2 position)
    {
        bool outside = !RectTransformUtility.RectangleContainsScreenPoint(panel.GetComponent<RectTransform>(), position);
        if (dragSource != null && outside) playerInventory.dropItem(dragSource.group, dragSource.index);
        dragSource = null;
        dragIcon.gameObject.SetActive(false);
        refresh();
    }
}
