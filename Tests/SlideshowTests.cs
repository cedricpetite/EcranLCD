namespace EcranLCD.Tests;

// Diaporama : tri naturel des fichiers, filtrage des images et bornage de la durée.
public class SlideshowTests
{
    [Theory]
    [InlineData("image2.jpg", "image10.jpg")]
    [InlineData("photo1.jpg", "photo2.jpg")]
    [InlineData("Image2.jpg", "image10.jpg")]
    [InlineData("1.jpg", "10.jpg")]
    public void CompareSlideshowNames_TrieParValeurNumerique(string first, string second)
    {
        Assert.True(Program.CompareSlideshowNames(first, second) < 0);
        Assert.True(Program.CompareSlideshowNames(second, first) > 0);
    }

    [Fact]
    public void CompareSlideshowNames_IgnoreLaCasse()
    {
        Assert.Equal(0, Program.CompareSlideshowNames("Paysage.JPG", "paysage.jpg"));
    }

    [Fact]
    public void CompareSlideshowNames_IgnoreLesZerosInutiles()
    {
        Assert.Equal(0, Program.CompareSlideshowNames("a01.png", "a1.png"));
    }

    [Fact]
    public void CompareSlideshowNames_ResteCoherentSurDesNomsProches()
    {
        Assert.True(Program.CompareSlideshowNames("photo", "photo1") < 0);
        Assert.True(Program.CompareSlideshowNames("photo1", "photo1a") < 0);
        Assert.Equal(0, Program.CompareSlideshowNames("photo1", "photo1"));
    }

    [Fact]
    public void ListSlideshowImages_FiltreEtTrieLeDossier()
    {
        string folder = Path.Combine(Path.GetTempPath(), "EcranLCD-diaporama-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder, "photo10.jpg"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "photo2.png"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "photo1.bmp"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "notes.txt"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "sans-extension"), string.Empty);
            Directory.CreateDirectory(Path.Combine(folder, "sous-dossier"));
            File.WriteAllText(Path.Combine(folder, "sous-dossier", "cachee.jpg"), string.Empty);

            string[] images = Program.ListSlideshowImages(folder);

            Assert.Equal(new[] { "photo1.bmp", "photo2.png", "photo10.jpg" },
                images.Select(Path.GetFileName).ToArray());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void ListSlideshowImages_RefuseUnDossierAbsent()
    {
        Assert.Empty(Program.ListSlideshowImages(null));
        Assert.Empty(Program.ListSlideshowImages(string.Empty));
        Assert.Empty(Program.ListSlideshowImages(Path.Combine(Path.GetTempPath(), "EcranLCD-absent-" + Guid.NewGuid().ToString("N"))));
    }

    [Theory]
    [InlineData(0, Program.MinSlideshowSeconds)]
    [InlineData(-10, Program.MinSlideshowSeconds)]
    [InlineData(30, 30)]
    [InlineData(99999, Program.MaxSlideshowSeconds)]
    public void NormalizeSlideshowSeconds_BorneLaDuree(int seconds, int expected)
    {
        Assert.Equal(expected, Program.NormalizeSlideshowSeconds(seconds));
    }

    [Fact]
    public void DefaultSlideshowFolder_PointeVersImagesDiaporama()
    {
        string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        Assert.Equal(Path.Combine(pictures, "Diaporama"), Program.DefaultSlideshowFolder);
        Assert.Equal("Diaporama", Path.GetFileName(Program.DefaultSlideshowFolder));
    }

    [Fact]
    public void NextCapturePath_NommeParDateEtAjouteUnSuffixeUnique()
    {
        string folder = Path.Combine(Path.GetTempPath(), "EcranLCD-capture-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var time = new DateTime(2026, 12, 22, 10, 45, 30);
            string first = Program.NextCapturePath(folder, time);
            Assert.Equal("Capture_2026-12-22_10-45-30.png", Path.GetFileName(first));

            File.WriteAllText(first, string.Empty);
            string second = Program.NextCapturePath(folder, time);
            Assert.Equal("Capture_2026-12-22_10-45-30_2.png", Path.GetFileName(second));

            File.WriteAllText(second, string.Empty);
            string third = Program.NextCapturePath(folder, time);
            Assert.Equal("Capture_2026-12-22_10-45-30_3.png", Path.GetFileName(third));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void SaveCaptureImage_CreeLeDossierEtEnregistreUnPng360x960()
    {
        string folder = Path.Combine(Path.GetTempPath(), "EcranLCD-capture-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var bitmap = new Bitmap(Program.PanelWidth, Program.PanelHeight);
            string path = Program.SaveCaptureImage(bitmap, folder);

            Assert.True(File.Exists(path));
            Assert.Equal(".png", Path.GetExtension(path));
            Assert.StartsWith(folder, path);
            using var loaded = new Bitmap(path);
            Assert.Equal(360, loaded.Width);
            Assert.Equal(960, loaded.Height);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }
}
