using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.UI
{
    /// <summary>Lives in the Bootstrap scene: shows the loading screen and loads the City scene.</summary>
    public class Bootstrapper : MonoBehaviour
    {
        [SerializeField] string cityScene = "City";

        IEnumerator Start()
        {
            // Loading City in Single mode unloads this scene; survive it so the loading screen gets hidden.
            DontDestroyOnLoad(gameObject);
            GameUI.EnsureExists();
            GameUI.Instance.ShowLoading(0f);
            yield return null;

            var op = SceneManager.LoadSceneAsync(cityScene, LoadSceneMode.Single);
            while (!op.isDone)
            {
                GameUI.Instance.ShowLoading(Mathf.Clamp01(op.progress / 0.9f));
                yield return null;
            }
            GameUI.Instance.HideLoading();
            Destroy(gameObject);
        }
    }
}
