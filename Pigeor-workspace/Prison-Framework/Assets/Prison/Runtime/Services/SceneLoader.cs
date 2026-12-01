using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prison.Runtime
{
    public sealed class SceneLoader
    {
        public bool IsLoading { get; private set; }
        public IEnumerator Load(string sceneName)
        {
            if (IsLoading) yield break;
            IsLoading = true;
            try
            {
                var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                while (!operation.isDone) yield return null;
            }
            finally { IsLoading = false; }
        }
    }
}
