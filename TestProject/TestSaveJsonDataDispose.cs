using Newtonsoft.Json;
using TqkLibrary.Data.Json;

namespace TestProject
{
    public class TestSaveJsonDataDispose
    {
        class TestData
        {
            public int Id { get; set; }
        }

        [Test]
        public void Dispose_FlushesPendingSave()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), $"{nameof(TestSaveJsonDataDispose)}_{Guid.NewGuid():N}.json");
            try
            {
                var saver = new SaveJsonData<TestData>(path);
                saver.Load();
                saver.Data.Id = 42;
                saver.TriggerSave();
                saver.Dispose();//before the 500ms debounce elapses

                Assert.That(File.Exists(path), Is.True);
                Assert.That(JsonConvert.DeserializeObject<TestData>(File.ReadAllText(path))!.Id, Is.EqualTo(42));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void Dispose_WithoutPendingSave_DoesNotWriteFile()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), $"{nameof(TestSaveJsonDataDispose)}_{Guid.NewGuid():N}.json");
            var saver = new SaveJsonData<TestData>(path);
            saver.Load();
            saver.Dispose();

            Assert.That(File.Exists(path), Is.False);
        }
    }
}
