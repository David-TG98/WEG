using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField] private OVRScreenFade ovrScreenFade;
    private bool inTransition = false;

    public void RestartScene()
    {
        ChangeScene(SceneManager.GetActiveScene().name);
    }

    public async void ChangeScene(string name)
    {
        if (inTransition)
            return;

        inTransition = true;

        ovrScreenFade.FadeOut();

        await Task.Delay(2500);

        SceneManager.LoadScene(name);
    }

    public async void QuitApplication()
    {
        if (inTransition)
            return;

        inTransition = true;
        ovrScreenFade.FadeOut();

        await Task.Delay(2500);
        Application.Quit();
    }
}