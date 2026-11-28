using UnityEngine;

/// <summary>Пончик — конкретный продукт, наследник Product.</summary>
public class Donut : Product
{
    protected override void ApplyDefaults()
    {
        productName = "Пончик";
        basePrice = 100f;
    }

    private void Reset() => ApplyDefaults();
}
