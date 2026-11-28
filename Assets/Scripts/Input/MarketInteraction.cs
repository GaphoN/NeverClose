using UnityEngine;
using UnityEngine.EventSystems; // нужно для проверки кликов по UI
using UnityEngine.InputSystem;  // новый Input System: Mouse.current

/// <summary>
/// Управление мышью:
/// 1. Клик по продукту — берём его в руку.
/// 2. Клик по корзине — продукт скрывается и попадает в список корзины.
/// 3. Клик по полке/морозилке — вернуть продукт из руки на место.
/// 4. Клик по фритюру — поставить корн-дог готовиться.
/// 5. Клик по кассе — продажа заказа целиком.
/// </summary>
public class MarketInteraction : MonoBehaviour
{
    [Tooltip("Камера, из которой пускаем луч. Пусто — возьмётся Camera.main.")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("Корзина. Пусто — найдётся на сцене автоматически.")]
    [SerializeField] private Basket basket;

    [Header("Продукт в руке")]
    [Tooltip("Положение на экране: 0,0 — левый низ, 1,1 — правый верх.")]
    [SerializeField] private Vector2 handViewport = new Vector2(0.2f, 0.3f);

    [Tooltip("На каком расстоянии от камеры держать продукт.")]
    [SerializeField] private float handDistance = 1.8f;

    [Header("Корн-дог во фритюре")]
    [Tooltip("Во фритюре корн-дог стоит палочкой вверх. Это его масштаб на время жарки.")]
    [SerializeField, Min(1f)] private float friedCornDogScale = 1.1f;

    // Продукт, который сейчас находится в руке. null — рука пуста.
    private Product heldProduct;

    /// <summary>Продукт в руке (нужен обучению для подсказок). null — рука пуста.</summary>
    public Product HeldProduct => heldProduct;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (basket == null) basket = FindAnyObjectByType<Basket>();
    }

    private void Update()
    {
        // Проверяем, была ли нажата левая кнопка мыши именно в этом кадре.
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        // Если клик пришёлся на кнопку UI, не обрабатываем его в 3D-сцене.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        // Звук клика мышью по сцене.
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();

        if (playerCamera == null) return;

        Vector2 pointer = Mouse.current.position.ReadValue();
        Ray ray = playerCamera.ScreenPointToRay(pointer);

        if (!Physics.Raycast(ray, out RaycastHit hit, 10f)) return;

        // Продукт на полке — взять в руку.
        Product product = hit.collider.GetComponentInParent<Product>();
        if (product != null)
        {
            PickUp(product);
            return;
        }

        // Корзина — положить продукт из руки.
        if (hit.collider.GetComponentInParent<Basket>() != null)
        {
            PutInBasket();
            return;
        }

        // Коробка доставки — открыть и разложить товар.
        DeliveryBox deliveryBox = hit.collider.GetComponentInParent<DeliveryBox>();
        if (deliveryBox != null)
        {
            deliveryBox.Open();
            return;
        }

        // Створка окна — открыть/закрыть.
        ServiceWindow serviceWindow = hit.collider.GetComponentInParent<ServiceWindow>();
        if (serviceWindow != null)
        {
            serviceWindow.Toggle();
            return;
        }

        // Фритюр — поставить корн-дог готовиться.
        Fryer fryer = hit.collider.GetComponentInParent<Fryer>();
        if (fryer != null)
        {
            PutInFryer(fryer);
            return;
        }

        // Полка или морозилка — вернуть продукт из руки на место.
        ShelfStock shelf = hit.collider.GetComponentInParent<ShelfStock>();
        if (shelf != null)
        {
            ReturnToShelf(shelf);
            return;
        }

        // Касса — принять заказ.
        CashRegister register = hit.collider.GetComponentInParent<CashRegister>();
        if (register != null) register.ServeCustomer();
    }

    // LateUpdate выполняется после Update.
    // Здесь двигаем продукт в руке, чтобы он плавно следовал за камерой.
    private void LateUpdate()
    {
        if (heldProduct == null) return;

        Vector3 target = playerCamera.ViewportToWorldPoint(
            new Vector3(handViewport.x, handViewport.y, handDistance));

        heldProduct.transform.position = Vector3.Lerp(
            heldProduct.transform.position, target, 15f * Time.deltaTime);

        heldProduct.transform.Rotate(Vector3.up, 60f * Time.deltaTime, Space.World);
    }

    // Взять продукт в руку.
    private void PickUp(Product product)
    {
        // В руке может быть только один продукт.
        // Продукт, который уже лежит в корзине, взять нельзя.
        if (heldProduct != null || product.IsInBasket) return;

        heldProduct = product;

        // Убираем продукт из родителя (полки), чтобы он двигался независимо.
        heldProduct.transform.SetParent(null, true);

        // Корн-дог из фритюра был перевёрнут и увеличен — в руке он обычный.
        if (heldProduct is CornDog heldDog)
        {
            heldDog.transform.rotation = Quaternion.identity;
            heldDog.transform.localScale = Vector3.one;
        }

        // Отключаем коллайдеры, чтобы луч больше не попадал в продукт в руке.
        foreach (Collider collider in heldProduct.GetComponentsInChildren<Collider>())
            collider.enabled = false;
    }

    // Положить продукт из руки в корзину.
    private void PutInBasket()
    {
        if (heldProduct == null || basket == null) return;

        if (basket.Add(heldProduct))
            heldProduct = null;
    }

    // Поставить корн-дог из руки во фритюрницу.
    private void PutInFryer(Fryer fryer)
    {
        if (heldProduct == null || fryer == null) return;

        if (!(heldProduct is CornDog dog))
        {
            Debug.Log("[Фритюр] Сюда можно класть только корн-доги.");
            return;
        }

        if (!fryer.TryAdd(dog, out Vector3 slot))
        {
            Debug.Log("[Фритюр] Все места заняты.");
            return;
        }

        heldProduct = null;

        dog.transform.SetParent(fryer.transform, true);

        // Во фритюре корн-дог переворачивается палочкой вверх
        // и слегка увеличивается, чтобы его было видно над танком.
        dog.transform.SetPositionAndRotation(slot, Quaternion.Euler(180f, 0f, 0f));
        dog.transform.localScale = Vector3.one * friedCornDogScale;

        // Снова разрешаем клики по корн-догу.
        foreach (Collider collider in dog.GetComponentsInChildren<Collider>())
            collider.enabled = true;
    }

    // Вернуть продукт из руки на его ярус полки.
    private void ReturnToShelf(ShelfStock shelf)
    {
        if (heldProduct == null || shelf == null) return;

        if (!shelf.TryReturnProduct(heldProduct, out Vector3 slot))
        {
            Debug.Log("[Полка] Нет свободного места для этого товара.");
            return;
        }

        Product product = heldProduct;
        heldProduct = null;

        product.transform.SetParent(shelf.transform, true);
        product.transform.position = slot;
        product.transform.rotation = shelf.transform.rotation;

        // Снова разрешаем клики по продукту.
        foreach (Collider collider in product.GetComponentsInChildren<Collider>())
            collider.enabled = true;
    }
}
