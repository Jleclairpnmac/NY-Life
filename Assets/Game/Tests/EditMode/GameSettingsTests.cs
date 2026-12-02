using NUnit.Framework;
using NycGame.Settings;

namespace NycGame.Tests
{
    public class GameSettingsTests
    {
        [Test]
        public void Defaults()
        {
            var s = new GameSettings(new MemorySettingsStore());
            Assert.AreEqual(1f, s.MouseSensitivity, 0.001f);
            Assert.IsFalse(s.InvertY);
            Assert.AreEqual(0.8f, s.Volume, 0.001f);
            Assert.AreEqual(1, s.Quality);
        }

        [Test]
        public void ValuesAreClamped()
        {
            var s = new GameSettings(new MemorySettingsStore());
            s.MouseSensitivity = 50f;
            s.Volume = -1f;
            s.Quality = 9;
            Assert.AreEqual(5f, s.MouseSensitivity, 0.001f);
            Assert.AreEqual(0f, s.Volume, 0.001f);
            Assert.AreEqual(2, s.Quality);
        }

        [Test]
        public void SaveAndReload_RoundTrips()
        {
            var store = new MemorySettingsStore();
            var s = new GameSettings(store);
            s.MouseSensitivity = 2.5f;
            s.InvertY = true;
            s.Volume = 0.3f;
            s.Quality = 0;
            s.Save();

            var reloaded = new GameSettings(store);
            Assert.AreEqual(2.5f, reloaded.MouseSensitivity, 0.001f);
            Assert.IsTrue(reloaded.InvertY);
            Assert.AreEqual(0.3f, reloaded.Volume, 0.001f);
            Assert.AreEqual(0, reloaded.Quality);
        }

        [Test]
        public void ChangedEventFires()
        {
            var s = new GameSettings(new MemorySettingsStore());
            int count = 0;
            s.Changed += () => count++;
            s.Volume = 0.5f;
            s.InvertY = true;
            Assert.AreEqual(2, count);
        }
    }
}
