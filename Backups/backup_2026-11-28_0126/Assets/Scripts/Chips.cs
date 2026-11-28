using UnityEngine;

/// <summary>
/// Чипсы — конкретный продукт, наследник Product.
/// </summary>
public class Chips : Product
{
    // Заполняем данные, которые будут видны в инспекторе.
    protected override void ApplyDefaults()
    {
        productName = "Чипсы";
        basePrice = 90f;
    }

    // Reset — специальный метод Unity.
    // Он вызывается только в редакторе, когда компонент впервые добавляют на объект.
    // Благодаря этому название и цена сразу становятся правильными.
    private void Reset() => ApplyDefaults();
}
