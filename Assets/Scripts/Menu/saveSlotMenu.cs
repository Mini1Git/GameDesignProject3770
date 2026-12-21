using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The "pick a save slot" screen, built from code. Used by:
// - the pause menu's Save button (save mode): empty slot = save straight away,
//   taken slot = "Overwrite data?" with Yes / No
// - the pause menu's Load button and the main menu's Load Game button (load mode):
//   empty slots can't be clicked
public class saveSlotMenu : MonoBehaviour
{
    enum Mode { Save, Load }

    Mode mode;
    TextMeshProUGUI title;
    TextMeshProUGUI message;
    Button[] slotButtons = new Button[saveSystem.slotCount];
    TextMeshProUGUI[] slotLabels = new TextMeshProUGUI[saveSystem.slotCount];
    GameObject slotList;
    GameObject overwriteBox;
    int pendingSlot;

    // the menu underneath sets these so it can hide its own buttons while this is open
    public System.Action onOpened;
    public System.Action onClosed;

    // builds the menu as a full screen panel inside parent (hidden until opened)
    public static saveSlotMenu Create(Transform parent)
    {
        GameObject root = menuUI.MakePanel(parent, "SaveSlotMenu", new Color(0f, 0f, 0f, 0.85f));
        saveSlotMenu menu = root.AddComponent<saveSlotMenu>();
        menu.Build();
        root.SetActive(false);
        return menu;
    }

    void Build()
    {
        // the 3 slots + back button
        slotList = new GameObject("SlotList", typeof(RectTransform));
        slotList.transform.SetParent(transform, false);
        menuUI.Stretch(slotList.GetComponent<RectTransform>());
        Transform column = menuUI.MakeColumn(slotList.transform, "Column", 900, 700);
        title = menuUI.MakeTitle(column, "SAVE GAME", 64);

        for (int i = 0; i < saveSystem.slotCount; i++)
        {
            int slot = i + 1; // copy for the button click
            slotButtons[i] = menuUI.MakeButton(column, "Slot" + slot, "", () => SlotClicked(slot), 110, 34);
            slotLabels[i] = slotButtons[i].GetComponentInChildren<TextMeshProUGUI>();
        }

        message = menuUI.MakeText(column, "Message", "", 32);
        message.gameObject.AddComponent<LayoutElement>().preferredHeight = 45;
        menuUI.MakeButton(column, "BackButton", "Back", Close);

        // "Overwrite data?" Yes / No box
        overwriteBox = menuUI.MakePanel(transform, "OverwriteBox", new Color(0f, 0f, 0f, 0.6f));
        Transform box = menuUI.MakeColumn(overwriteBox.transform, "Column", 500, 320);
        menuUI.MakeTitle(box, "Overwrite data?", 56);
        menuUI.MakeButton(box, "YesButton", "Yes", OverwriteYes);
        menuUI.MakeButton(box, "NoButton", "No", OverwriteNo);
        overwriteBox.SetActive(false);
    }

    public void OpenSave() { Open(Mode.Save); }
    public void OpenLoad() { Open(Mode.Load); }

    void Open(Mode newMode)
    {
        mode = newMode;
        title.text = mode == Mode.Save ? "SAVE GAME" : "LOAD GAME";
        message.text = mode == Mode.Save ? "Pick a slot to save in" : "Pick a slot to load";
        overwriteBox.SetActive(false);
        slotList.SetActive(true);
        RefreshSlots();
        gameObject.SetActive(true);
        onOpened?.Invoke();
    }

    public void Close()
    {
        overwriteBox.SetActive(false);
        slotList.SetActive(true);
        bool wasOpen = gameObject.activeSelf;
        gameObject.SetActive(false);
        if (wasOpen) onClosed?.Invoke();
    }

    // shows what is in each slot, e.g. "Slot 1  -  townLevel2  -  Lv 4  -  21 Dec 2026 16:40"
    void RefreshSlots()
    {
        for (int i = 0; i < saveSystem.slotCount; i++)
        {
            int slot = i + 1;
            saveData info = saveSystem.getSlotInfo(slot);
            if (info == null)
            {
                slotLabels[i].text = "Slot " + slot + "  -  Empty";
                slotButtons[i].interactable = mode == Mode.Save; // can't load an empty slot
            }
            else
            {
                slotLabels[i].text = "Slot " + slot + "  -  " + info.sceneName + "  -  Lv " + info.level + "  -  " + info.saveTime;
                slotButtons[i].interactable = true;
            }
        }
    }

    void SlotClicked(int slot)
    {
        if (mode == Mode.Load)
        {
            saveSystem.loadSlot(slot);
            return;
        }

        // saving on a slot that already has data asks first
        if (saveSystem.slotExists(slot))
        {
            pendingSlot = slot;
            slotList.SetActive(false); // only show the question
            overwriteBox.SetActive(true);
        }
        else
        {
            SaveInto(slot);
        }
    }

    void OverwriteYes()
    {
        overwriteBox.SetActive(false);
        slotList.SetActive(true);
        SaveInto(pendingSlot);
    }

    void OverwriteNo()
    {
        overwriteBox.SetActive(false);
        slotList.SetActive(true);
    }

    // Esc on the "Overwrite data?" question counts as No, otherwise it closes this menu
    public void Back()
    {
        if (overwriteBox.activeSelf) OverwriteNo();
        else Close();
    }

    void SaveInto(int slot)
    {
        bool saved = saveSystem.saveToSlot(slot);
        message.text = saved ? "Saved to slot " + slot + "!" : "Could not save here";
        RefreshSlots();
    }
}
