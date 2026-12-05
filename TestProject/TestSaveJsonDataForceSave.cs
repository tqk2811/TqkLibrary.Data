using Newtonsoft.Json;
using TqkLibrary.Data.Json;

namespace TestProject
{
    public class TestSaveJsonDataForceSave
    {
        class TestData
        {
            public int Id { get; set; }
            public List<string> Items { get; set; } = new();
        }

        [Test]
        public void ForceSave_Concurrent_DoesNotFail()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), $"{nameof(TestSaveJsonDataForceSave)}_{Guid.NewGuid():N}.json");
            try
            {
                using var saver = new SaveJsonData<TestData>(path) { TrySaveOnError = false };
                saver.Load();
                saver.Data.Items.AddRange(Enumerable.Range(0, 2000).Select(x => $"item {x}"));
                var errors = new List<Exception>();
                saver.OnSaveError += ex => { lock (errors) errors.Add(ex); };

                Parallel.For(0, 200, new ParallelOptions { MaxDegreeOfParallelism = 8 }, _ => saver.ForceSave());

                Assert.That(errors, Is.Empty, () => string.Join(Environment.NewLine, errors.Select(x => x.Message).Distinct()));
                Assert.That(JsonConvert.DeserializeObject<TestData>(File.ReadAllText(path))!.Items, Has.Count.EqualTo(2000));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
