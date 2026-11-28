using UnityEngine;

/// <summary>Лапша Zomdak — конкретный продукт, наследник Product.</summary>
public class Noodles : Product
{
    protected override void ApplyDefaults()
    {
        productName = "Лапша Zomdak";
        basePrice = 150f;
    }

    private void Reset() => ApplyDefaults();
}
