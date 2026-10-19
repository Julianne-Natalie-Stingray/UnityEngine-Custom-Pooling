using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 组件池: 以 prefab 为模板创建/复用组件实例; 总数到达 MaxTotal 后 Get 返回 null.
/// 归属: GrignardReagent.Pooling.
/// 不负责: 活跃数上限与抢占(由调用方决定), 以及对象自身状态(由 onGet/onReturn 负责).
/// </summary>
public sealed class ComponentPool<T> : IDisposable
    where T : Component
{
    private readonly ObjectPool<T> pool;
    private readonly HashSet<T> all = new();
    private readonly HashSet<T> active = new();
    private readonly Action<T> onGet;
    private readonly Action<T> onReturn;
    private readonly T prefab;
    private readonly Transform root;
    private readonly int maxTotal;

    private bool suppressCallbacks;

    /// <summary>总对象上限; 小于等于 0 表示不设上限.</summary>
    public int MaxTotal => maxTotal;

    public int CountAll => all.Count;
    public int CountActive => active.Count;
    public int CountInactive => all.Count - active.Count;

    /// <summary>prefab 必须非空; root 可为空.</summary>
    public ComponentPool(
        T prefab,
        Transform root,
        int maxTotal,
        int defaultCapacity = 10,
        bool collectionCheck = true,
        Action<T> onGet = null,
        Action<T> onReturn = null)
    {
        if (prefab == null)
            throw new ArgumentNullException(nameof(prefab));

        this.maxTotal = maxTotal > 0 ? maxTotal : int.MaxValue;
        this.onGet = onGet;
        this.onReturn = onReturn;
        this.prefab = prefab;
        this.root = root;

        pool = new(
            createFunc: Create,
            actionOnGet: item =>
            {
                item.gameObject.SetActive(true);

                if (!suppressCallbacks)
                    onGet?.Invoke(item);
            },
            actionOnRelease: item =>
            {
                if (!suppressCallbacks)
                    onReturn?.Invoke(item);

                item.gameObject.SetActive(false);
            },
            actionOnDestroy: DestroyInstance,
            collectionCheck: collectionCheck,
            defaultCapacity: Mathf.Clamp(defaultCapacity, 0, this.maxTotal),
            maxSize: this.maxTotal);
    }

    /// <summary>池空且已达 MaxTotal 时返回 null; 调用方决定拒绝还是等待.</summary>
    public T Get()
    {
        if (all.Count >= maxTotal && CountInactive == 0)
            return null;

        T item = pool.Get();
        all.Add(item);
        active.Add(item);
        return item;
    }

    /// <summary>幂等: 重复释放、外来对象或已销毁对象只记警告并忽略.</summary>
    public void Release(T item)
    {
        if (item == null)
        {
            Debug.LogWarning("[Pooling] Release of a null or destroyed instance.");
            return;
        }

        if (!active.Remove(item))
        {
            Debug.LogWarning($"[Pooling] Release of a non-active or foreign {typeof(T).Name}.");
            return;
        }

        pool.Release(item);
    }

    /// <summary>把所有 active 归还池中(不销毁).</summary>
    public void ReleaseAll()
    {
        if (active.Count == 0)
            return;

        var snapshot = new T[active.Count];
        active.CopyTo(snapshot);

        foreach (T item in snapshot)
            Release(item);
    }

    /// <summary>销毁 inactive; destroyActive 为真时连 active 一起销毁. 两者都会先跑 onReturn.</summary>
    public void Clear(bool destroyActive = false)
    {
        DrainInactive();

        if (destroyActive)
            DrainActive();

        pool.Clear();
    }

    /// <summary>预热: 只创建 inactive 实例, 不触发 onGet/onReturn.</summary>
    public void Prewarm(int count)
    {
        int available = maxTotal - all.Count;
        if (count <= 0 || available <= 0)
            return;

        count = Mathf.Min(count, available);
        suppressCallbacks = true;

        try
        {
            for (int i = 0; i < count; i++)
            {
                T item = Create();
                all.Add(item);
                pool.Release(item);
            }
        }
        finally
        {
            suppressCallbacks = false;
        }
    }

    public void Dispose()
    {
        Clear(true);
    }

    private void DrainInactive()
    {
        while (pool.CountInactive > 0)
        {
            suppressCallbacks = true;
            T item = pool.Get();
            suppressCallbacks = false;

            if (item == null)
                return;

            onReturn?.Invoke(item);
            all.Remove(item);
            DestroyInstance(item);
        }
    }

    private void DrainActive()
    {
        if (active.Count == 0)
            return;

        T[] snapshot = new T[active.Count];
        active.CopyTo(snapshot);

        foreach (T item in snapshot)
        {
            active.Remove(item);
            all.Remove(item);

            if (item == null)
                continue;

            onReturn?.Invoke(item);
            DestroyInstance(item);
        }
    }

    private T Create()
    {
        T instance = root != null
            ? UnityEngine.Object.Instantiate(prefab, root)
            : UnityEngine.Object.Instantiate(prefab);

        instance.gameObject.SetActive(false);
        return instance;
    }

    /// <summary>运行时用 Destroy(延迟); 编辑模式/EditMode 测试用 DestroyImmediate.</summary>
    private static void DestroyInstance(T item)
    {
        if (Application.isPlaying)
            UnityEngine.Object.Destroy(item.gameObject);
        else
            UnityEngine.Object.DestroyImmediate(item.gameObject);
    }
}
