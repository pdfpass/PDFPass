using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Data;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using Xunit;

namespace PDFPass.TestSupport;

internal static class PdfFixture
{
    internal static void WritePdf(string path, WriterProperties? writerProperties = null)
    {
        using var writer = new PdfWriter(path, writerProperties ?? new WriterProperties());
        using var pdf = new PdfDocument(writer);
        var font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
        for (var pageNumber = 1; pageNumber <= 2; pageNumber++)
        {
            var page = pdf.AddNewPage(PageSize.A4);
            if (pageNumber == 2)
            {
                page.SetRotation(90);
                page.SetCropBox(new Rectangle(20, 40, 500, 700));
            }

            var canvas = new PdfCanvas(page);
            canvas.BeginText().SetFontAndSize(font, 12).MoveText(50, 100)
                .ShowText($"Original content on page {pageNumber}").EndText();
            canvas.Release();
        }
    }

    internal static PdfReader OpenReader(string path, string? password) => new(path,
        new ReaderProperties().SetPassword(password is null ? null : Encoding.UTF8.GetBytes(password)));

    internal static void AssertPlainPdf(string path, string? watermark = null)
    {
        using var reader = OpenReader(path, null);
        using var pdf = new PdfDocument(reader);
        Assert.False(reader.IsEncrypted());
        AssertPdfContent(pdf, watermark);
    }

    internal static void AssertPdfContent(PdfDocument pdf, string? watermark = null)
    {
        Assert.Equal(2, pdf.GetNumberOfPages());
        for (var pageNumber = 1; pageNumber <= 2; pageNumber++)
        {
            var page = pdf.GetPage(pageNumber);
            Assert.Equal(pageNumber == 2 ? 90 : 0, page.GetRotation());
            var text = PdfTextExtractor.GetTextFromPage(page);
            Assert.Contains($"Original content on page {pageNumber}", text);
            if (watermark is not null)
            {
                Assert.Contains(watermark, text);
            }
        }
    }

    internal static void AssertWatermark(string path, string? password, string watermarkText, float expectedOpacity)
    {
        using var reader = OpenReader(path, password);
        using var pdf = new PdfDocument(reader);
        Assert.Equal(password is not null, reader.IsEncrypted());
        AssertPdfContent(pdf, watermarkText);
        for (var pageNumber = 1; pageNumber <= pdf.GetNumberOfPages(); pageNumber++)
        {
            var page = pdf.GetPage(pageNumber);
            var states = page.GetResources().GetPdfObject().GetAsDictionary(PdfName.ExtGState);
            var fillOpacities = states?.KeySet()
                .Select(key => states.GetAsDictionary(key).GetAsNumber(PdfName.ca)?.FloatValue() ?? 1f) ?? [];
            Assert.All(fillOpacities.DefaultIfEmpty(1f), opacity => Assert.Equal(expectedOpacity, opacity, 3));
            var watermark = new WatermarkListener(watermarkText);
            new PdfCanvasProcessor(watermark).ProcessPageContent(page);
            var baseline = Assert.Single(watermark.Baselines);
            var start = baseline.GetStartPoint();
            var end = baseline.GetEndPoint();
            var dx = end.Get(Vector.I1) - start.Get(Vector.I1);
            var dy = end.Get(Vector.I2) - start.Get(Vector.I2);
            var size = page.GetCropBox();
            var width = size.GetWidth();
            var height = size.GetHeight();
            var diagonal = MathF.Sqrt(width * width + height * height);
            var angle = page.GetRotation() == 90 ? MathF.Atan2(width, height) + MathF.PI / 2 : MathF.Atan2(height, width);
            var cos = MathF.Cos(angle);
            var sin = MathF.Sin(angle);
            Assert.InRange(dx - 0.7f * diagonal * cos, -0.1f, 0.1f);
            Assert.InRange(dy - 0.7f * diagonal * sin, -0.1f, 0.1f);

            var offsetX = (start.Get(Vector.I1) + end.Get(Vector.I1) - size.GetLeft() - size.GetRight()) / 2;
            var offsetY = (start.Get(Vector.I2) + end.Get(Vector.I2) - size.GetBottom() - size.GetTop()) / 2;
            Assert.InRange(offsetX * cos + offsetY * sin, -0.1f, 0.1f);
        }
    }

    private sealed class WatermarkListener(string watermarkText) : IEventListener
    {
        public List<LineSegment> Baselines { get; } = [];

        public void EventOccurred(IEventData data, EventType type)
        {
            if (data is TextRenderInfo text && text.GetText() == watermarkText)
            {
                var font = text.GetFont();
                Assert.True(font.IsEmbedded());
                Assert.EndsWith("NotoSans-Regular", font.GetFontProgram().GetFontNames().GetFontName());
                Baselines.Add(text.GetBaseline());
            }
        }

        public ICollection<EventType> GetSupportedEvents() => [EventType.RENDER_TEXT];
    }
}
