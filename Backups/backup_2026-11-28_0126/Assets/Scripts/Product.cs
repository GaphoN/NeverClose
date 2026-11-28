using UnityEngine;

/// <summary>
/// Базовый класс для всех продуктов магазина.
/// Сам Product нельзя добавить на объект — используются наследники (например, Soda).
/// </summary>
public abstract class Product : MonoBehaviour
{
    [Header("Данные продукта")]
    // protected — эти поля доступны в наследниках.
    // Например, Soda меняет их в ApplyDefaults().
    [SerializeField] protected string productName = "Продукт";
    [SerializeField, Min(0f)] protected float basePrice = 10f;

    /// <summary>
    /// Название продукта. Если поле пустое, берётся имя класса.
    /// По этому названию покупатель ищет товар в корзине.
    /// </summary>
    public string ProductName =>
        string.IsNullOrWhiteSpace(productName) ? GetType().Name : productName;

    /// <summary>
    /// Цена продажи. virtual означает, что наследник может
    /// переопределить формулу расчёта цены.
    /// </summary>
    public virtual float Price => basePrice;

    /// <summary>true, если продукт уже лежит в корзине.</summary>
    public bool IsInBasket { get; private set; }

    /// <summary>
    /// Вызывается корзиной, когда продукт кладут внутрь.
    /// Модель продукта скрывается, но сам объект остаётся в списке корзины.
    /// </summary>
    public void MarkInBasket()
    {
        IsInBasket = true;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Значения продукта по умолчанию.
    /// Каждый наследник переопределяет этот метод под себя.
    /// </summary>
    protected virtual void ApplyDefaults() { }
}
