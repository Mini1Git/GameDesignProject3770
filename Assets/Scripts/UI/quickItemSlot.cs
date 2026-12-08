using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class quickItemSlot : MonoBehaviour, IDropHandler, IPointerClickHandler
{
    public Image frame;
    public Image icon;
    public TMP_Text quantityText;
    public bool allowBinding = true;

    inventory playerInventory;
    inventoryUI menu;

    void Awake()
    {
        playerInventory = FindAnyObjectByType<inventory>();
        menu = GetComponentInParent<inventoryUI>(true);
    }
    void OnEnable()
    {
        if (playerInventory == null) return;
        playerInventory.onChanged += Refresh;
        Refresh();
    }
    void OnDisable()
    {
        if (playerInventory != null) playerInventory.onChanged -= Refresh;
    }
    void Refresh()
    {
        consumableData item = playerInventory.quickUseItem;
        int quantity = playerInventory.GetQuickItemQuantity();
        icon.sprite = item == null ? null : item.icon;
        icon.enabled = icon.sprite != null;
        icon.color = new Color(1, 1, 1, quantity > 0 ? 1 : 0.4f);
        quantityText.text = item == null ? "" : quantity.ToString();
    }
    public void OnDrop(PointerEventData eventData)
    {
        if (allowBinding && menu != null) menu.bindQuickItem();
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (allowBinding && menu != null && eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
            menu.selectQuickItem();
    }
}
