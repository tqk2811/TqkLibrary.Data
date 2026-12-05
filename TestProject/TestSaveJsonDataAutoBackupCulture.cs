using System.Globalization;
using TqkLibrary.Data.Json;

namespace TestProject
{
    public class TestSaveJsonDataAutoBackupCulture
    {
        class TestData
        {
            public int Id { get; set; }
        }

        [Test]
        public void BackupFileName_IsCultureIndependent()
        {
            string root = Path.Combine(Directory.GetCurrentDirectory(), $"{nameof(TestSaveJsonDataAutoBackupCulture)}_{Guid.NewGuid():N}");
            string savePath = Path.Combine(root, "data.json");
            string backupDir = Path.Combine(root, "Backup");
            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                Directory.CreateDirectory(root);
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");//Thai Buddhist calendar: year is +543
                using (var saver = new SaveJsonDataAutoBackup<TestData>(savePath, backupDir))
                {
                    saver.Load();
                    saver.ForceSave();
                }

                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                using var reopened = new SaveJsonDataAutoBackup<TestData>(savePath, backupDir);
                Assert.That(reopened.LastTimeBackup.Year, Is.EqualTo(DateTime.Now.Year));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
