using System.IO;
using NUnit.Framework;

public class StickerParityTests
{
    const string Path = "Assets/Tests/Editor/Data/sticker-parity.txt";

    static string Normalize(string s) => s.Replace("\r\n", "\n");

    [Test]
    public void Snapshot_MatchesRecordedBaseline()
    {
        string actual = Normalize(StickerParitySnapshot.Build());
        if (!File.Exists(Path))
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            File.WriteAllText(Path, actual, new System.Text.UTF8Encoding(false));
            Assert.Inconclusive("Recorded a new sticker parity baseline at " + Path);
        }

        Assert.AreEqual(Normalize(File.ReadAllText(Path)), actual);
    }
}
