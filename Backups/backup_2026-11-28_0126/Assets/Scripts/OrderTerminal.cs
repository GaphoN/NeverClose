using UnityEngine;

/// <summary>
/// Монитор над кассой: заказывает коробку из нескольких продуктов.
/// Оплата списывается сразу, а коробка появляется позади игрока.
/// Товар раскладывается по местам, когда игрок кликнет по коробке.
/// </summary>
public class OrderTerminal : MonoBehaviour
{
    [Tooltip("Полка с товарами.")]
    [SerializeField] private ShelfStock shelf;

    [Tooltip("Морозилка с сырыми корн-догами.")]
    [SerializeField] private ShelfStock freezer;

    [Tooltip("Касса — через неё показываем сообщения и подсвечиваем лампу.")]
    [SerializeField] private CashRegister cashRegister;

    [Header("Доставка")]
    [Tooltip("Префаб коробки доставки.")]
    [SerializeField] private DeliveryBox deliveryBoxPrefab;

    [Tooltip("Точка позади игрока, где появляются коробки.")]
    [SerializeField] private Transform deliveryArea;

    [Tooltip("Разброс коробок по площадке, м.")]
    [SerializeField, Min(0f)] private float deliverySpread = 0.7f;

    private MonitorInterference interference;

    private void Awake()
    {
        // Помехи висят на том же объекте, что и терминал.
        interference = GetComponent<MonitorInterference>();
    }

    /// <summary>Оплатить коробку и разложить продукты по свободным местам.</summary>
    public bool OrderBox(Product product, int boxSize, float boxPrice)
    {
        // Смена закончилась — монитор не работает.
        if (ShiftManager.Instance != null && ShiftManager.Instance.ShiftOver) return false;

        if (interference != null && interference.IsBroken)
        {
            Feedback("Монитор в помехах — зажмите ЛКМ или ПКМ на экране и почините.", false);
            return false;
        }

        if (GameManager.Instance == null)
        {
            Feedback("Монитор не настроен.", false);
            return false;
        }

        if (product == null)
        {
            Feedback("Не выбран товар.", false);
            return false;
        }

        string productName = product.ProductName;

        // Ищем хранилище, в котором есть место под этот продукт.
        ShelfStock storage = null;
        if (shelf != null && shelf.HasGroup(productName)) storage = shelf;
        else if (freezer != null && freezer.HasGroup(productName)) storage = freezer;

        if (storage == null)
        {
            Feedback($"Нет места для «{productName}».", false);
            return false;
        }

        if (storage.FreeSlotCountFor(productName) == 0)
        {
            Feedback($"{storage.DisplayName} «{productName}» заполнена.", false);
            return false;
        }

        if (!GameManager.Instance.SpendMoney(boxPrice))
        {
            Feedback($"Не хватает денег: коробка стоит {boxPrice:0} руб.", false);
            return false;
        }

        // Если доставка не настроена — кладём товар сразу (запасной вариант).
        if (deliveryBoxPrefab == null || deliveryArea == null)
        {
            int addedNow = storage.AddProducts(product, boxSize);

            if (addedNow == 0)
            {
                GameManager.Instance.AddMoney(boxPrice);
                Feedback("Свободных мест не оказалось.", false);
                return false;
            }

            Feedback($"Коробка «{productName}»: +{addedNow} шт. за {boxPrice:0} руб.", true);
            return true;
        }

        SpawnBox(product, boxSize, storage);
        Feedback($"Оплачено: {boxPrice:0} руб. Коробка «{productName}» позади — повернитесь и кликните по ней.", true);
        return true;
    }

    // Коробка появляется позади игрока и ждёт клика.
    private void SpawnBox(Product product, int boxSize, ShelfStock storage)
    {
        Vector3 offset = new Vector3(
            Random.Range(-deliverySpread, deliverySpread),
            0f,
            Random.Range(-deliverySpread, deliverySpread));

        Vector3 position = deliveryArea.position + offset;
        position.y = deliveryArea.position.y + 0.23f;

        // Разворот на 180°, чтобы подпись смотрела на игрока, когда он обернётся.
        DeliveryBox box = Instantiate(deliveryBoxPrefab, position, Quaternion.Euler(0f, 180f, 0f));
        box.Setup(product, boxSize, storage, cashRegister);
    }

    private void Feedback(string message, bool success)
    {
        if (cashRegister != null)
            cashRegister.ShowFeedback(message, success);
        else
            Debug.Log("[Монитор] " + message);
    }
}
