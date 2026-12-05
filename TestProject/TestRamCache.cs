using TqkLibrary.Data.Cache;

namespace TestProject
{
    public class TestRamCache
    {
        [Test]
        public void KeysAndValues_ConcurrentWithAdd_DoNotThrow()
        {
            var cache = new RamCache<int, string>();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            Task writer = Task.Run(() =>
            {
                int i = 0;
                while (!cts.IsCancellationRequested)
                    cache.Add(i++, "v");
            });
            Task reader = Task.Run(() =>
            {
                while (!cts.IsCancellationRequested)
                {
                    _ = cache.Keys;
                    _ = cache.Values;
                }
            });
            Assert.DoesNotThrowAsync(() => Task.WhenAll(writer, reader));
        }
    }
}
