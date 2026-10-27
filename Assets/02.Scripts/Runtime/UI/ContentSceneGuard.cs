using UnityEngine;
using UnityEngine.SceneManagement;

namespace Multitask.UI
{
    /// <summary>
    /// Sits in Menu.unity and Game.unity. Those scenes hold only UI; the services live in Boot.unity.
    /// Pressing Play with a content scene open starts from Boot instead, so editing any scene is safe.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class ContentSceneGuard : MonoBehaviour
    {
        private void Awake()
        {
            if (FindFirstObjectByType<GameController>() == null)
            {
                SceneManager.LoadScene(GameController.BootScenePath, LoadSceneMode.Single);
            }
        }
    }
}
