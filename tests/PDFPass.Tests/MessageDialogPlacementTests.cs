using System.Drawing;
using PDFPass.Dialogs;
using Xunit;

namespace PDFPass.Tests;

public sealed class MessageDialogPlacementTests
{
    [Theory]
    [InlineData(0, 0, 1920, 1040, 800, 200, 720, 600, 360, 180, 980, 410)] // Primary, 100%
    [InlineData(-2560, 40, 2560, 1400, -1800, 200, 840, 620, 540, 270, -1650, 375)] // Left, 150%
    [InlineData(1920, -1080, 1920, 1040, 1920, -1080, 1920, 1080, 720, 360, 2520, -720)] // Maximized, 200%
    [InlineData(-1920, 40, 1920, 1040, -161, -250, 300, 240, 450, 225, -450, 40)] // Straddles two displays
    public void CentersOnOwnerAndClampsToItsMonitor(int screenX, int screenY, int screenWidth, int screenHeight,
        int ownerX, int ownerY, int ownerWidth, int ownerHeight, int width, int height, int x, int y)
    {
        var area = new Rectangle(screenX, screenY, screenWidth, screenHeight);
        var owner = new Rectangle(ownerX, ownerY, ownerWidth, ownerHeight);

        var actual = FrmMessageDialog.GetLocation(MessageDialogPosition.CenterOwner, area, owner, new Size(width, height),
            Point.Empty);

        Assert.Equal(new Point(x, y), actual);
    }

    [Fact]
    public void UsesSelectedMonitorCenterWhenRequestedOrWhenThereIsNoOwner()
    {
        var area = new Rectangle(-1920, -120, 1920, 1080);
        var owner = new Rectangle(-600, 210, 400, 400);
        var size = new Size(480, 240);
        var expected = new Point(-1200, 300);

        Assert.Equal(expected, FrmMessageDialog.GetLocation(MessageDialogPosition.CenterScreen, area, owner, size, Point.Empty));
        Assert.Equal(expected, FrmMessageDialog.GetLocation(MessageDialogPosition.CenterOwner, area, null, size, Point.Empty));
    }

    [Fact]
    public void PreservesManualLocationUnlessItWouldPutTheDialogOutsideTheWorkArea()
    {
        var area = new Rectangle(-1280, -1024, 1280, 984);
        var size = new Size(480, 240);
        var inside = new Point(-680, -900);

        Assert.Equal(inside, FrmMessageDialog.GetLocation(MessageDialogPosition.Manual, area, null, size, inside));
        Assert.Equal(new Point(-480, -280), FrmMessageDialog.GetLocation(MessageDialogPosition.Manual, area, null, size,
            new Point(-10, -85)));
        Assert.Equal(area.Location, FrmMessageDialog.GetLocation(MessageDialogPosition.Manual, area, null,
            new Size(1400, 1000), inside));
    }
}
