using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Обучение: сцена — копия основной, поэтому все механики настоящие.
/// Два сценария подряд с подсказками:
///   1) обычный покупатель — взять товар с полки, положить в корзину,
///      пожарить корн-дог, отдать заказ, заказать и разложить коробку;
///   2) странный покупатель — заказ невыполним, надо закрыть окно.
/// В конце — сообщение о готовности, отсчёт 3 секунды и запуск основной сцены.
/// Подсказки ждут действия игрока, а не время, поэтому темп задаёт сам игрок.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    [Header("Ссылки сцены")]
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text orderText;

    [Tooltip("Текст таймера смены — в обучении подписываем его «Обучение».")]
    [SerializeField] private TMP_Text shiftText;
    [SerializeField] private Basket basket;
    [SerializeField] private MarketInteraction interaction;
    [SerializeField] private Fryer fryer;
    [SerializeField] private ServiceWindow window;
    [SerializeField] private CustomerManager customerManager;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ShelfStock shelf;

    [Tooltip("Точка появления покупателя (вдали).")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Точка у окна, где покупатель заказывает.")]
    [SerializeField] private Transform windowPoint;

    [Header("Префабы покупателей")]
    [SerializeField] private Customer normalCustomer;
    [SerializeField] private Customer strangeCustomer;

    [Header("Товары для сценариев")]
    [Tooltip("Газировка — товар с полки.")]
    [SerializeField] private Product sodaProduct;

    [Tooltip("Готовый корн-дог — его просит обычный покупатель (надо пожарить).")]
    [SerializeField] private Product readyCornDogProduct;

    [Tooltip("Несуществующий товар — его просит странный покупатель.")]
    [SerializeField] private Product strangeProduct;

    [Header("Пополнение полки")]
    [Tooltip("Товар, который заказываем коробкой (должен быть на полке).")]
    [SerializeField] private string restockProductName = "Чипсы";

    [Tooltip("Сколько штук этого товара оставить на полке перед заказом.")]
    [SerializeField, Min(0)] private int restockKeep = 2;

    [Header("Настройки")]
    [SerializeField, Min(0.5f)] private float walkSpeed = 2.2f;

    [Tooltip("Сколько денег выдать на обучении (нужно на коробку).")]
    [SerializeField, Min(0f)] private float startMoney = 2000f;

    [Tooltip("Сколько секунд показывать сообщение о готовности.")]
    [SerializeField, Min(1f)] private float readyCountdown = 3f;

    [Tooltip("Сцена основной игры.")]
    [SerializeField] private string nextSceneName = "SampleScene";

    // Как часто проверяем условия шага. Раз в 0.1 с достаточно и не грузит сцену.
    private readonly WaitForSeconds poll = new WaitForSeconds(0.1f);

    private bool boxSeen;

    private void Start()
    {
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        yield return null;

        Prepare();

        yield return Hint("ОБУЧЕНИЕ\nПодсказки появляются здесь.\nСейчас подойдёт обычный покупатель.", 2.5f);

        // ================= Сценарий 1: обычный покупатель =================

        Customer customer = Spawn(normalCustomer);
        yield return customer.WalkTo(windowPoint.position, walkSpeed);
        PlaceAtWindow(customer);

        var order = new List<Product>();
        if (readyCornDogProduct != null) order.Add(readyCornDogProduct);
        if (sodaProduct != null) order.Add(sodaProduct);
        customer.StartNewOrder(order);

        string sodaName = sodaProduct != null ? sodaProduct.ProductName : "Газировка";

        // 1. Взять товар с полки.
        yield return Wait(
            () => "Он хочет:\n" + OrderString(customer) +
                  "\n\nВозьмите товар «" + sodaName + "» с полки — повернитесь к полке и кликните по нему.",
            () => HasInHand(sodaName) || BasketHas(sodaName));

        // 2. Положить в корзину.
        yield return Wait(
            () => "Теперь положите «" + sodaName + "» в корзину — кликните по корзине перед собой.",
            () => BasketHas(sodaName),
            () => DropUnexpectedItems(customer));

        // 3. Взять сырой корн-дог из морозилки.
        yield return Wait(
            () => "Корн-дог надо пожарить.\nВозьмите сырой корн-дог из морозилки.",
            () => HeldRawCornDog(),
            () => DropUnexpectedItems(customer));

        // 4. Поставить во фритюр.
        yield return Wait(
            () => "Поставьте корн-дог во фритюрницу — кликните по ней.",
            () => fryer != null && fryer.FreeCount < fryer.Capacity,
            () => DropUnexpectedItems(customer));

        // 5. Дождаться готовности и забрать.
        yield return Wait(
            () => CornDogReady() || BasketHasReadyCornDog()
                ? "Корн-дог готов — над фритюром горит зелёная лампа.\nКликните по корн-догу, затем по корзине."
                : "Ждём, пока корн-дог прожарится.\nСледите за лампой над фритюрницей.",
            () => BasketHasReadyCornDog(),
            () => DropUnexpectedItems(customer));

        // 6. Отдать заказ через кассу.
        yield return Wait(
            () => window == null || window.IsOpen
                ? "Заказ собран! Кликните по кассе, чтобы отдать его покупателю."
                : "Окно закрыто.\nКликните по окну, чтобы открыть его, а затем по кассе.",
            () => customerManager == null || customerManager.ActiveCustomer == null);

        yield return Leave(customer);

        // ================= Пополнение полок =================

        // Освобождаем место под заказ: иначе коробку не примут (ярус забит).
        FreeShelfSpace(restockProductName, restockKeep);

        yield return Wait(
            () => "Товар на полке заканчивается.\nПовернитесь к монитору и нажмите на экране «" +
                  restockProductName + "», чтобы заказать коробку.",
            HasBox);

        yield return Wait(
            () => "Коробка приехала и стоит позади.\nПовернитесь назад и кликните по коробке — товар разложится по полкам.",
            () => boxSeen && !HasBox(),
            () => boxSeen |= HasBox());

        // ================= Сценарий 2: странный покупатель =================

        yield return Hint("Теперь странный покупатель.\nПосмотрите, что он попросит.", 2.5f);

        Customer strange = Spawn(strangeCustomer);
        yield return strange.WalkTo(windowPoint.position, walkSpeed);
        PlaceAtWindow(strange);

        var strangeOrder = new List<Product>();
        if (strangeProduct != null) strangeOrder.Add(strangeProduct);
        strange.StartNewOrder(strangeOrder, strange: true);

        yield return Wait(
            () => "Он просит:\n" + OrderString(strange) +
                  "\n\nТакого товара не существует — заказ выполнить нельзя.\nПравильно — закрыть окно. Кликните по окну.",
            () => window != null && !window.IsOpen);

        yield return Hint("Отлично. Странный покупатель уходит — так и надо.", 2.5f);

        yield return Leave(strange);

        yield return Wait(
            () => "Окно можно открыть обратно — кликните по нему.",
            () => window != null && window.IsOpen);

        // ================= Финал =================

        if (orderText != null) orderText.text = string.Empty;

        float timeLeft = readyCountdown;

        while (timeLeft > 0f)
        {
            if (hintText != null)
                hintText.text = "Вы готовы к смене!\nСмена начнётся через " + Mathf.CeilToInt(timeLeft) + "…";

            yield return new WaitForSeconds(1f);
            timeLeft -= 1f;
        }

        if (hintText != null) hintText.text = "Смена начинается!";

        SceneManager.LoadScene(nextSceneName);
    }

    // ---- подготовка ----

    private void Prepare()
    {
        // В обучении покупателей ставит сценарий — случайный спавн выключен.
        if (customerManager != null && customerManager.SpawningEnabled) customerManager.ToggleSpawning();

        if (gameManager != null) gameManager.AddMoney(startMoney);
        if (shiftText != null) shiftText.text = "Обучение";

        // Корн-доги в обучении не должны сгорать, пока игрок читает подсказку:
        // жарим быстрее, а окно до подгорания делаем очень большим.
        foreach (CornDog dog in FindObjectsByType<CornDog>(FindObjectsInactive.Include))
            dog.SetCookWindow(5f, 600f);
    }

    // ---- шаги ----

    // Подсказка на заданное время (для вступлений и переходов).
    private IEnumerator Hint(string text, float seconds)
    {
        if (hintText != null) hintText.text = text;

        yield return new WaitForSeconds(seconds);
    }

    // Подсказка, которая ждёт действия игрока.
    // textProvider вызывается каждый опрос — текст может меняться по ситуации.
    // repair необязателен: чинит «почти правильные» состояния (лишний товар в корзине).
    private IEnumerator Wait(Func<string> textProvider, Func<bool> until, Action repair = null)
    {
        string shown = null;

        while (until == null || !until())
        {
            string text = textProvider != null ? textProvider() : string.Empty;

            if (!string.Equals(shown, text))
            {
                shown = text;
                if (hintText != null) hintText.text = text;
            }

            repair?.Invoke();

            yield return poll;
        }
    }

    // ---- проверки ----

    private bool HasInHand(string productName)
    {
        return interaction != null && interaction.HeldProduct != null
            && interaction.HeldProduct.ProductName == productName;
    }

    private bool BasketHas(string productName)
    {
        if (basket == null) return false;

        foreach (Product product in basket.Items)
        {
            if (product != null && product.ProductName == productName) return true;
        }

        return false;
    }

    private bool BasketHasReadyCornDog()
    {
        if (basket == null) return false;

        foreach (Product product in basket.Items)
        {
            if (product is CornDog dog && dog.IsReady) return true;
        }

        return false;
    }

    private bool HeldRawCornDog()
    {
        return interaction != null && interaction.HeldProduct is CornDog dog
            && dog.State == CornDogState.Raw;
    }

    // Есть ли во фритюре готовый корн-дог.
    private bool CornDogReady()
    {
        if (fryer == null) return false;

        foreach (CornDog dog in fryer.GetComponentsInChildren<CornDog>())
        {
            if (dog.IsReady) return true;
        }

        return false;
    }

    // Убрать из корзины всё, чего нет в заказе: лишний товар не даст продать заказ,
    // а обучение не должно проваливаться из-за случайного клика.
    private void DropUnexpectedItems(Customer customer)
    {
        if (basket == null || customer == null || basket.Items.Count == 0) return;

        var allowed = new List<string>();

        foreach (Product product in customer.OrderItems)
        {
            if (product != null) allowed.Add(product.ProductName);
        }

        var extra = new List<Product>();

        foreach (Product product in basket.Items)
        {
            if (product == null) continue;
            if (!allowed.Contains(product.ProductName)) extra.Add(product);
        }

        foreach (Product product in extra)
        {
            basket.Remove(product);
            Destroy(product.gameObject);
            Debug.Log("[Обучение] Лишний товар убран из корзины: " + product.ProductName);
        }
    }

    private bool HasBox()
    {
        return FindAnyObjectByType<DeliveryBox>() != null;
    }

    // Оставить на полке keep штук товара, остальные убрать (чтобы было куда класть коробку).
    private void FreeShelfSpace(string productName, int keep)
    {
        if (shelf == null) return;

        var found = new List<Product>();

        foreach (Transform child in shelf.transform)
        {
            Product product = child.GetComponent<Product>();
            if (product != null && product.ProductName == productName) found.Add(product);
        }

        for (int i = found.Count - 1; i >= keep; i--)
        {
            if (found[i] != null) Destroy(found[i].gameObject);
        }
    }

    // ---- покупатели ----

    private Customer Spawn(Customer prefab)
    {
        Vector3 spawn = spawnPoint != null ? spawnPoint.position : new Vector3(2.5f, 1f, 9f);
        Vector3 target = windowPoint != null ? windowPoint.position : new Vector3(0f, 1f, 5.6f);

        Vector3 look = target - spawn;
        look.y = 0f;

        Customer customer = Instantiate(prefab, spawn,
            look.sqrMagnitude > 0.001f ? Quaternion.LookRotation(look) : Quaternion.identity);

        customer.Setup(orderText, basket);
        customer.SetPatience(100000f);

        return customer;
    }

    private void PlaceAtWindow(Customer customer)
    {
        customer.transform.rotation = Quaternion.LookRotation(Vector3.back);
        customer.SetWindowPose(true);

        if (customerManager != null) customerManager.SetActiveCustomer(customer);
    }

    private IEnumerator Leave(Customer customer)
    {
        if (customer == null) yield break;

        customer.SetWindowPose(false);

        if (customerManager != null) customerManager.SetActiveCustomer(null);

        Vector3 leave = new Vector3(4.5f, customer.transform.position.y, 10f);
        yield return customer.WalkTo(leave, walkSpeed);

        Destroy(customer.gameObject);
    }

    private string OrderString(Customer customer)
    {
        if (customer == null) return "—";

        var builder = new StringBuilder();

        foreach (Product product in customer.OrderItems)
        {
            if (product == null) continue;
            if (builder.Length > 0) builder.Append('\n');
            builder.Append("• ").Append(product.ProductName);
        }

        return builder.Length > 0 ? builder.ToString() : "—";
    }
}
