using DieDiceDie;
using System.Linq;
using System.Threading.Tasks;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

public class StickerDatabaseTests
{
    // The simulator resolves stickers from worker threads. A database whose index is built on first use must give
    // every thread the finished index and the same answers as the main thread.
    [Test]
    public void Find_FromManyThreadsOnAFreshIndex_MatchesTheMainThread()
    {
        StickerDatabase project = StickerDatabase.Load();
        Assert.That(project, Is.Not.Null);
        StickerId[] keys = StickerCatalog.PoolFor(YachtScoreRules.MaxNumberFace, null).ToArray();
        string[] expected = keys.Select(Describe).ToArray();
        Assert.That(expected, Has.None.EqualTo("null"));

        for (int round = 0; round < 20; round++)
        {
            var fresh = ScriptableObject.CreateInstance<StickerDatabase>();
            try
            {
                fresh.EditorSet(project.Definitions.ToArray()); // index not built yet
                var found = new string[keys.Length * 8];
                var options = new ParallelOptions { MaxDegreeOfParallelism = 8 };
                Parallel.For(0, found.Length, options, i =>
                {
                    StickerSpec spec = fresh.Find(keys[i % keys.Length]);
                    found[i] = Describe(spec);
                });

                for (int i = 0; i < found.Length; i++)
                    Assert.That(found[i], Is.EqualTo(expected[i % keys.Length]), keys[i % keys.Length].Key);
                Assert.That(fresh.Catalog.Count, Is.EqualTo(project.Catalog.Count));
            }
            finally
            {
                Object.DestroyImmediate(fresh);
            }
        }
    }

    [Test]
    public void Find_RebuildsAfterTheDefinitionsChange()
    {
        var fresh = ScriptableObject.CreateInstance<StickerDatabase>();
        try
        {
            Assert.That(fresh.Find(StickerId.Flat(YachtPointEnum.ONES)), Is.Null);
            fresh.EditorSet(StickerDatabase.Load().Definitions.ToArray());
            Assert.That(fresh.Find(StickerId.Flat(YachtPointEnum.ONES)), Is.Not.Null);
            Assert.That(fresh.Find(StickerId.Flat(YachtPointEnum.NUM13)), Is.Not.Null, "template expansion");
            Assert.That(fresh.Find(StickerId.FromKey("NUM5.flat")), Is.Null);
        }
        finally
        {
            Object.DestroyImmediate(fresh);
        }
    }

    static string Describe(StickerId id) => Describe(StickerDatabase.Load().Find(id));

    static string Describe(StickerSpec spec) =>
        spec == null ? "null" : $"{spec.Key}|{spec.Category}|{spec.Reward.GetType().Name}|{spec.Conditions.Count}|{spec.NameKey}";
}
