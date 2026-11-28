using UnityEngine;

/// <summary>Газировка — конкретный продукт, наследник Product.</summary>
public class Soda : Product
{
    protected override void ApplyDefaults()
    {
        productName = "Газировка";
        basePrice = 120f;
    }

    private void Reset() => ApplyDefaults();
}
