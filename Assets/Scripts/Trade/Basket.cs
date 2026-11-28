using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Корзина хранит продукты, которые игрок уже взял с полки.
/// Модели продуктов внутри не показываются — они скрываются.
/// Из корзины нельзя забрать товар обратно: есть только добавление
/// и полная очистка после продажи.
/// </summary>
public class Basket : MonoBehaviour
{
    [Tooltip("Необязательный текст в UI: количество и сумма продуктов.")]
    [SerializeField] private TMP_Text basketText;

    // Список продуктов внутри корзины.
    // Снаружи его можно читать через Items, но нельзя изменить напрямую.
    private readonly List<Product> items = new List<Product>();

    /// <summary>Продукты в корзине. Другие скрипты могут только читать список.</summary>
    public IReadOnlyList<Product> Items => items;

    /// <summary>Событие срабатывает, когда состав корзины изменился.</summary>
    public event Action Changed;

    private void Start()
    {
        // Показываем начальное состояние (обычно "0 шт.").
        UpdateText();
    }

    /// <summary>
    /// Положить продукт в корзину.
    /// Возвращает false, если продукт уже лежит внутри.
    /// </summary>
    public bool Add(Product product)
    {
        // Нельзя добавить пустую ссылку или продукт, который уже в корзине.
        if (product == null || product.IsInBasket) return false;

        items.Add(product);      // запоминаем продукт в списке
        product.MarkInBasket();  // скрываем модель продукта
        UpdateText();            // обновляем UI
        Changed?.Invoke();

        // Звук «в корзину».
        if (SoundManager.Instance != null) SoundManager.Instance.PlayAddToBasket();

        return true;
    }

    /// <summary>Убрать продукт из списка. Вызывается кассой после продажи.</summary>
    public void Remove(Product product)
    {
        if (!items.Remove(product)) return;

        UpdateText();
        Changed?.Invoke();
    }

    /// <summary>
    /// Полностью очистить корзину и уничтожить все продукты внутри.
    /// Вызывается после успешной продажи.
    /// </summary>
    public void Clear()
    {
        foreach (Product product in items)
        {
            if (product != null) Destroy(product.gameObject);
        }

        items.Clear();
        UpdateText();
        Changed?.Invoke();
    }

    // Считает общую стоимость продуктов и обновляет текст в UI.
    private void UpdateText()
    {
        if (basketText == null) return;

        float total = 0f;

        foreach (Product product in items)
        {
            if (product != null) total += product.Price;
        }

        basketText.text = $"Корзина: {items.Count} шт. — {total:0} руб.";
    }
}
