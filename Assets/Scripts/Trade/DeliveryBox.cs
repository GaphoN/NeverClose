using TMPro;
using UnityEngine;

/// <summary>
/// Коробка с заказанным товаром. Появляется позади игрока после оплаты.
/// Открывается кликом: товар раскладывается по свободным местам хранилища.
/// </summary>
public class DeliveryBox : MonoBehaviour
{
    [Tooltip("Подпись на коробке: что внутри.")]
    [SerializeField] private TMP_Text label;

    private Product product;
    private int count;
    private ShelfStock storage;
    private CashRegister cashRegister;

    /// <summary>Заполнить коробку данными заказа.</summary>
    public void Setup(Product productPrefab, int boxSize, ShelfStock storageTarget, CashRegister register)
    {
        product = productPrefab;
        count = boxSize;
        storage = storageTarget;
        cashRegister = register;

        if (label != null && product != null)
            label.text = $"{product.ProductName} ×{count}";
    }

    /// <summary>
    /// Открыть коробку и разложить товар по местам.
    /// Особенность геймплея: если свободных мест не хватило — товар пропадает.
    /// Игрок должен следить за местом на полке до открытия коробки.
    /// </summary>
    public void Open()
    {
        if (product == null || storage == null)
        {
            Destroy(gameObject);
            return;
        }

        int added = storage.AddProducts(product, count);

        string message = added == 0
            ? "Раскладывать некуда — коробка пропала."
            : added < count
                ? $"Разложено {added} шт. из {count} (мест не хватило)."
                : $"Разложено {added} шт. «{product.ProductName}».";

        if (cashRegister != null) cashRegister.ShowFeedback(message, added > 0);
        else Debug.Log("[Коробка] " + message);

        Destroy(gameObject);
    }
}
