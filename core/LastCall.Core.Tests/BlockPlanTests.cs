using System;
using System.IO;
using System.Linq;
using LastCall.Core.Map;
using NUnit.Framework;

namespace LastCall.Core.Tests
{
    public class BlockPlanTests
    {
        private const string Good = "####\n.LS.\n====\n....\n##a#\nwwww";

        [Test]
        public void ReadsAValidMap()
        {
            var p = BlockPlan.Parse(Good);
            Assert.That((p.Width, p.Height), Is.EqualTo((4, 6)));
            Assert.That((p.Start.X, p.Start.Y), Is.EqualTo((2, 1)));
            Assert.That(p.Lamps.Select(l => (l.X, l.Y)), Is.EqualTo(new[] { (1, 1) }));
            Assert.That(p.At(1, 1), Is.EqualTo(CellKind.Sidewalk));
            Assert.That(p.At(2, 4), Is.EqualTo(CellKind.Alley));
            Assert.That(p.Lots.Select(l => l.Cells.Count), Is.EqualTo(new[] { 4, 2, 1 }));
        }

        [Test]
        public void NumbersLotsTopToBottomThenLeftToRight()
        {
            var p = BlockPlan.Parse("#S#.\n....\n.##.\n#..#");
            Assert.That(p.Lots.Select(l => l.Id), Is.EqualTo(new[] { 0, 1, 2, 3, 4 }));
            Assert.That(
                p.Lots.Select(l => (l.Cells[0].X, l.Cells[0].Y)),
                Is.EqualTo(new[] { (0, 0), (2, 0), (1, 2), (0, 3), (3, 3) }));
        }

        [Test]
        public void ListsALotsCellsInReadingOrder()
        {
            var p = BlockPlan.Parse(".S.\n###\n.#.");
            Assert.That(
                p.Lots[0].Cells.Select(c => (c.X, c.Y)),
                Is.EqualTo(new[] { (0, 1), (1, 1), (2, 1), (1, 2) }));
        }

        [Test]
        public void AcceptsWindowsLineEndingsAndTrailingNewline() =>
            Assert.That(BlockPlan.Parse(Good.Replace("\n", "\r\n") + "\r\n").Height, Is.EqualTo(6));

        [Test]
        public void AcceptsSeveralTrailingNewlines() =>
            Assert.That(BlockPlan.Parse(Good + "\n\n\r\n").Height, Is.EqualTo(6));

        [Test]
        public void AllowsAMapWithNoRoad()
        {
            var p = BlockPlan.Parse(".S..\n####");
            Assert.That(p.Lots.Count, Is.EqualTo(1));
        }

        [TestCase("####\n.S.\n====", 2, 0, "row 2 is 3 wide, expected 4")]
        [TestCase("####\n.S..\n====\n...\n....", 4, 0, "row 4 is 3 wide, expected 4")]
        [TestCase("..S.\n=x==", 2, 2, "unknown map character 'x'")]
        [TestCase("..S \n====", 1, 4, "unknown map character ' '")]
        [TestCase("....\n====", 0, 0, "no player start (S)")]
        [TestCase(".SS.\n====", 1, 3, "second player start")]
        [TestCase("....\n====\n..S.\n====", 0, 0, "road is split into 2 parts")]
        [TestCase("=.S\n.=.", 0, 0, "road is split into 2 parts")]
        [TestCase("..S.\n====\n####", 3, 1, "building can't be reached on foot")]
        [TestCase("", 0, 0, "map is empty")]
        [TestCase("\r\n\n", 0, 0, "map is empty")]
        public void ExplainsWhatIsWrong(string map, int line, int column, string message)
        {
            var e = Assert.Throws<BlockPlanException>(() => BlockPlan.Parse(map));
            Assert.That((e.Line, e.Column), Is.EqualTo((line, column)));
            Assert.That(e.Message, Does.Contain(message));
        }

        [Test]
        public void NamesTheLineInTheMessage()
        {
            var e = Assert.Throws<BlockPlanException>(() => BlockPlan.Parse("..S.\n=x=="));
            Assert.That(e.Message, Does.Contain("line 2"));
        }

        [Test]
        public void ChecksRowWidthsBeforeCharacters()
        {
            var e = Assert.Throws<BlockPlanException>(() => BlockPlan.Parse("..S.\n=x="));
            Assert.That(e.Message, Does.Contain("row 2 is 3 wide"));
        }

        [Test]
        public void ReportsTheFirstUnreachableLot()
        {
            var e = Assert.Throws<BlockPlanException>(() => BlockPlan.Parse("..S.\n====\n#=##"));
            Assert.That((e.Line, e.Column), Is.EqualTo((3, 1)));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(4, 0)]
        [TestCase(0, 6)]
        public void AtOutsideTheMapThrows(int x, int y)
        {
            var p = BlockPlan.Parse(Good);
            Assert.Throws<ArgumentOutOfRangeException>(() => p.At(x, y));
        }

        [Test]
        public void ShippedTestStreetIsFullSize()
        {
            var p = BlockPlan.Parse(File.ReadAllText(TestPaths.Map("test-street.txt")));
            Assert.That(p.Width * BlockPlan.CellSize, Is.GreaterThanOrEqualTo(240f));
            Assert.That(p.Height * BlockPlan.CellSize, Is.GreaterThanOrEqualTo(160f));
            Assert.That(p.Lots.Count, Is.GreaterThanOrEqualTo(30));
            Assert.That(p.Lamps.Count, Is.InRange(40, 80));
        }
    }
}
