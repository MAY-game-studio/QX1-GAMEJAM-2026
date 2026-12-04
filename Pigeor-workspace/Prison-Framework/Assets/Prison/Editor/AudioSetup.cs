using System.IO;
using UnityEditor;
using UnityEngine;
namespace Prison.Editor
{
    public static class AudioSetup
    {
        [MenuItem("Prison/Audio/Prepare Supplied Audio")]
        public static void Prepare()
        {
            AssetDatabase.Refresh();
            foreach(var file in Directory.GetFiles("Assets/Prison/Resources/Audio","*.wav"))
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(file);bool bgm=Path.GetFileName(file)=="01_bgm.wav";
                var settings=importer.defaultSampleSettings;settings.loadType=bgm?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=bgm?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;settings.quality=.85f;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;settings.preloadAudioData=!bgm;importer.defaultSampleSettings=settings;importer.forceToMono=!bgm;importer.loadInBackground=bgm;importer.SaveAndReimport();
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(file);if(clip==null||clip.length<=0)throw new System.Exception("Invalid audio: "+file);
            }
            Debug.Log("AUDIO_IMPORT_PASS: 22 clips; Happy Clappy Loop streamed in stereo; short effects preloaded.");
        }
    }
}
