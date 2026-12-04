using System;
using System.IO;
using NUnit.Framework;
using Prison.Runtime;
namespace Prison.Tests
{
    public sealed class MenuSettingsTests
    {
        private string directory;
        [SetUp]public void Setup(){directory=Path.Combine(Path.GetTempPath(),"MenuSettings-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);}
        [TearDown]public void Cleanup(){if(Directory.Exists(directory))Directory.Delete(directory,true);}
        [Test]public void OldPreferencesKeepTheirMasterVolumeAndGetAudibleChannelDefaults()
        {
            File.WriteAllText(Path.Combine(directory,"settings.json"),"{\"version\":1,\"masterVolume\":0.4,\"showDebug\":false}");var data=new SettingsStore(directory).Load();Assert.AreEqual(.4f,data.masterVolume);Assert.AreEqual(.28f,data.musicVolume);Assert.AreEqual(.8f,data.effectsVolume);Assert.IsFalse(data.muted);
        }
        [Test]public void AllAudioSettingsRoundTripAndInvalidVolumesAreSanitized()
        {
            var store=new SettingsStore(directory);var data=new PlayerSettingsData{masterVolume=.6f,musicVolume=.2f,effectsVolume=.4f,muted=true};store.Save(data);var saved=store.Load();Assert.IsTrue(saved.muted);Assert.AreEqual(.2f,saved.musicVolume);Assert.AreEqual(.4f,saved.effectsVolume);
            data.masterVolume=float.NaN;data.musicVolume=-2;data.effectsVolume=float.PositiveInfinity;store.Save(data);saved=store.Load();Assert.AreEqual(1,saved.masterVolume);Assert.AreEqual(0,saved.musicVolume);Assert.AreEqual(.8f,saved.effectsVolume);
        }
    }
}
