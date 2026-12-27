namespace Blobbity.Rules.Tests;

public class TileTurnTests
{
    [Test]
    public void EachClockwiseQuarterTurn_SendsTheBottomLeftCellToTheNextCorner()
    {
        Assert.That(Tile.TurnClockwise(0, 0, 0), Is.EqualTo((0, 0)));
        Assert.That(Tile.TurnClockwise(0, 0, 1), Is.EqualTo((0, 1)));
        Assert.That(Tile.TurnClockwise(0, 0, 2), Is.EqualTo((1, 1)));
        Assert.That(Tile.TurnClockwise(0, 0, 3), Is.EqualTo((1, 0)));
        Assert.That(() => Tile.TurnClockwise(0, 0, 4), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void OneQuarterTurn_MovesEveryCellOneCornerClockwise_AndMoreTurnsRepeatIt()
    {
        Assert.That(Tile.TurnClockwise(0, 1, 1), Is.EqualTo((1, 1)));
        Assert.That(Tile.TurnClockwise(1, 1, 1), Is.EqualTo((1, 0)));
        Assert.That(Tile.TurnClockwise(1, 0, 1), Is.EqualTo((0, 0)));
        foreach (var (x, y) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
        {
            var (x1, y1) = Tile.TurnClockwise(x, y, 1);
            var (x2, y2) = Tile.TurnClockwise(x1, y1, 1);
            Assert.That(Tile.TurnClockwise(x, y, 2), Is.EqualTo((x2, y2)), "two turns at " + (x, y));
            Assert.That(Tile.TurnClockwise(x, y, 3), Is.EqualTo(Tile.TurnClockwise(x2, y2, 1)), "three turns at " + (x, y));
        }
    }
}
