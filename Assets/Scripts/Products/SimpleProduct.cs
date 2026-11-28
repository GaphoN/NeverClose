using UnityEngine;

/// <summary>
/// Простой продукт-заглушка. Используется только как шаблон для заказов
/// (например, «несуществующий» товар, которого нет ни на полке, ни в морозилке).
/// </summary>
public class SimpleProduct : Product
{
    protected override void ApplyDefaults()
    {
        productName = "Товар";
        basePrice = 100f;
    }

    private void Reset() => ApplyDefaults();
}
