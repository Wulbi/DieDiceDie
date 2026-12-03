using System.Globalization;
using System.IO;
using System.Threading;
using DieDiceDie.Rolls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DieDiceDie.Tests
{
    public class PlayLogWriterTests
    {
        StringWriter _rolls, _turns, _duels, _runs;

        PlayLogWriter Create()
        {
            _rolls = new StringWriter(); _turns = new StringWriter();
            _duels = new StringWriter(); _runs = new StringWriter();
            return new PlayLogWriter(_rolls, _turns, _duels, _runs);
        }

        static string[] Lines(StringWriter w) =>
            w.ToString().Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.RemoveEmptyEntries);

        static LogContext Ctx() => new LogContext(42, "uniform", 2, 1, 3);

        static RollResolution Resolution()
        {
            var faces = new[] { 1, 2, 3, 4, 5, 6 };
            double[] p = { 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0 };
            var request = new RollRequest(RollActor.Player, new[] { faces, faces }, new[] { 4 },
                new RollState(2, 3, 2, 0, 0));
            return new RollResolution
            {
                Request = request,
                Condition = "uniform",
                FaceIndices = new[] { 0, 2 },
                Dice = new[]
                {
                    new DieRollRecord { FaceValues = faces, BaseProbabilities = p, FinalProbabilities = p, Modules = new string[0], FaceIndex = 0, Value = 1 },
                    new DieRollRecord { FaceValues = faces, BaseProbabilities = p, FinalProbabilities = p, Modules = new string[0], FaceIndex = 2, Value = 3 }
                }
            };
        }

        [Test]
        public void Headers_AreWrittenOnce()
        {
            using var writer = Create();
            Assert.AreEqual("run_seed,condition,duel,attempt,turn,actor,roll_index,die_index,faces,fixed,base_probs,final_probs,modules,value", Lines(_rolls)[0]);
            Assert.AreEqual("run_seed,condition,duel,attempt,turn,actor,slot,category,score,base_score,rerolls_used", Lines(_turns)[0]);
            Assert.AreEqual("run_seed,condition,duel,attempt,band,target_score,player_total,opponent_total,outcome", Lines(_duels)[0]);
            Assert.AreEqual("run_seed,condition,reached_duel,cleared,total_game_point", Lines(_runs)[0]);
            Assert.AreEqual(1, Lines(_rolls).Length);
        }

        [Test]
        public void WriteRoll_WritesOneLinePerDieIncludingFixed()
        {
            using var writer = Create();
            writer.WriteRoll(Ctx(), 0, Resolution());
            string[] lines = Lines(_rolls);
            Assert.AreEqual(4, lines.Length);
            string[] first = lines[1].Split(',');
            Assert.AreEqual("0.1667;0.1667;0.1667;0.1667;0.1667;0.1667", first[10]);
            string[] last = lines[3].Split(',');
            Assert.AreEqual("1", last[9]);
            Assert.AreEqual("4", last[13]);
            Assert.AreEqual("2", last[7]);
            Assert.AreEqual("", last[10]);
        }

        [Test]
        public void Numbers_UseInvariantCulture()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                using var writer = Create();
                writer.WriteRoll(Ctx(), 0, Resolution());
                StringAssert.Contains("0.1667", Lines(_rolls)[1]);
            }
            finally { Thread.CurrentThread.CurrentCulture = original; }
        }

        [Test]
        public void TextFields_AreQuoted()
        {
            using var writer = Create();
            writer.WriteDuel(new DuelLogEntry(Ctx(), "Tac,tical \"A\"", 100, 90, 80, "win"));
            StringAssert.Contains("\"Tac,tical \"\"A\"\"\"", Lines(_duels)[1]);
        }

        [Test]
        public void Writer_DisabledWhenDirectoryCannotBeCreated()
        {
            string file = Path.GetTempFileName();
            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("PlayLogWriter disabled"));
                using var writer = new PlayLogWriter(file);
                Assert.IsFalse(writer.Enabled);
                Assert.DoesNotThrow(() => writer.WriteRun(new RunLogEntry(1, "uniform", 1, false, 0)));
            }
            finally { File.Delete(file); }
        }

        [Test]
        public void WriteAfterDispose_IsNoOp()
        {
            var writer = Create();
            writer.Dispose();
            Assert.DoesNotThrow(() => writer.WriteRun(new RunLogEntry(1, "uniform", 1, true, 5)));
            Assert.AreEqual(1, Lines(_runs).Length);
        }
    }
}
