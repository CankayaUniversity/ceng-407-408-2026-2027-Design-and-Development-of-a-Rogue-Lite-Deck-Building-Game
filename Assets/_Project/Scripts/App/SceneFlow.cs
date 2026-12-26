using UnityEngine;
using UnityEngine.SceneManagement;

namespace Corpanimente.App
{
    /// <summary>Handles scene navigation and quitting the game.</summary>
    public sealed class SceneFlow : MonoBehaviour
    {
        public void ShowMainMenu()
        {
            SceneManager.LoadScene("MainMenu");
        }

        public void ShowBattle()
        {
            SceneManager.LoadScene("Battle");
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}