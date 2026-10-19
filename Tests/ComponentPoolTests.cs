using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>ComponentPool 的 EditMode 语义测试.</summary>
public sealed class ComponentPoolTests
{
    private GameObject prefabGo;
    private Transform prefab;
    private GameObject rootGo;

    [SetUp]
    public void SetUp()
    {
        prefabGo = new GameObject("PoolPrefab");
        prefab = prefabGo.transform;
        rootGo = new GameObject("PoolRoot");
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(rootGo);
        UnityEngine.Object.DestroyImmediate(prefabGo);
    }

    private ComponentPool<Transform> CreatePool(
        int maxTotal,
        int capacity = 4,
        System.Action<Transform> onGet = null,
        System.Action<Transform> onReturn = null)
        => new(prefab, rootGo.transform, maxTotal, capacity, true, onGet, onReturn);

    [Test]
    public void Get_CreatesUntilMaxTotal_ThenReturnsNull()
    {
        ComponentPool<Transform> pool = CreatePool(2);

        Assert.IsNotNull(pool.Get());
        Assert.IsNotNull(pool.Get());
        Assert.IsNull(pool.Get());

        Assert.AreEqual(2, pool.CountAll);
        Assert.AreEqual(2, pool.CountActive);
        Assert.AreEqual(0, pool.CountInactive);
    }

    [Test]
    public void Release_ReturnsToPool_AndGetReuses()
    {
        ComponentPool<Transform> pool = CreatePool(2);
        Transform first = pool.Get();
        pool.Release(first);

        Assert.AreEqual(0, pool.CountActive);
        Assert.AreEqual(1, pool.CountInactive);

        Transform second = pool.Get();
        Assert.AreSame(first, second);
    }

    [Test]
    public void Release_Double_LogsAndIgnores()
    {
        ComponentPool<Transform> pool = CreatePool(2);
        Transform item = pool.Get();
        pool.Release(item);

        LogAssert.Expect(LogType.Warning, new Regex("non-active"));
        pool.Release(item);

        Assert.AreEqual(0, pool.CountActive);
        Assert.AreEqual(1, pool.CountInactive);
    }

    [Test]
    public void Release_Foreign_LogsAndIgnores()
    {
        ComponentPool<Transform> pool = CreatePool(2);
        Transform foreign = new GameObject("Foreign").transform;

        try
        {
            LogAssert.Expect(LogType.Warning, new Regex("non-active"));
            pool.Release(foreign);
            Assert.AreEqual(0, pool.CountAll);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(foreign.gameObject);
        }
    }

    [Test]
    public void Clear_False_DestroysInactive_KeepsActive()
    {
        ComponentPool<Transform> pool = CreatePool(2);
        Transform first = pool.Get();
        Transform second = pool.Get();
        pool.Release(first);

        pool.Clear(false);

        Assert.AreEqual(0, pool.CountInactive);
        Assert.AreEqual(1, pool.CountActive);
        Assert.AreEqual(1, pool.CountAll);
        Assert.IsNotNull(second);
    }

    [Test]
    public void Clear_True_DestroysAll()
    {
        ComponentPool<Transform> pool = CreatePool(2);
        pool.Get();
        pool.Get();

        pool.Clear(true);

        Assert.AreEqual(0, pool.CountAll);
        Assert.AreEqual(0, pool.CountActive);
        Assert.AreEqual(0, pool.CountInactive);
    }

    [Test]
    public void ReleaseAll_ReturnsAllActive()
    {
        ComponentPool<Transform> pool = CreatePool(2);
        pool.Get();
        pool.Get();

        pool.ReleaseAll();

        Assert.AreEqual(0, pool.CountActive);
        Assert.AreEqual(2, pool.CountInactive);
        Assert.AreEqual(2, pool.CountAll);
    }

    [Test]
    public void Prewarm_CreatesInactive_WithoutCallbacks()
    {
        int onGet = 0;
        int onReturn = 0;
        ComponentPool<Transform> pool = CreatePool(3, 3, _ => onGet++, _ => onReturn++);

        pool.Prewarm(2);

        Assert.AreEqual(0, onGet);
        Assert.AreEqual(0, onReturn);
        Assert.AreEqual(2, pool.CountAll);
        Assert.AreEqual(2, pool.CountInactive);

        pool.Get();
        Assert.AreEqual(1, onGet);
    }

    [Test]
    public void Prewarm_ClampsToMaxTotal()
    {
        ComponentPool<Transform> pool = CreatePool(2);
        pool.Prewarm(5);
        Assert.AreEqual(2, pool.CountAll);
    }
}
