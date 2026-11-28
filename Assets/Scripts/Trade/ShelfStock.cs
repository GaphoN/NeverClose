using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Полка: помнит места под товары по ярусам. На каждом ярусе свой продукт,
/// поэтому места сгруппированы по названию продукта.
/// Умеет докладывать товар в свободные места и принимать товар обратно.
/// </summary>
public class ShelfStock : MonoBehaviour
{
    [Tooltip("Название хранилища для сообщений (полка, морозилка).")]
    [SerializeField] private string displayName = "Полка";

    private class ShelfGroup
    {
        public string ProductName;
        public readonly List<Vector3> Slots = new List<Vector3>();
    }

    private readonly List<ShelfGroup> groups = new List<ShelfGroup>();

    /// <summary>Название хранилища для UI (Полка, Морозилка).</summary>
    public string DisplayName => displayName;

    /// <summary>Есть ли на этом хранилище места под такой продукт.</summary>
    public bool HasGroup(string productName) => GetGroup(productName, false) != null;

    /// <summary>Всего мест на полке.</summary>
    public int SlotCount
    {
        get
        {
            int count = 0;
            foreach (ShelfGroup group in groups) count += group.Slots.Count;
            return count;
        }
    }

    private void Awake()
    {
        // Запоминаем позиции товаров, которые лежат на полке на старте.
        // Название продукта определяет ярус.
        foreach (Transform child in transform)
        {
            Product product = child.GetComponent<Product>();
            if (product == null) continue;

            ShelfGroup group = GetGroup(product.ProductName, true);
            group.Slots.Add(child.position);
        }
    }

    /// <summary>Сколько свободных мест на ярусе конкретного продукта.</summary>
    public int FreeSlotCountFor(string productName)
    {
        ShelfGroup group = GetGroup(productName, false);
        if (group == null) return 0;

        int free = 0;

        foreach (Vector3 slot in group.Slots)
        {
            if (!IsOccupied(group, slot)) free++;
        }

        return free;
    }

    /// <summary>
    /// Добавить продукты в свободные места нужного яруса.
    /// Возвращает, сколько удалось добавить. Если мест меньше, чем count,
    /// лишние продукты просто не появляются.
    /// </summary>
    public int AddProducts(Product prefab, int count)
    {
        if (prefab == null || count <= 0) return 0;

        ShelfGroup group = GetGroup(prefab.ProductName, false);
        if (group == null) return 0;

        int added = 0;

        foreach (Vector3 slot in group.Slots)
        {
            if (added >= count) break;
            if (IsOccupied(group, slot)) continue;

            Instantiate(prefab, slot, prefab.transform.rotation, transform);
            added++;
        }

        return added;
    }

    /// <summary>
    /// Найти свободное место на нужном ярусе для возвращённого товара.
    /// false — свободных мест на этом ярусе нет.
    /// </summary>
    public bool TryReturnProduct(Product product, out Vector3 slot)
    {
        slot = default;
        if (product == null) return false;

        ShelfGroup group = GetGroup(product.ProductName, false);
        if (group == null) return false;

        foreach (Vector3 candidate in group.Slots)
        {
            if (IsOccupied(group, candidate)) continue;

            slot = candidate;
            return true;
        }

        return false;
    }

    private bool IsOccupied(ShelfGroup group, Vector3 slot)
    {
        foreach (Transform child in transform)
        {
            Product product = child.GetComponent<Product>();
            if (product == null || product.ProductName != group.ProductName) continue;

            if ((product.transform.position - slot).sqrMagnitude < 0.01f) return true;
        }

        return false;
    }

    private ShelfGroup GetGroup(string productName, bool createIfMissing)
    {
        foreach (ShelfGroup group in groups)
        {
            if (group.ProductName == productName) return group;
        }

        if (!createIfMissing) return null;

        var created = new ShelfGroup { ProductName = productName };
        groups.Add(created);
        return created;
    }
}
