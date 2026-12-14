using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

public class CommonSoundsTests
{
    [Test]
    public void MainMusicHasALoopableStreamingClip()
    {
        AudioClip clip = CommonSounds.GetClip(MusicType.MAIN);

        Assert.That(clip, Is.Not.Null, "CommonSoundsAsset has no clip for MusicType.MAIN");
        Assert.That(clip.length, Is.GreaterThan(30f));
        Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming));
    }

    [Test]
    public void FingerSnapHasAShortClip()
    {
        AudioClip clip = CommonSounds.GetClip(SfxType.FINGER_SNAP);

        Assert.That(clip, Is.Not.Null, "CommonSoundsAsset has no clip for SfxType.FINGER_SNAP");
        Assert.That(clip.length, Is.LessThan(2f));
    }
}
