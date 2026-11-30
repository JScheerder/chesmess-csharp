using ChessMess.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChessMess.Tests;

[TestClass]
public sealed class SchedulePrintSettingsTests
{
    [TestMethod]
    public void MissingFile_UsesDefaultExplanation()
    {
        string path = TempPath();
        var store = new SchedulePrintSettingsStore(path);

        Assert.AreEqual(SchedulePrintSettingsStore.DefaultExplanation, store.LoadExplanation());
    }

    [TestMethod]
    public void SavedExplanation_IsAvailableToNextPrint()
    {
        string path = TempPath();
        var store = new SchedulePrintSettingsStore(path);
        const string explanation = "Changed explanation";

        try
        {
            store.SaveExplanation(explanation);

            Assert.AreEqual(explanation, new SchedulePrintSettingsStore(path).LoadExplanation());
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static string TempPath() =>
        Path.Combine(Path.GetTempPath(), "chesmess-settings-" + Guid.NewGuid().ToString("N") + ".json");
}
